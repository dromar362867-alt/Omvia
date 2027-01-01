r"""Live test. Both installed AI CLIs, local browser fixtures and manual panel approval.
Run from the project root using .venv\Scripts\python.exe check_dual_browser.py.
"""
import asyncio
import ctypes
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import time
import uuid

import win32gui as gui
import win32process as proc

get_prop=ctypes.windll.user32.GetPropW
get_prop.argtypes=[ctypes.c_void_p,ctypes.c_wchar_p]
get_prop.restype=ctypes.c_void_p
ROOT = Path(__file__).resolve().parent
BIN = ROOT / "Checks/bin"
APPS = {
    "Codex": ("chrome", r"C:\Program Files\Google\Chrome\Application\chrome.exe", "17 + 26 + 38", 81),
    "Claude": ("msedge", r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", "19 + 24 + 33", 76)
}


def serve(name, folder, caption, handle, pid):
    import companion
    from mcp.server.fastmcp import FastMCP
    companion.agent = name
    server = FastMCP("Local page test", lifespan=companion.lifespan)
    used = False
    def ready(who):
        return folder / (who + ".ready")

    @server.tool()
    async def enter_total(total: int) -> str:
        """Enter the sum on this agent's temporary test page once. Wait for separate user approval."""
        nonlocal used
        if used or total != APPS[name][3]:
            raise ValueError("Only the correct fixture total can be entered once.")
        used = True
        ready(name).write_text(str(companion.engine.start().pid))
        for _ in range(350):
            if all(ready(who).exists() and ready(who).stat().st_size for who in APPS):
                break
            await asyncio.sleep(.1)
        else:
            raise ValueError("Peer did not reach the barrier. Nothing sent.")
        if (not gui.IsIconic(handle) or proc.GetWindowThreadProcessId(handle)[1] != pid
                or not gui.GetWindowText(handle).startswith(caption)):
            raise ValueError("Fixture unavailable.")
        try:
            response = await companion.app_action(APPS[name][0], caption, "Test total", "fill", str(total))
            if "interrupted_by_user" in response:
                return response
        except companion.ToolError as exc:
            if "Readback unavailable" not in str(exc):
                raise
        for _ in range(100):
            if (gui.IsWindow(handle) and proc.GetWindowThreadProcessId(handle)[1] == pid
                    and gui.GetWindowText(handle).startswith(caption + " PASS ")):
                return "The disposable page confirmed the exact value."
            await asyncio.sleep(.1)
        raise ValueError("Could not confirm. Do not retry.")

    server.run(transport="stdio")


def start_agent(name, folder, caption, handle, pid):
    args = [str(Path(__file__).resolve()), "serve", name, str(folder), caption, str(handle), str(pid)]
    prompt = (f"Live user-requested test of Omvia. Add {APPS[name][2]} mentally, then use "
              "only the localtest MCP enter_total tool exactly once with that integer. It can affect only "
              "a temporary local page made for this test. The user will approve on a separate panel. "
              "No other tools, no files, no shell, no retries. Report the tool result in one sentence.")
    if name == "Codex":
        cmd = ["codex", "exec", "--ephemeral", "--ignore-user-config", "--skip-git-repo-check",
               "--sandbox", "read-only", "-c", "mcp_servers.localtest.command="+json.dumps(sys.executable),
               "-c", "mcp_servers.localtest.args="+json.dumps(args),
               "-c", 'mcp_servers.localtest.tools.enter_total.approval_mode="approve"',
               "-c", "mcp_servers.localtest.tool_timeout_sec=135", prompt]
    else:
        config = {"mcpServers":{"localtest":{"command":sys.executable,"args":args}}}
        cmd = ["claude", "-p", prompt, "--no-session-persistence", "--strict-mcp-config",
               "--setting-sources", "project", "--tools", "", "--mcp-config", json.dumps(config),
               "--allowedTools", "mcp__localtest__enter_total"]
    with (folder / (name+".out")).open("w") as out, (folder / (name+".err")).open("w") as err:
        return subprocess.Popen(cmd,cwd=folder,stdout=out,stderr=err,stdin=subprocess.DEVNULL,
                                creationflags=subprocess.CREATE_NO_WINDOW)


def run(folder):
    browsers, agents, windows, titles = {}, {}, {}, {}
    try:
        for name, (_, exe, _, value) in APPS.items():
            title = titles[name] = name+" demo "+uuid.uuid4().hex[:12]
            page = folder / (name+".html")
            page.write_text(f"""<!doctype html><title>{title}</title>
                <label>Test total<input aria-label="Test total"></label>
                <script>document.querySelector('input').oninput=function(){{
                    if(this.value==='{value}'){{this.readOnly=true;
                    document.title='{title} PASS '+Date.now();}}
                }}</script>""")
            browsers[name] = subprocess.Popen([exe,"--user-data-dir="+str(folder/(name+"Profile")),
                "--no-first-run","--no-default-browser-check","--disable-background-mode","--disable-sync",
                "--force-renderer-accessibility","--disable-background-networking",page.as_uri()],
                stderr=subprocess.DEVNULL,stdout=subprocess.DEVNULL)
        def find(h, _):
            if gui.IsWindowVisible(h):
                for who, browser in browsers.items():
                    if proc.GetWindowThreadProcessId(h)[1]==browser.pid and gui.GetWindowText(h).startswith(titles[who]):
                        windows[who]=h
            return True
        deadline=time.monotonic()+15
        while len(windows)<2:
            gui.EnumWindows(find,None)
            if time.monotonic()>deadline:
                raise RuntimeError("Isolated browser did not start")
            time.sleep(.1)
        time.sleep(4)
        for name,h in windows.items():
            if proc.GetWindowThreadProcessId(h)[1]!=browsers[name].pid or not gui.GetWindowText(h).startswith(titles[name]):
                raise RuntimeError("Wrong fixture")
            gui.ShowWindow(h,6 if gui.GetForegroundWindow()==h else 7)
        time.sleep(1)
        if not all(gui.IsIconic(h) for h in windows.values()):
            raise RuntimeError("Could not minimize")
        print("Both isolated windows minimized. Starting actual clients.",flush=True)
        start=time.monotonic()
        for name in APPS:
            agents[name]=start_agent(name,folder,titles[name],windows[name],browsers[name].pid)
        passed, announced = {}, set()
        samples=moves=both=0
        post_changes=set()
        confirmed_at=None
        pointer=gui.GetCursorPos()
        while time.monotonic()-start<145:
            for name,h in windows.items():
                if not gui.IsWindow(h) or proc.GetWindowThreadProcessId(h)[1]!=browsers[name].pid:
                    raise RuntimeError(f"{name} fixture closed or replaced")
                if not gui.IsIconic(h) or gui.GetForegroundWindow()==h:
                    if confirmed_at is None:
                        raise RuntimeError(f"{name} left background before both confirmations")
                    if name not in post_changes:
                        print(f"{name} left background {time.monotonic()-confirmed_at:.2f}s after confirmations",flush=True)
                        post_changes.add(name)
                title=gui.GetWindowText(h)
                if title.startswith(titles[name]+" PASS ") and name not in passed:
                    passed[name]=int(title.split(" PASS ")[1].split()[0])
                    print(name,"exact total confirmed by page",flush=True)
                    if len(passed)==2:
                        confirmed_at=time.monotonic()
                        print("Both page results received. Monitoring until clients exit.",flush=True)
                if name not in announced and (folder/(name+".ready")).exists() and (folder/(name+".ready")).stat().st_size:
                    print(name,"called its tool",flush=True)
                    announced.add(name)
            pointer_now=gui.GetCursorPos()
            moves+=int(pointer_now!=pointer)
            pointer=pointer_now
            samples+=1
            if len(announced)==2:
                dock=gui.FindWindow(None,"Omvia \u00b7 Agents")
                active=0
                if dock and gui.IsWindowVisible(dock):
                    # Hub publishes the active worker IDs as window properties.
                    active=sum(bool(get_prop(dock,"Worker-"+(folder/(who+".ready")).read_text())) for who in APPS)
                if active==2:
                    if both==0:
                        print("BOTH ROWS READY",flush=True)
                    both+=1
            if all(p.poll() is not None for p in agents.values()):
                break
            if any(p.poll() is not None and name not in announced for name,p in agents.items()):
                time.sleep(1)
                break
            time.sleep(.025)
        print(f"Samples {samples}, pointer changes {moves}, simultaneous panel samples {both}, confirmed {list(passed)}",flush=True)
        if len(passed)==2:
            print("Page event separation (ms)",abs(passed["Codex"]-passed["Claude"]))
        for name,p in agents.items():
            print(name,p.poll(),(folder/(name+".out")).read_text(errors="replace")[-350:])
            if name not in passed:
                print((folder/(name+".err")).read_text(errors="replace")[-700:])
        if post_changes:
            raise RuntimeError("Both actions completed but a test window left the background afterward")
        if len(passed)!=2 or not both or any(p.poll()!=0 for p in agents.values()):
            raise RuntimeError("Concurrent live action not confirmed")
    finally:
        for child in agents.values():
            if child.poll() is None:
                child.terminate()
                child.wait()
        for name,h in windows.items():
            if gui.IsWindow(h) and proc.GetWindowThreadProcessId(h)[1]==browsers[name].pid:
                gui.PostMessage(h,0x10,0,0)
        for browser in browsers.values():
            try:
                browser.wait(timeout=4)
            except subprocess.TimeoutExpired:
                browser.terminate()
                browser.wait()


if __name__=="__main__":
    if sys.argv[1:]:
        _,_,name,folder,title,h,pid=sys.argv
        serve(name,Path(folder),title,int(h),int(pid))
    else:
        with tempfile.TemporaryDirectory(dir=BIN,prefix="dual-",ignore_cleanup_errors=True) as folder:
            run(Path(folder))
