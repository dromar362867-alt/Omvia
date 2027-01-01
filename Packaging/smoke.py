"""Run the real setup, installed integrations and uninstaller in a unique test directory."""
import hashlib
import json
import os
from pathlib import Path
import subprocess as sp
import sys
import tempfile
import time
import tomllib
import zipfile
import win32gui
import win32process

ROOT=Path(__file__).resolve().parents[1]
SETUP=ROOT/"release/Omvia-Setup-3.0.0-beta.3-x64.exe"
FLAGS=["/VERYSILENT","/SUPPRESSMSGBOXES","/NORESTART"]
NAME="omvia"


def test(base):
    folder=base/"Standalone install"
    user=base/"fixture user"
    codex=user/"codex"
    claude=user/"claude"
    codex.mkdir(parents=True)
    claude.mkdir()
    desktop=user/"roaming/Claude/claude_desktop_config.json"
    desktop.parent.mkdir(parents=True)
    desktop.write_text(json.dumps({"preferences":{"theme":"fixture"},"mcpServers":{"untouched":{"command":"fixture.exe"}}}))
    env=dict(os.environ,APPDATA=str(user/"roaming"),USERPROFILE=str(user),HOME=str(user),CODEX_HOME=str(codex),
             CLAUDE_CONFIG_DIR=str(claude),LOCALAPPDATA=str(user/"local"),TEMP=str(base),TMP=str(base))
    for key in ("PYTHONHOME","PYTHONPATH","VIRTUAL_ENV","DOTNET_ROOT","DOTNET_ROOT_X64"):
        env.pop(key,None)
    env["DOTNET_ROOT"]=str(base/"no runtime")
    env["DOTNET_MULTILEVEL_LOOKUP"]="0"
    def run(*cmd,timeout=90):
        return sp.run(cmd,env=env,cwd=base,check=True,timeout=timeout,stdin=sp.DEVNULL,
                      stdout=sp.PIPE,stderr=sp.PIPE,text=True,creationflags=sp.CREATE_NO_WINDOW).stdout.strip()
    def helper(*args):
        return run(folder/"runtime/python.exe","-I","-B",folder/"connect.py",*args)
    def install():
        run(SETUP,*FLAGS,"/FIXTURE=1","/NOICONS","/DIR="+str(folder),timeout=180)
        assert (folder/"engine/Omvia.exe").is_file()
    def ui(option,expected):
        p=sp.Popen([folder/"engine/Omvia.exe",option],env=env,cwd=base,
                   stdin=sp.DEVNULL,stdout=sp.DEVNULL,stderr=sp.DEVNULL,creationflags=sp.CREATE_NO_WINDOW)
        try:
            found=[]
            def collect(h,_):
                if (win32process.GetWindowThreadProcessId(h)[1]==p.pid and win32gui.IsWindowVisible(h)
                        and win32gui.GetWindowText(h)==expected):
                    found.append(h)
                return True
            for _ in range(180):
                win32gui.EnumWindows(collect,None)
                if found or p.poll() is not None:
                    break
                time.sleep(.1)
            assert found, f"Missing packaged UI {expected}"
            time.sleep(1.5)
            assert p.poll() is None
            for _ in range(5):
                if win32process.GetWindowThreadProcessId(found[0])[1]==p.pid:
                    win32gui.PostMessage(found[0],0x10,0,0)
                try:
                    p.wait(timeout=2)
                    break
                except sp.TimeoutExpired:
                    pass
            assert p.poll() in (0,1)
        finally:
            if p.poll() is None:
                p.terminate()
                p.wait()
    settings=codex/"config.toml"
    settings.write_text('[mcp_servers.untouched]\ncommand = "fixture.exe"\n')
    claude_file=claude/".claude.json"
    claude_file.write_text(json.dumps({"mcpServers":{"untouched":{"command":"fixture.exe","args":[],"type":"stdio"}}}))
    def check_configs(expected):
        for entries in (tomllib.loads(settings.read_text())["mcp_servers"],
                        json.loads(claude_file.read_text())["mcpServers"],json.loads(desktop.read_text())["mcpServers"]):
            assert entries["untouched"]["command"]=="fixture.exe"
            assert "desktop_companion" not in entries
            assert (NAME in entries)==expected
            if expected:
                assert Path(entries[NAME]["command"])==folder/"runtime/python.exe"
    try:
        old=ROOT/"release/Omvia-Setup-2.1.0-beta.1-x64.exe"
        if old.exists():
            assert hashlib.sha256(old.read_bytes()).hexdigest()=="333eb9feb6d7b231d533a63e025dbe86b702bc5667e12bacfca2bc142d745c48"
            run(old,*FLAGS,"/FIXTURE=1","/NOICONS","/DIR="+str(folder),timeout=180)
            print("Installed 2.1.0-beta.1 before upgrade.",flush=True)
        install()
        print("Offline setup installed into a new path containing spaces.",flush=True)
        for line in (folder/"manifest.sha256").read_text(encoding="utf-8").splitlines():
            digest,path=line.split("  ",1)
            assert hashlib.sha256((folder/path).read_bytes()).hexdigest()==digest,path
        print("Installed file manifest verified.",flush=True)
        assert helper("status").splitlines()==["available"]*3
        print(helper("check"),flush=True)
        def paste(data):
            return sp.run([folder/"runtime/python.exe","-I","-B",folder/"connect.py","paste"],
                input=data.encode(),capture_output=True,check=True,timeout=35,env=env,
                cwd=base,creationflags=sp.CREATE_NO_WINDOW).stdout.decode()
        request=dict(app="OmviaNoSuchFixture",title_contains="Fixture",control="Sample",action="invoke")
        assert "found 0" in paste(json.dumps(request))
        assert "found 0" in paste(json.dumps(dict(request,action="fill",text="Hello 🌱")))
        plan=dict(app=request["app"],title_contains="Fixture",steps=[dict(action="fill",control="Draft",text="Hello"),dict(action="invoke",control="Preview")])
        assert "found 0" in paste(json.dumps(plan))
        assert "blocked" in paste(json.dumps(dict(plan,steps=[plan["steps"][0],dict(action="invoke",control="Send")])))
        for invalid in [dict(request,action="demo"),dict(request,command="no"),[request],dict(request,control=None)]:
            assert "found 0" not in paste(json.dumps(invalid))
        assert "No action started" in paste('{"action":"invoke","action":"fill"}')
        print("Manual mode validated and blocked unsupported requests.",flush=True)
        import base64,struct
        browser=json.loads((folder/"Browser/manifest.json").read_text())
        key=hashlib.sha256(base64.b64decode(browser["key"])).hexdigest()[:32]
        origin="chrome-extension://"+"".join(chr(97+int(x,16)) for x in key)+"/"
        host=json.loads((folder/"browser-host.json").read_text())
        assert host["allowed_origins"]==[origin]
        packet=json.dumps(json.dumps(request)).encode()
        def native(sender,data):
            return sp.run([folder/host["path"],sender,"--parent-window=0"],input=data,
                capture_output=True,env=env,cwd=base,timeout=30,creationflags=sp.CREATE_NO_WINDOW)
        framed=struct.pack("<I",len(packet))+packet
        reply=native(origin,framed)
        assert reply.returncode==0 and struct.unpack("<I",reply.stdout[:4])[0]==len(reply.stdout)-4
        assert json.loads(reply.stdout[4:])=={"done":False}
        assert native("chrome-extension://wrong/",framed).returncode==2
        assert native(origin,struct.pack("<I",1000000)).returncode==2
        print("Browser sender, native framing, size and missing-target checks passed.",flush=True)
        helper("extension")
        bundle=user/"local/Omvia/Extensions/Omvia.mcpb"
        extracted=base/"extension"
        with zipfile.ZipFile(bundle) as z:
            meta=json.loads(z.read("manifest.json"))
            assert meta["name"]=="omvia" and meta["server"]["entry_point"] in z.namelist()
            z.extractall(extracted)
        config=meta["server"]["mcp_config"]
        args=[s.replace("${__dirname}",str(extracted)) for s in [config["command"],*config["args"]]]
        init={"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"fixture","version":"1"}}}
        result=sp.run(args,input=json.dumps(init)+"\n",text=True,capture_output=True,env=env,
            cwd=base,timeout=35,check=True,creationflags=sp.CREATE_NO_WINDOW)
        assert json.loads(result.stdout)["result"]["serverInfo"]["name"]=="Omvia"
        print("Exported extension started from its manifest and completed MCP initialization.",flush=True)
        # Trigger the bundled Python hook without starting a user action.
        test="import sys;sys.path.insert(0,sys.argv[1]);import crashlog;crashlog.install();raise ValueError('PRIVATE_FIXTURE_SENTINEL')"
        failure=sp.run([folder/"runtime/python.exe","-I","-B","-c",test,str(folder)],env=env,cwd=base,
                       capture_output=True,creationflags=sp.CREATE_NO_WINDOW,timeout=10)
        logs=list((user/"local/Omvia/Logs").glob("crash-*.json"))
        assert failure.returncode and len(logs)==1 and "PRIVATE_FIXTURE_SENTINEL" not in logs[0].read_text()
        print("Installed crash reporter verified.",flush=True)
        ui("--settings","Omvia")
        ui("--demo","Omvia")
        print("Connection window and standalone demo panel opened and closed without approval.",flush=True)
        for name in ("Codex","Claude","Desktop"):
            helper("connect",name)
        check_configs(True)
        assert helper("status").splitlines()==["connected"]*3
        for name in ("Codex","Claude","Desktop"):
            helper("disconnect",name)
        check_configs(False)
        print("Client add and remove verified. Other registrations preserved.",flush=True)
        # Mimic a developer registration without relying on the real checkout.
        source=base/"old checkout"
        (source/"Native").mkdir(parents=True)
        (source/"Native/Companion.csproj").touch()
        legacy_args=[str(source/".venv/Scripts/python.exe"),str(source/"companion.py")]
        run("codex","mcp","add","desktop_companion","--",*legacy_args,"Codex")
        run("claude","mcp","add","--scope","user","desktop_companion","--",*legacy_args,"Claude")
        assert helper("status").splitlines()==["source","source","available"]
        for name in ("Codex","Claude","Desktop"):
            helper("connect" if name=="Desktop" else "switch",name)
        check_configs(True)
        print("Explicit migration passed for both clients.",flush=True)
        pref=user/"local/Omvia/preferences.json"
        pref.write_text('{"Arabic":true,"Days":1}')
        time.sleep(7)
        install()
        assert json.loads(pref.read_text())["Arabic"]
        check_configs(True)
        print("Reinstall passed.",flush=True)
        if old.exists():
            run(old,*FLAGS,"/FIXTURE=1","/NOICONS","/DIR="+str(folder),timeout=180)
            assert "2.1.0-beta.1" in (folder/"Credits.txt").read_text(encoding="utf8")
            check_configs(True)
            install()
            assert json.loads(pref.read_text())["Arabic"]
            assert "3.0.0-beta.3" in (folder/"Credits.txt").read_text(encoding="utf8")
            check_configs(True)
            print("Rollback to verified 2.1.0-beta.1 and return to Beta 3 passed.",flush=True)
    finally:
        if folder.is_dir():
            uninstall=next(folder.glob("unins*.exe"))
            run(uninstall,*FLAGS,"/CLEARFIXTURE=1",timeout=150)
            for _ in range(100):
                if not uninstall.exists():
                    break
                time.sleep(.1)
    assert not (user/"local/Omvia/preferences.json").exists()
    check_configs(False)
    assert json.loads(desktop.read_text())["preferences"]=={"theme":"fixture"}
    assert not folder.exists() or not list(folder.iterdir()), list(folder.iterdir())[:5]
    print("Uninstall removed the app and both owned registrations only.",flush=True)


if __name__=="__main__":
    with tempfile.TemporaryDirectory(dir=ROOT/"Packaging/work",prefix="smoke-",ignore_cleanup_errors=True) as location:
        try:
            test(Path(location))
        except sp.CalledProcessError as exc:
            print("Failed",exc.cmd[0],exc.returncode,exc.stderr[-500:],file=sys.stderr)
            raise
