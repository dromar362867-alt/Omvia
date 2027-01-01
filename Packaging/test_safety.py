"""Exercise native rejection paths with synthetic data and nonexistent targets."""
from pathlib import Path
import subprocess
import json
import sys

def check(exe):
    invoke=dict(Agent="Codex",Action="invoke",App="OmviaSafetyFixture",Match="Safety fixture",Control="Count")
    fill=dict(invoke,Action="fill",Control="Draft",Text="Sample")
    visual=dict(Agent="Claude",Action="view",App="OmviaSafetyFixture",Match="Fixture")
    denied=[
        dict(visual,Action="drag",Control="Volume",X=50),
        dict(visual,Action="scroll",App="chrome",Control="List",X=1),
        dict(visual,Action="ocr",Match="Password"),
        dict(visual,App="Bitwarden"),dict(visual,Match="Password"),dict(visual,Action="guide",App="cmd"),
        dict(visual,Action="draft",Text="=1+1"),dict(visual,Action="draft",Text="api key example"),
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
        plan=dict(Agent="Codex",Action="plan",Sequence=[fill,dict(invoke,Control="Send")])
        assert "blocked" in send(plan)
        assert "blocked" in send(dict(plan,Action="preflight"))
        assert "distinct" in send(dict(plan,Action="preflight",Sequence=[fill,fill]))
        assert "Invalid continuation" in send(dict(plan,Action="preflight",Snapshot="old"))
        assert "distinct" in send(dict(plan,Sequence=[fill,fill]))
        assert "distinct" in send(dict(plan,Sequence=[fill,dict(invoke,Match="Other")]))
        assert "distinct" in send(dict(plan,Sequence=[invoke,fill]))
        for key in ("cmd","calc.exe","shell:AppsFolder","chrome --new-window","desktop/","unknown"):
            assert "invalid" in send(dict(Agent="Claude",Action="open",App=key))
        for key in ("apps","desktop","chrome","paint","firefox","edge"):
            launch=dict(Agent="Claude",Action="open",App=key)
            assert "invalid" in send(dict(launch,Match="Fixture"))
            assert "one connected client request" in send(dict(Agent="Claude",Action="sequence",Sequence=[launch]))
        assert "invalid" in send(dict(Agent="Claude",Action="open",App="calculator",Text="extra"))
        assert "blocked" in send(dict(visual,Action="watch",App="Bitwarden"))
        for action in ("ocr","compare","scroll","drag"):
            request=dict(visual,Action=action)
            if action in ("scroll","drag"):
                request.update(Control="Zoom",X=1)
            assert "one connected client request" in send(dict(Agent="Claude",Action="sequence",Sequence=[request]))
            assert "invalid" in send(dict(request,X=101))
            assert "Invalid continuation" in send(dict(request,Snapshot="stale"))
        for request in denied:
            assert "Omvia blocked" in send(request), request
        assert "Invalid request" in send(dict(fill,autoApprove=True))
        assert "found 0" in send(invoke)
        assert "one connected client request" in send(dict(Agent="Claude",Action="sequence",Sequence=[visual]))
        assert "invalid" in send(dict(visual,Action="draft",Text=""))
    print(len(denied),"policy blocks, unknown option rejection and normal guard passed.")

if __name__=="__main__":
    check(Path(sys.argv[1]).resolve())
