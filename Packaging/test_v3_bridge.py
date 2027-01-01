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
            assert {"watch_window","app_plan","window_view","find_field","open_app"} <= names
            dummy = dict(app="MissingOmviaFixture",title_contains="Disposable")
            args = dict(dummy,steps=[dict(action="fill",control="Draft",text="Fixture"),dict(action="invoke",control="Preview")])
            for name, request, expected in [
                ("watch_window",dict(dummy,continuation=True),"found 0"),
                ("app_plan",dict(args,snapshot="invalid"),"stale observation"),
                ("app_plan",dict(dummy,steps=[dict(action="fill",control=c,text="Fixture")
                    for c in ("Draft","Notes","Title","Subject","Comment")]),"validation"),
                ("watch_window",dummy,"found 0"),("app_plan",args,"found 0"),
                ("app_plan",dict(dummy,steps=[dict(action="invoke",control="Send")]),"blocked"),
                ("open_app",dict(app="UnsupportedFixture"),"validation")]:
                result = await client.call_tool(name,request)
                assert result.isError and expected in result.content[0].text.lower(), result
            print(agent,len(names),"tools and seven rejection paths passed.")

if __name__=="__main__":
    for name in ("Claude","Codex"):
        asyncio.run(test(name))
