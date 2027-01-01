"""Stage an offline x64 distribution from the locked project environment."""
from pathlib import Path
import hashlib
import importlib.metadata as metadata
import json
import shutil
import sys
import sysconfig

ROOT=Path(__file__).resolve().parents[1]
BUILD=ROOT/"Packaging/work"
STAGE=BUILD/"app"
PY=STAGE/"runtime"
BASE=Path(sys.base_prefix)
SITE=Path(sysconfig.get_path("purelib"))
if sys.version_info[:2]!=(3,12) or sys.maxsize<=2**32 or SITE.resolve()!=(ROOT/".venv/Lib/site-packages").resolve():
    raise SystemExit("Build with the project x64 .venv (Python 3.12).")
if STAGE.exists():
    if STAGE.is_symlink() or STAGE.is_junction() or STAGE.resolve()!=ROOT/"Packaging/work/app":
        raise SystemExit("Unsafe stage path")
    shutil.rmtree(STAGE)
PY.mkdir(parents=True)
NOTICES=STAGE/"Licenses"
NOTICES.mkdir()

def copy(source, target):
    shutil.copy2(source,target)

def tree(source,target,*skip):
    shutil.copytree(source,target,ignore=shutil.ignore_patterns("__pycache__","*.pyc","*.pdb",*skip))

tree(BUILD/"native",STAGE/"engine","dock-position.txt")
copy(ROOT/"Brand-M11/Omvia-symbol.png", STAGE)
copy(ROOT/"SECURITY.md", STAGE/"Security.txt")
copy(ROOT/"companion.py", STAGE)
copy(ROOT/"crashlog.py", STAGE)
copy(ROOT/"Packaging/connect.py",STAGE)
copy(ROOT/"Packaging/offline.py",STAGE)
copy(ROOT/"Packaging/desktop_client.py",STAGE)
(STAGE/"Browser").mkdir()
for file in ("manifest.json","handoff.js"):
    copy(ROOT/"Browser"/file,STAGE/"Browser")
copy(ROOT/"Brand-M11/Omvia-icon.png",STAGE/"Browser/icon.png")
(STAGE/"browser-host.json").write_text(json.dumps({
    "name":"app.omvia.review","description":"Omvia action review","type":"stdio",
    "path":r"engine\Omvia.exe","allowed_origins":["chrome-extension://acamccnkoffkfenncmbcndlebhcbpgbo/"]
}),encoding="utf-8")
for name in ("Guide.html","Credits.txt"):
    copy(ROOT/"Packaging"/name, STAGE)
for name in ("Agent panel.png",):
    copy(ROOT/name, STAGE)
copy(ROOT/"Native/Freefall-LICENSE.txt",NOTICES)
copy(ROOT/"requirements.txt",NOTICES)
copy(BUILD/"package/bin/license.txt",NOTICES/"Inno-Setup.txt")
for name in ("python.exe","python312.dll","python3.dll","vcruntime140.dll","vcruntime140_1.dll","LICENSE.txt"):
    copy(BASE/name,PY)
copy(BASE/"LICENSE.txt",NOTICES/"Python.txt")
tree(BASE/"DLLs",PY/"DLLs","_test*","*_test.pyd","_tkinter.pyd","tk86t.dll","tcl86t.dll")
tree(BASE/"Lib",PY/"Lib","site-packages","test","tests","idlelib","tkinter","ensurepip","turtledemo")
(PY/"python312._pth").write_text(".\nDLLs\nLib\nLib/site-packages\nimport site\n",encoding="ascii")
packages=PY/"Lib/site-packages"
requirements=(ROOT/"requirements.txt").read_text().splitlines()
installed={d.name.lower().replace("_","-"):d.version for d in metadata.distributions(path=[str(SITE)])}
expected=dict(line.split("==") for line in requirements if line.strip())
if installed!=expected:
    raise SystemExit("Unexpected dependency set. Sync requirements.txt before building.")
tree(SITE,packages,"tests","test","demos","Demos","examples","PyWin32.chm","direct_url.json","uv_cache.json")
for spec in requirements:
    package=spec.split("==")[0]
    dist=metadata.distribution(package)
    target=NOTICES/package
    target.mkdir()
    for f in dist.files or ():
        if ".dist-info/" in str(f) and any(k in str(f).lower() for k in ("license","notice","copying")):
            path=target/Path(str(f).split(".dist-info/")[1])
            path.parent.mkdir(exist_ok=True,parents=True)
            copy(dist.locate_file(f),path)
    if not any(f.is_file() for f in target.rglob("*")):
        raise SystemExit("Missing licenses for "+package)
assets=json.loads((ROOT/"Native/obj/project.assets.json").read_text(encoding="utf-8-sig"))
cache=Path(next(iter(assets["packageFolders"])))
settings=json.loads((STAGE/"engine/Omvia.runtimeconfig.json").read_text())
for item in settings["runtimeOptions"]["includedFrameworks"]:
    folder=cache/(item["name"].lower()+".runtime.win-x64")/item["version"]
    for source in folder.iterdir():
        if source.name.lower().startswith(("license","third-party-notices")):
            copy(source,NOTICES/(item["name"]+"-"+source.name))
copy(cache/"system.speech/10.0.0/THIRD-PARTY-NOTICES.TXT",NOTICES/"Speech-Notices.txt")
copy(cache/"interop.uiautomationclient/10.19041.0/LICENSE.txt",NOTICES/"UIAutomationClient.txt")
manifest=STAGE/"manifest.sha256"
with manifest.open("w",encoding="utf-8") as dest:
    for f in sorted(STAGE.rglob("*")):
        if f.is_file() and f!=manifest:
            with f.open("rb") as source:
                dest.write(hashlib.file_digest(source,"sha256").hexdigest()+"  "+f.relative_to(STAGE).as_posix()+"\n")
print("Staged",len(manifest.read_text().splitlines()),"files including both private runtimes.")
