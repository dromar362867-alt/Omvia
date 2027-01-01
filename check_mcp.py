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
            await rejected(bridge.window_region("X","Fixture","view"),"mode")
            await rejected(bridge.window_adjust("X","Fixture","Volume","drag",20),"adjustment")
            await rejected(bridge.window_adjust("X","Fixture","Zoom","drag"),"adjustment")
            await rejected(bridge.window_adjust("X","Fixture","Items","down",1),"adjustment")
            run.assert_not_awaited()
            await bridge.window_adjust("X","Fixture","Items","up")
            run.assert_awaited_once_with("scroll",App="X",Match="Fixture",Control="Items",X=-1,Y=0)
            run.reset_mock()
            await bridge.app_plan("X","Fixture",[a,b])
            assert run.await_count==1 and len(run.await_args.kwargs["Sequence"])==2
            await bridge.desktop_sequence([move,arabic])
            assert run.await_args.kwargs["Sequence"][1]["Text"]==arabic.text

        # Test the goal loop with synthetic receipts. Never run a real worker here.
        page=bridge.GoalRound(steps=[a,b])
        def receipt(count=0, transition="none", labels=("Field · Draft","Button · Preview"), ref="ref"):
            return dict(ok=True,message=json.dumps(dict(completed=count,verified_fills=min(count,1),
                transition=transition,labels=labels,labels_withheld=labels is None,snapshot=ref,goal="unverified")))
        async def simulate(expected, replies, plans=2, completed=0):
            live=Mock()
            live.poll.return_value=None
            static=dict(ok=True,message="Static checks passed.")
            with patch.object(bridge.engine,"child",live), patch.object(bridge.engine,"_run",
                    side_effect=[static]*plans+replies+[dict(ok=True)]) as send:
                result=json.loads(await bridge.app_goal("Fixture","Sample",[page]*plans))
                assert result["stop"]==expected and result["completed"]==completed,result
                assert "ref" not in json.dumps(result) and "Draft" not in json.dumps(result)
                calls=send.await_args_list
                assert [c.args[0] for c in calls]==["preflight"]*plans+["watch"]+["plan"]*(len(replies)-1)+["discard"]
                assert all(c.kwargs["live"] is live for c in calls[1:])
                assert not bridge.engine.busy
                return result

        await simulate("control_missing",[receipt(labels=["Button · Preview"])])
        await simulate("no_snapshot",[receipt(ref=None)])
        await simulate("malformed",[dict(ok=True,message="broken")])
        await simulate("transition_unknown",[receipt(),receipt(2,"unknown")],completed=2)
        await simulate("no_transition",[receipt(),receipt(2)],completed=2)
        await simulate("partial",[receipt(),receipt(1)],completed=1)
        await simulate("blocked",[receipt(),dict(ok=False,completed=1,message="private")],completed=1)
        note=await simulate("interrupted_by_user",[receipt(),dict(ok=False,completed=0,guidance="stop")])
        assert note["instruction_from_popup"]=="stop"
        final=await simulate("finished",[receipt(),receipt(2,"observed",ref="second"),
            receipt(2,"observed",ref="third"),receipt(2,ref=None)],plans=3,completed=6)
        assert final["rounds"]==3 and final["verified_fills"]==3 and final["transitions"]==2
        with bridge.engine.exclusive():
            await rejected(bridge.app_goal("Fixture","Sample",[page]),"Busy")
        print("Goal stops, exclusivity, cleanup and three rounds passed.")

        # Exercise cancellation while both workers are waiting, without launching any apps.
        targets=[bridge.TeamTarget(app="Fixture",title_contains=t,budget=1) for t in ("Alpha","Beta")]
        tasks=[bridge.TeamStep(lane=i,action="fill",control="Notes",text="Private") for i in (1,2)]
        waiting=asyncio.Event()
        class Stub:
            def __init__(self):
                self.child=Mock()
                self.child.poll.return_value=None
                self.calls=[]
                self.closed=False
            def close(self):
                self.closed=True
            async def _run(self,action,**args):
                self.calls.append(action)
                if action=="assign":
                    return dict(ok=True,message=str(args["Lane"]))
                if action=="watch":
                    if all("watch" in w.calls for w in workers):
                        waiting.set()
                    await asyncio.Event().wait()
                assert action=="discard"
                return dict(ok=True)
        workers=[Stub(),Stub()]
        with patch.object(bridge,"Desktop",side_effect=workers):
            pending=asyncio.create_task(bridge.app_team(targets,tasks))
            await asyncio.wait_for(waiting.wait(),3)
            await rejected(bridge.app_goal("Fixture","Sample",[page]),"Busy")
            pending.cancel()
            try:
                await pending
            except asyncio.CancelledError:
                pass
            else:
                raise AssertionError("Team cancellation lost")
        assert all(w.closed and w.calls==["assign","watch","discard"] for w in workers)
        assert not bridge.engine.busy

        # Paired lanes never issue a plan on a missing, denied or late first map.
        for initial,reason in [(dict(ok=False),"blocked"),(receipt(),"control_missing"),
                               (dict(ok=True,message="invalid"),"malformed"),(None,"peer_unready")]:
            workers=[Stub(),Stub()]
            good=receipt(labels=["Field · Notes"])
            async def simulate_peer(action,**args):
                if action=="assign":
                    return dict(ok=True,message="B")
                if action=="watch":
                    if initial is not None:
                        return initial
                    await asyncio.sleep(.05)
                    return good
                assert action=="discard"
                return dict(ok=True)
            workers[0]._run=AsyncMock(side_effect=[dict(ok=True,message="A"),good,dict(ok=True)])
            workers[1]._run=AsyncMock(side_effect=simulate_peer)
            timeout=bridge.anyio.move_on_after
            with patch.object(bridge,"Desktop",side_effect=workers), patch.object(
                    bridge.anyio,"move_on_after",side_effect=lambda seconds:timeout(.01 if initial is None else 1)):
                report=await asyncio.wait_for(bridge.app_team(targets,tasks,paired=True),2)
            assert [lane["stop"] for lane in json.loads(report)["lanes"]]==["peer_unready",reason],report
            assert all(w.closed and [c.args[0] for c in w._run.await_args_list]==["assign","watch","discard"] for w in workers)
        print("Paired denial, missing control, malformed map and delayed peer stopped before plan.")

        # A malformed or withheld final receipt must never start the dependent lane.
        for bad in [dict(ok=True,message="invalid"),receipt(1,labels=None),dict(ok=False,guidance="private")]:
            workers=[Stub(),Stub()]
            first,second=workers
            first._run=AsyncMock(side_effect=[dict(ok=True,message="A"),receipt(labels=["Field · Notes"]),bad,dict(ok=True)])
            with patch.object(bridge,"Desktop",side_effect=workers):
                report=await bridge.app_team(targets,tasks,handoff=True)
            assert first._run.await_args_list[2].kwargs["Delegate"] is True
            assert second.calls==["assign"] and json.loads(report)["lanes"][1]["stop"]=="not_started"
            assert "private" not in report.lower() and all(w.closed for w in workers)
        print("Team cancellation, exclusivity and handoff stops passed.")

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
    catalog=[tool.model_dump(mode="json",exclude_none=True) for tool in await bridge.server.list_tools()]
    size=len(json.dumps(catalog,separators=(",",":"),ensure_ascii=False).encode())
    print(f"Discovery: {len(catalog)} tools, {size} UTF-8 bytes, instructions {len(bridge.server.instructions.encode())} bytes.")
    print("Offline validation and partial-action reporting passed.")



async def test(name):
    config = StdioServerParameters(command=sys.executable,
        args=[str(Path(__file__).with_name("companion.py")), name])
    async with stdio_client(config) as streams, ClientSession(*streams) as c:
        await c.initialize()
        tools = await c.list_tools()
        assert {t.name for t in tools.tools} == {'watch_window','open_app','app_plan','app_goal','app_team','find_field','window_region','window_adjust','window_view','window_guide','draft_at','app_action','desktop_demo','desktop_pointer','desktop_notepad','desktop_sequence'}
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
