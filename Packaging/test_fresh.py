"""Check the installer with an empty client profile and no developer PATH.

This is a clean user environment on the host OS, not a separate Windows installation.
Never register clients, create shell shortcuts, approve input or write to real settings.
"""
import hashlib
import os
from pathlib import Path
import subprocess as sp
import tempfile
import time
import win32api
import win32con
import win32gui
import win32process

ROOT=Path(__file__).resolve().parents[1]
SETUP=ROOT/"release/Omvia-Setup-3.0.0-beta.1-x64.exe"
FLAGS=["/VERYSILENT","/SUPPRESSMSGBOXES","/NORESTART"]

def verify(base):
    user=base/"Empty profile"
    folder=user/"Local/Programs/Omvia"
    system=Path(os.environ["SystemRoot"])
    env={k:os.environ[k] for k in ("SystemRoot","SystemDrive","COMSPEC","PATHEXT","PROCESSOR_ARCHITECTURE")}
    env.update(USERPROFILE=str(user),HOME=str(user),APPDATA=str(user/"Roaming"),LOCALAPPDATA=str(user/"Local"),
               ProgramFiles=str(base/"empty programs"),USERNAME="Fixture",TEMP=str(base),TMP=str(base),
               WINDIR=str(system),PATH=os.pathsep.join([str(system/"System32"),str(system)]),
               DOTNET_ROOT=str(base/"empty dotnet"),DOTNET_MULTILEVEL_LOOKUP="0",PYTHONNOUSERSITE="1")
    for k in ("APPDATA","LOCALAPPDATA","ProgramFiles"):
        Path(env[k]).mkdir(parents=True,exist_ok=True)

    def run(*args):
        return sp.run(args,cwd=base,env=env,capture_output=True,text=True,check=True,timeout=150,
                      stdin=sp.DEVNULL,creationflags=sp.CREATE_NO_WINDOW).stdout.strip()

    def ui(mode):
        practice=mode=="practice"
        app=sp.Popen([folder/"engine/OmviaPractice.exe"] if practice else [folder/"engine/Omvia.exe",mode],env=env,cwd=base,stdin=sp.DEVNULL,
                     stdout=sp.DEVNULL,stderr=sp.DEVNULL,creationflags=sp.CREATE_NO_WINDOW)
        try:
            windows=[]
            def find(h,_):
                if (win32process.GetWindowThreadProcessId(h)[1]==app.pid and win32gui.IsWindowVisible(h)
                        and win32gui.GetWindowText(h)==("Omvia Practice" if practice else "Omvia")):
                    windows.append(h)
                return True
            for _ in range(150):
                win32gui.EnumWindows(find,None)
                if windows or app.poll()!=None:
                    break
                time.sleep(.1)
            assert windows and app.poll()==None,mode
            time.sleep(1)
            h=win32api.OpenProcess(win32con.PROCESS_QUERY_INFORMATION|win32con.PROCESS_VM_READ,False,app.pid)
            try:
                modules=[Path(win32process.GetModuleFileNameEx(h,m)) for m in win32process.EnumProcessModules(h)]
            finally:
                h.Close()
            for lib in ("coreclr.dll","hostfxr.dll","hostpolicy.dll"):
                assert any(f.name.lower()==lib and f.parent==folder/"engine" for f in modules),lib
            assert win32process.GetWindowThreadProcessId(windows[0])[1]==app.pid
            win32gui.PostMessage(windows[0],win32con.WM_CLOSE,0,0)
            assert app.wait(timeout=12) in (0,1)
            print(mode,"opened and closed. Private CLR, hostfxr and hostpolicy verified.",flush=True)
        finally:
            if app.poll()==None:
                app.terminate()
                app.wait()

    run(SETUP,*FLAGS,"/FIXTURE=1","/NOICONS","/DIR="+str(folder))
    assert (folder/"fixture.flag").exists()
    try:
        manifest=folder/"manifest.sha256"
        lines=manifest.read_text(encoding="utf8").splitlines()
        for line in lines:
            digest,rel=line.split("  ",1)
            assert hashlib.sha256((folder/rel).read_bytes()).hexdigest()==digest,rel
        print(len(lines),"files verified under a fresh Unicode path.",flush=True)
        python=folder/"runtime/python.exe"
        helper=folder/"connect.py"
        assert run(python,"-I","-B",helper,"status").splitlines()==["missing"]*3
        assert run(python,"-I","-B","-c",
                   "import sys,pathlib,mcp,win32api;print(all(pathlib.Path(m.__file__).is_relative_to(sys.prefix) for m in (mcp,win32api)))")=="True"
        print(run(python,"-I","-B",helper,"check"),flush=True)
        ui("--settings")
        ui("--demo")
        ui("practice")
        assert not list((user/"Local/Omvia/Logs").glob("crash-*.json"))
        time.sleep(7)
    finally:
        run(next(folder.glob("unins*.exe")),*FLAGS,"/CLEARFIXTURE=1")
    # Inno returns from its launcher before the temporary uninstaller exits.
    for _ in range(300):
        if not list(folder.glob("unins*.exe")) and not list(base.glob("iu-*.tmp/_unins.tmp")):
            break
        time.sleep(.1)
    assert not folder.exists() or not list(folder.iterdir()),list(folder.iterdir())[:5]
    print("No clients, no developer PATH, isolated install and uninstall passed.")

if __name__=="__main__":
    with tempfile.TemporaryDirectory(dir=ROOT/"Packaging/work",prefix="fresh-عربي-") as tmp:
        verify(Path(tmp))
