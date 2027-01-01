"""Run the Practice goal through the real local Codex app-server, with no model turn."""
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

def run():
    app = Path(__file__).resolve().parent / "work/app"
    codex = shutil.which("codex.exe")
    assert codex
    with tempfile.TemporaryDirectory(dir=app.parent,ignore_cleanup_errors=True) as temp:
        env = dict(os.environ, CODEX_HOME=temp, HOME=temp, USERPROFILE=temp, APPDATA=temp)
        for name in ("OPENAI_API_KEY","CODEX_API_KEY"):
            env.pop(name,None)
        subprocess.run([codex,"mcp","add","omvia","--",str(app/"runtime/python.exe"),
                        "-I","-B",str(app/"companion.py"),"Codex"],env=env,cwd=temp,
                       check=True,stdout=subprocess.DEVNULL,stdin=subprocess.DEVNULL)
        with subprocess.Popen([codex,"app-server"],cwd=temp,env=env,stdin=-1,stdout=-1,
                              text=True,encoding="utf8") as child:
            def call(number, method, **params):
                print(json.dumps(dict(id=number,method=method,params=params)),file=child.stdin,flush=True)
                for line in child.stdout:
                    reply=json.loads(line)
                    if "method" in reply and "id" in reply:
                        raise RuntimeError("Unexpected client request")
                    if reply.get("id")==number:
                        if "error" in reply:
                            raise RuntimeError(reply["error"])
                        return reply["result"]
                raise RuntimeError("Codex closed")
            try:
                call(1,"initialize",clientInfo=dict(name="omvia_fixture",title="Practice",version="1"),
                     capabilities=dict(experimentalApi=True))
                print(json.dumps(dict(method="initialized")),file=child.stdin,flush=True)
                thread=call(2,"thread/start",ephemeral=True,cwd=temp)["thread"]["id"]
                status=call(3,"mcpServerStatus/list",threadId=thread,serverName="omvia")
                assert any(s["name"]=="omvia" and "app_goal" in s["tools"] for s in status["data"]), "No app_goal"
                print("Codex discovered Omvia app_goal",file=sys.stderr)
                if "--discover" in sys.argv:
                    return
                init=json.loads(input())
                assert init["method"]=="initialize"
                print(json.dumps(dict(id=init["id"],result="Omvia fixture ready")),flush=True)
                assert json.loads(input())["method"]=="notifications/initialized"
                packet=json.loads(input())
                data=packet["params"]
                args=data["arguments"]
                assert packet["method"]=="tools/call" and data["name"]=="app_goal"
                assert args["app"]=="OmviaPractice" and args["title_contains"].startswith("Fixture-")
                result=call(4,"mcpServer/tool/call",threadId=thread,server="omvia",tool="app_goal",arguments=args)
                print(json.dumps(dict(id=packet["id"],result=result)),flush=True)
            finally:
                child.stdin.close()
                try:
                    child.wait(timeout=3)
                except subprocess.TimeoutExpired:
                    child.kill()

if __name__=="__main__":
    run()
