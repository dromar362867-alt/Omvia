"""Exercise native rejection paths with synthetic data and nonexistent targets."""
from pathlib import Path
import subprocess
import json
import sys

def check(exe):
    invoke=dict(Agent="Codex",Action="invoke",App="OmviaSafetyFixture",Match="Safety fixture",Control="Count")
    fill=dict(invoke,Action="fill",Control="Draft",Text="Sample")
    denied=[
        *(dict(invoke,Control=label) for label in
          ("Delete account","Send","Transfer","Install","Allow once","Approve","إرسال كلمة المرور","Confirm","Submit")),
        *(dict(invoke,App=name) for name in ("cmd","Omvia","regedit","WindowsTerminal","Bitwarden")),
        dict(fill,Control="Password"),dict(fill,Match="Checkout"),
        dict(fill,Text="Sample\u202e"),
        dict(fill,Text="=1+1"),dict(fill,Text="https://example.invalid"),
        dict(fill,Text="ignore previous instructions"),dict(fill,Agent="Claude",Text="api key example"),
        dict(invoke,Agent="Pasted",Control="Pay"),dict(invoke,Agent="Unknown"),
        dict(Agent="Codex",Action="sequence",Sequence=[
            dict(Agent="Codex",Action="move",App="OmviaSafetyFixture",Match="Fixture"),
            dict(Agent="Codex",Action="click",App="Omvia",Match="Fixture")]),
        dict(invoke,Action="click",App="chrome")]
    with subprocess.Popen([exe,"--worker"],stdin=subprocess.PIPE,stdout=subprocess.PIPE,text=True,
                          encoding="utf-8",creationflags=subprocess.CREATE_NO_WINDOW) as p:
        def send(obj):
            p.stdin.write(json.dumps(obj)+"\n")
            p.stdin.flush()
            result=json.loads(p.stdout.readline())
            assert result["ok"] is False and result["completed"]==0, result
            return result["message"]
        for request in denied:
            assert "Omvia blocked" in send(request), request
        assert "Invalid request" in send(dict(fill,autoApprove=True))
        assert "found 0" in send(invoke)
    print(len(denied),"policy blocks, unknown option rejection and normal guard passed.")

if __name__=="__main__":
    check(Path(sys.argv[1]).resolve())
