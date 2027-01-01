"""Extract the actual release zip, run its private runtime, validate local data isolation."""
import hashlib,json,os,subprocess as sp,tempfile,zipfile
from pathlib import Path

root=Path(__file__).resolve().parents[1]
with tempfile.TemporaryDirectory(dir=root/"Packaging/work",prefix="portable-") as folder:
    base=Path(folder)
    app=base/"Omvia portable"
    user=base/"fixture"
    user.mkdir()
    env=dict(os.environ)
    for key in ("LOCALAPPDATA","APPDATA","USERPROFILE","HOME","CODEX_HOME","CLAUDE_CONFIG_DIR"):
        env[key]=str(user)
    with zipfile.ZipFile(root/"release/Omvia-Portable-3.0.0-beta.2-x64.zip") as z:
        assert z.testzip() is None
        z.extractall(app)
    assert (app/"Open Omvia.cmd").is_file() and (app/"portable.flag").is_file()
    for line in (app/"manifest.sha256").read_text(encoding="utf8").splitlines():
        expected,rel=line.split("  ",1)
        assert hashlib.sha256((app/rel).read_bytes()).hexdigest()==expected
    def run(command,data=""):
        return sp.run(command,env=env,cwd=app,input=data,text=True,capture_output=True,timeout=60,
                      check=True,creationflags=sp.CREATE_NO_WINDOW).stdout
    print(run([app/"runtime/python.exe","-I","-B",app/"connect.py","check"]),flush=True)
    data=app/"Data"
    activity=data/"activity.json"
    assert activity.exists() and not (user/"Omvia").exists()
    request=dict(Agent="Codex",Action="fill",App="FakeSentinel",Match="PrivateSentinel",Control="Password",Text="TextSentinel")
    def reject():
        assert "blocked" in run([app/"engine/Omvia.exe","--worker"],json.dumps(request)+"\n")
    for profile in (0,1,2):
        (data/"preferences.json").write_text(json.dumps(dict(Profile=profile)))
        reject()
        assert "Sentinel" not in activity.read_text()
    (data/"preferences.json").write_text('{"Days":0}')
    reject()
    assert not activity.exists()
    run([app/"runtime/python.exe","-I","-B",app/"connect.py","extension"])
    assert (data/"Extensions/Omvia.mcpb").is_file()
    assert not (user/"Omvia").exists()
    print("Portable hashes, all profiles, retention off, isolated history and extension export passed.")
