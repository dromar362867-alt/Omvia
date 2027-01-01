"""Local handoff for chat clients and offline Claude Desktop extension export."""
import asyncio
import hashlib
import json
import os
from pathlib import Path
import sys
import tempfile
import zipfile

ROOT = Path(__file__).resolve().parent


def export():
    destination = (ROOT/"Data" if (ROOT/"portable.flag").exists() else Path(os.environ["LOCALAPPDATA"])/"Omvia")/"Extensions"
    destination.mkdir(parents=True, exist_ok=True)
    manifest = dict(manifest_version="0.3", name="omvia", display_name="Omvia",
        description="Approve each local Windows action in the Omvia panel.",
        version="3.0.0-beta.1", author={"name":"Omvia"}, icon="Omvia-symbol.png",
        compatibility={"platforms":["win32"]}, tools_generated=True,
        server=dict(type="binary", entry_point="runtime/python.exe",
            mcp_config=dict(command="${__dirname}/runtime/python.exe",
                args=["-I","-B","${__dirname}/companion.py","Claude"])))
    with tempfile.NamedTemporaryFile(dir=destination, delete=False) as file:
        draft=Path(file.name)
    try:
        with zipfile.ZipFile(draft,"w",zipfile.ZIP_DEFLATED,compresslevel=2) as bundle:
            bundle.writestr("manifest.json",json.dumps(manifest))
            for line in (ROOT/"manifest.sha256").read_text(encoding="utf8").splitlines():
                digest,rel=line.split("  ",1)
                if not (rel.startswith(("runtime/","engine/","Licenses/")) or
                        rel in ("companion.py","crashlog.py","Credits.txt","Security.txt","Omvia-symbol.png")):
                    continue
                source=(ROOT/rel).resolve()
                if not source.is_relative_to(ROOT):
                    raise ValueError("Invalid package path")
                data=source.read_bytes()
                if hashlib.sha256(data).hexdigest()!=digest:
                    raise ValueError("Repair installation before exporting")
                bundle.writestr(rel,data)
        draft.replace(destination/"Omvia.mcpb")
    finally:
        draft.unlink(missing_ok=True)


def unique(pairs):
    obj=dict(pairs)
    if len(obj)!=len(pairs):
        raise ValueError()
    return obj


def paste():
    import companion
    from mcp.server.fastmcp.exceptions import ToolError
    companion.agent="Pasted"
    try:
        raw=sys.stdin.buffer.read(8193)
        if len(raw)>8192:
            raise ValueError()
        obj=json.loads(raw,object_pairs_hook=unique)
        if isinstance(obj,dict) and set(obj)=={"app","title_contains","steps"}:
            if not isinstance(obj["steps"],list) or not all(isinstance(obj[k],str) for k in ("app","title_contains")):
                raise ValueError()
            obj["steps"]=[companion.AppStep.model_validate(item) for item in obj["steps"]]
            print(asyncio.run(companion.app_plan(**obj)))
            return
        keys={"app","title_contains","action","control"}
        if (not isinstance(obj,dict) or set(obj) not in (keys,keys|{"text"})
                or not all(isinstance(v,str) and v.isprintable() for v in obj.values())):
            raise ValueError()
        print(asyncio.run(companion.app_action(**obj)))
    except (ValueError,RecursionError):
        print("Paste one plain JSON object from the template. No action started.")
    except ToolError as e:
        print(str(e))
    finally:
        companion.engine.close()


def run(action):
    if action=="extension":
        export()
    elif action=="paste":
        sys.stdout.reconfigure(encoding="utf-8")
        paste()
