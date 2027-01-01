"""Check the shipped MCP transport with temporary profiles and nonexistent windows."""
import asyncio
import os
from pathlib import Path
import tempfile
from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client

async def test(agent):
    work = Path(__file__).resolve().parent/"work"
    app = work/"app"
    with tempfile.TemporaryDirectory(dir=work, prefix="client-") as temp:
        env = dict(os.environ, LOCALAPPDATA=temp, APPDATA=temp, HOME=temp, USERPROFILE=temp)
        config = StdioServerParameters(command=str(app/"runtime/python.exe"),
            args=["-I","-B",str(app/"companion.py"),agent], cwd=app, env=env)
        async with stdio_client(config) as streams, ClientSession(*streams) as client:
            await client.initialize()
            names = {t.name for t in (await client.list_tools()).tools}
            assert {"watch_window","app_goal","app_team","app_plan","window_region","window_adjust","window_view","find_field","open_app"} <= names
            dummy = dict(app="MissingOmviaFixture",title_contains="Disposable")
            args = dict(dummy,steps=[dict(action="fill",control="Draft",text="Fixture"),dict(action="invoke",control="Preview")])
            for name, request, expected in [
                ("window_region",dict(dummy,mode="ocr"),"found 0"),
                ("window_region",dict(dummy,mode="compare"),"found 0"),
                ("window_adjust",dict(dummy,action="drag",control="Zoom",value=40),"found 0"),
                ("window_adjust",dict(dummy,action="down",control="Items"),"found 0"),
                ("watch_window",dict(dummy,continuation=True),"found 0"),
                ("app_plan",dict(args,snapshot="invalid"),"stale observation"),
                ("app_plan",dict(dummy,steps=[dict(action="fill",control=c,text="Fixture")
                    for c in ("Draft","Notes","Title","Subject","Comment")]),"validation"),
                ("watch_window",dummy,"found 0"),("app_plan",args,"found 0"),
                ("app_plan",dict(dummy,steps=[dict(action="invoke",control="Send")]),"blocked"),
                ("open_app",dict(app="UnsupportedFixture"),"validation")]:
                result = await client.call_tool(name,request)
                assert result.isError and expected in result.content[0].text.lower(), result
            targets=[dict(dummy,budget=1)]*2
            steps=[dict(args["steps"][0],lane=i) for i in (1,2)]
            for request,reason in [
                (dict(targets=targets,steps=steps),"assignment blocked"),
                (dict(targets=targets,steps=steps+[dict(steps[1],control="Title")]),"budget"),
                (dict(targets=targets,steps=[dict(args["steps"][1],lane=1),steps[1]],handoff=True),"end with a fill"),
                (dict(targets=targets,steps=[steps[0],dict(steps[1],lane=3)]),"validation")]:
                result=await client.call_tool("app_team",request)
                assert result.isError and reason in result.content[0].text.lower(),result
            page=dict(steps=args["steps"])
            for pages in ([],[page]*4,[dict(steps=args["steps"][:1]),page],
                          [page,dict(steps=args["steps"]*3)]):
                result=await client.call_tool("app_goal",dict(dummy,rounds=pages))
                assert result.isError, result
            forbidden=dict(steps=[dict(action="invoke",control="Send")])
            result=await client.call_tool("app_goal",dict(dummy,rounds=[page,forbidden]))
            import json
            assert result.structuredContent is None
            assert json.loads(result.content[0].text)==dict(rounds=0,completed=0,verified_fills=0,
                transitions=0,stop="blocked",goal="unverified"),result
            print(agent,len(names),"tools and rejection paths passed.")

if __name__=="__main__":
    for name in ("Claude","Codex"):
        asyncio.run(test(name))
