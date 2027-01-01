"""End an MCP client during a pending action. No approval or input required."""
import ctypes
import json
import subprocess as sp
import sys
import time
from pathlib import Path

window = ctypes.windll.user32.FindWindowW
window.restype = ctypes.c_void_p


def check(name):
    if window(None,'Omvia'):
        raise AssertionError('Finish other sessions first')
    p = sp.Popen([sys.executable,str(Path(__file__).with_name('companion.py')),name],
                 stdin=sp.PIPE,stdout=sp.PIPE,stderr=sp.PIPE,text=True)
    def send(**fields):
        p.stdin.write(json.dumps(dict(jsonrpc='2.0',**fields))+'\n')
        p.stdin.flush()

    try:
        send(id=1,method='initialize',params=dict(protocolVersion='2025-06-18',
             capabilities={},clientInfo=dict(name='Disconnect check',version='1')))
        if 'result' not in json.loads(p.stdout.readline()):
            raise AssertionError('Initialization failed')
        send(method='notifications/initialized')
        send(id=2,method='tools/call',params=dict(name='desktop_demo',arguments={}))
        for _ in range(150):
            if window(None,'Omvia'):
                break
            time.sleep(.05)
        else:
            raise AssertionError('Missing panel')
        time.sleep(.15)
        start=time.perf_counter()
        p.stdin.close()
        code=p.wait(timeout=6)
        errors=p.stderr.read()
        if code or 'Traceback' in errors or 'Exception ignored' in errors:
            raise AssertionError((code,errors))
        if window(None,'Omvia'):
            raise AssertionError('Panel still visible after disconnect')
        print(name,'clean exit',round(time.perf_counter()-start,3),'s',flush=True)
    finally:
        try:
            p.stdin.close()
        except OSError:
            pass
        try:
            p.wait(timeout=2)
        except sp.TimeoutExpired:
            p.kill()
            p.wait()
        finally:
            p.stdout.close()
            p.stderr.close()


if __name__ == "__main__":
    for name in ("Codex","Claude"):
        check(name)
