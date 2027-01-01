"""Use only the temporary pad to test interruption and changing windows."""
import ctypes
import sys
import json
import subprocess
import time
from contextlib import contextmanager
from ctypes.wintypes import HWND, POINT, RECT
from pathlib import Path

exe=Path(__file__).resolve().parent/'Native/bin/Release/net10.0-windows/Omvia.exe'
ui=ctypes.windll.user32
ui.FindWindowW.restype=HWND


def require(success):
    if not success:
        raise ctypes.WinError()


def owned(p, hwnd):
    pid=ctypes.c_ulong()
    return (p.poll() is None and hwnd and
            ui.GetWindowThreadProcessId(hwnd,ctypes.byref(pid)) and pid.value==p.pid)


@contextmanager
def start(mode, agent):
    p=subprocess.Popen([exe,mode],stdin=subprocess.PIPE,stdout=subprocess.PIPE,text=True)
    try:
        p.stdin.write(json.dumps(dict(Agent=agent,Action="demo"))+'\n')
        p.stdin.flush()
        yield p
    finally:
        try:
            p.stdin.close()
        except OSError:
            pass
        try:
            p.wait(timeout=2)
        except subprocess.TimeoutExpired:
            p.kill()
            p.wait()
        finally:
            p.stdout.close()


def result(p, expected):
    p.wait(timeout=6)
    text=p.stdout.read().strip()
    print(text, flush=True)
    if not p.returncode or expected not in text:
        raise AssertionError(text)


def wait_for_window(p, title="Omvia  •  Test pad"):
    for _ in range(400):
        hwnd=HWND(ui.FindWindowW(None,title))
        if owned(p,hwnd):
            return hwnd
        time.sleep(.01)
    raise AssertionError(title+' missing')


def point():
    pt=POINT()
    require(ui.GetCursorPos(ctypes.byref(pt)))
    return pt.x,pt.y


def check(agent):
    print(agent,flush=True)
    with start('--connected',agent) as p:
        wait_for_window(p)
        with start('--connected',agent) as q:
            result(q,'Busy')
        p.stdin.close()
        result(p,'disconnected')

    for operation in ('takeover','move'):
        time.sleep(.35)
        with start('--test-pad',agent) as p:
            interrupt(p,agent,operation)


def interrupt(p,agent,operation):
    pad=wait_for_window(p)
    wait_for_window(p,"Omvia Aurora")
    panel=wait_for_window(p,"Omvia")
    if operation=='takeover':
        x,y=point()
        if not owned(p,pad):
            raise AssertionError("Test pad lost")
        require(ui.SetCursorPos(x+18,y+18))
        # A takeover now holds the session. Close only this test panel.
        time.sleep(.65)
        if not owned(p,panel):
            raise AssertionError("Test panel missing")
        if '--long' in sys.argv and agent=='Codex':
            try:
                p.wait(timeout=82)
            except subprocess.TimeoutExpired:
                pass
        if not owned(p,panel):
            raise AssertionError("Test panel disappeared while paused")
        require(ui.PostMessageW(panel,0x10,0,0))
        result(p,'Panel closed during Paused')
    else:
        # Put the test in a known state even if hardware input paused it first.
        def shortcut(key):
            if not owned(p,panel):
                raise AssertionError("Test panel lost")
            require(ui.PostMessageW(panel,0x312,ord(key),3|(ord(key)<<16)))
        shortcut('P')
        time.sleep(.35)
        r=RECT()
        if not owned(p,pad):
            raise AssertionError("Test pad lost")
        require(ui.GetWindowRect(pad,ctypes.byref(r)))
        require(ui.SetWindowPos(pad,0,r.left+40,r.top,0,0,0x15))
        shortcut('R')
        result(p,'Target changed')


if __name__=="__main__":
    ui.SetProcessDPIAware()
    for agent in ("Codex","Claude"):
        check(agent)
