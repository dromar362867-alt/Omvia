"""Run --offline for stubbed tests only. --live also requests pad approval."""
from pathlib import Path
from contextlib import AsyncExitStack
import asyncio
import sys
import time
from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client


async def offline():
    """Never open a window or launch the worker."""
    import io, json, base64
    from unittest.mock import AsyncMock, Mock, patch
    import companion as bridge

    async def rejected(call, expected):
        try:
            await call
        except bridge.ToolError as error:
            assert expected in str(error), error
        else:
            raise AssertionError("Expected a tool error")

    move = bridge.Pointer(action="move",app="notepad",title_contains="scratch",x=5,y=10)
    invalid = bridge.Note(action="note",title_contains="scratch",text="OK\U0001f44d")
    arabic = bridge.Note(action="note",title_contains="ملاحظات",text="مرحبًا بالعالم")
    with patch.object(bridge,"agent","Codex",create=True):
        with patch.object(bridge.engine,"run",new_callable=AsyncMock) as run:
            await rejected(bridge.desktop_sequence([move, invalid]),"Action 2 invalid")
            await rejected(bridge.desktop_notepad(invalid.text,invalid.title_contains),"printable")
            await rejected(bridge.desktop_pointer("notepad","a\nb",1,2),"title")
            await rejected(bridge.app_action("a","b","c","invoke","extra"),"Only fill")
            await rejected(bridge.app_action("a","b","c","fill",""),"Only fill")
            await rejected(bridge.draft_at("a","b",1,1,"line\nbreak"),"draft")
            await rejected(bridge.window_guide("a","b",-1,1),"coordinates")
            a=bridge.AppStep(action="fill",control="Draft",text="Sample")
            b=bridge.AppStep(action="invoke",control="Preview")
            await rejected(bridge.app_plan("X","Fixture",[a,a]),"distinct")
            await rejected(bridge.app_plan("X","Fixture",[b,a]),"final")
            run.assert_not_awaited()
            await bridge.app_plan("X","Fixture",[a,b])
            assert run.await_count==1 and len(run.await_args.kwargs["Sequence"])==2
            await bridge.desktop_sequence([move,arabic])
            assert run.await_args.kwargs["Sequence"][1]["Text"]==arabic.text

        png=base64.b64encode(b"\x89PNG\r\n\x1a\nfixture").decode()
        worker=Mock(stdin=io.StringIO(),stdout=io.StringIO(json.dumps(dict(ok=True,message="crop",image=png))+"\n"))
        with patch.object(bridge.engine,"start",return_value=worker):
            response=await bridge.server.call_tool("window_view",dict(app="Fixture",title_contains="Sample"))
            assert response[0].text=="crop" and response[1].type=="image" and response[1].data==png, response
        # Simulate a failed second action. No request may be replayed.
        worker=Mock(stdin=io.StringIO(), stdout=io.StringIO(
            '{"ok":false,"message":"Stopped","step":4,"completed":1}\n'))
        with patch.object(bridge.engine,"start",return_value=worker):
            await rejected(bridge.desktop_sequence([move,arabic]),"Action 2 of 2, checklist step 4")
            assert worker.stdin.getvalue().count("\n")==1
            assert not bridge.engine.busy
    print("Offline validation and partial-action reporting passed.")



async def test(name):
    config = StdioServerParameters(command=sys.executable,
        args=[str(Path(__file__).with_name("companion.py")), name])
    async with stdio_client(config) as streams, ClientSession(*streams) as c:
        await c.initialize()
        tools = await c.list_tools()
        assert {t.name for t in tools.tools} == {'watch_window','open_app','app_plan','find_field','window_view','window_guide','draft_at','app_action','desktop_demo','desktop_pointer','desktop_notepad','desktop_sequence'}
        missing = await c.call_tool("app_action", dict(app="ImpossibleWindowForTest",
            title_contains="TEST", control="Example", action="invoke"))
        assert missing.isError and "found 0" in missing.content[0].text, missing
        times = []
        for _ in range(6):
            start = time.perf_counter()
            result = await c.call_tool('desktop_pointer', dict(
                app='ImpossibleWindowForTest', title_contains='TEST', x=35, y=70))
            times.append(round((time.perf_counter()-start)*1000,1))
            assert result.isError and 'found 0' in result.content[0].text, result
        print(name, "Missing window rejection, milliseconds", times, flush=True)
        for tool, args in [('desktop_notepad',dict(text='a\nb',title_contains='x')),
                           ('desktop_notepad',dict(text='x',title_contains='')),
                           ('desktop_pointer',dict(app='x',title_contains='x',x=-1,y=5))]:
            assert (await c.call_tool(tool,args)).isError
        result=await c.call_tool("desktop_sequence", dict(actions=[
            dict(action="move",app="ImpossibleWindowForTest",title_contains="TEST",x=30,y=35),
            dict(action="note",title_contains="TEST",text="never executed")]))
        assert result.isError and "found 0" in result.content[0].text
        assert "Action 1 of 2, checklist step 1" in result.content[0].text
        assert (await c.call_tool("desktop_sequence",dict(actions=[]))).isError
        if '--live' in sys.argv:
            result = await c.call_tool('desktop_demo',{})
            print(name, result.content[0].text, flush=True)
            assert not result.isError and name+' verified' in result.content[0].text


async def simultaneous():
    """Exercise independent persistent clients without touching a real window."""
    async with AsyncExitStack() as stack:
        clients = []
        for name in ("Codex", "Claude"):
            config = StdioServerParameters(command=sys.executable,
                args=[str(Path(__file__).resolve().with_name("companion.py")), name])
            streams = await stack.enter_async_context(stdio_client(config))
            client = await stack.enter_async_context(ClientSession(*streams))
            await client.initialize()
            clients.append(client)

        async def probe(client):
            result = await asyncio.wait_for(client.call_tool("desktop_pointer", dict(
                app="ImpossibleWindowForTest", title_contains="TEST", x=35, y=70)), 6)
            message = result.content[0].text
            if not result.isError or ("Busy" not in message and "found 0" not in message):
                raise AssertionError(message)
            return "Busy" in message

        busy = 0
        for _ in range(25):
            pair = await asyncio.gather(*(probe(client) for client in clients))
            if all(pair):
                raise AssertionError("Desktop occupied by another session")
            busy += sum(pair)
        for client in clients:
            if await probe(client):
                raise AssertionError("Desktop remained busy")
        print(f"Concurrent probes passed, {busy} busy, {50-busy} missing, both clients recovered.")


async def main():
    await offline()
    if "--offline" in sys.argv:
        return
    await simultaneous()
    for agent in ('Codex','Claude'):
        await test(agent)


if __name__=='__main__':
    asyncio.run(main())
