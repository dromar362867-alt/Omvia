"""Private setup helper. Never use a shell or run commands from client configuration."""
import asyncio
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tomllib

ROOT = Path(__file__).resolve().parent
NAME = "omvia"
LEGACY = "desktop_companion"
CLIENTS = ("Codex", "Claude")
ALL_CLIENTS = (*CLIENTS,"Desktop")
PYTHON = ROOT / "runtime/python.exe"
SCRIPT = ROOT / "companion.py"
HIDDEN = subprocess.CREATE_NO_WINDOW


def command(name):
    exe = shutil.which(name.lower() + ".exe")
    if exe:
        return exe
    home = Path.home()
    candidates = [home / ".local/bin" / (name.lower()+".exe")]
    if name == "Codex":
        apps = Path(os.environ.get("ProgramFiles", r"C:\Program Files")) / "WindowsApps"
        try:
            candidates.extend(sorted(apps.glob("OpenAI.Codex_*__2p2nqsd0c76g0/app/resources/codex.exe"), reverse=True))
        except OSError:
            pass
    return next((str(p) for p in candidates if p.is_file()), None)


def config(name, key_name=NAME):
    if name == "Codex":
        path = Path(os.environ.get("CODEX_HOME") or Path.home()/".codex") / "config.toml"
        key, parser = "mcp_servers", tomllib
    else:
        path = Path(os.environ.get("CLAUDE_CONFIG_DIR") or Path.home()) / ".claude.json"
        key, parser = "mcpServers", json
    if not path.is_file():
        return None
    entry = parser.loads(path.read_text(encoding="utf-8-sig")).get(key, {}).get(key_name)
    return entry


def launch(name):
    return [str(PYTHON), "-I", "-B", str(SCRIPT), name]


def desktop(operation="status"):
    if str(ROOT) not in sys.path:
        sys.path.insert(0,str(ROOT))
    from desktop_client import manage
    return manage(launch("Claude"),operation)


def state(name):
    if name=="Desktop":
        return desktop()
    entry = config(name)
    legacy = entry is None
    if legacy:
        entry = config(name, LEGACY)
    if entry is None:
        return "available" if command(name) else "missing"
    if (not isinstance(entry, dict) or set(entry)-{"command", "args", "type", "env"}
            or entry.get("type","stdio") != "stdio" or entry.get("env")):
        return "custom"
    line = [entry.get("command"), *entry.get("args", [])]
    if legacy and line == launch(name):
        return "source" if command(name) else "missing"
    if line == launch(name):
        return "connected" if command(name) else "orphan"
    if len(line)==3 and line[-1]==name and all(isinstance(v,str) for v in line):
        source = Path(line[1])
        if (source.is_absolute() and source.name=="companion.py"
                and Path(line[0])==source.parent/".venv/Scripts/python.exe"
                and (source.parent/"Native/Companion.csproj").is_file()):
            return "source" if command(name) else "missing"
    return "custom"


def invoke(name, operation, args=(), key=NAME):
    exe = command(name)
    if not exe:
        raise RuntimeError("Client CLI unavailable")
    scope = ["--scope","user"] if name=="Claude" else []
    cmd = [exe, "mcp", operation, *scope, key]
    if args:
        cmd += ["--", *args]
    subprocess.run(cmd, cwd=ROOT, stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL,
                   stderr=subprocess.DEVNULL, creationflags=HIDDEN, timeout=25, check=True)


def change(name, operation):
    if name=="Desktop":
        expected={"connect":"connected","disconnect":"available"}
        if operation not in expected or desktop(operation)!=expected[operation]:
            raise RuntimeError("Could not verify Claude Desktop settings")
        return
    before = state(name)
    if operation=="disconnect" and before=="connected":
        invoke(name,"remove")
        if config(name) is not None:
            raise RuntimeError("Disconnect not verified")
        return
    if (operation, before) not in {("connect","available"),("switch","source")}:
        raise RuntimeError("Settings changed. Refresh the panel.")
    key = LEGACY if operation=="switch" and config(name) is None else NAME
    previous = config(name,key)
    if operation=="switch":
        if state(name)!="source" or not previous or config(name,key)!=previous:
            raise RuntimeError("Settings changed")
        if key==NAME:
            invoke(name,"remove")
    try:
        if config(name) is not None:
            raise RuntimeError("Name already in use")
        invoke(name,"add",launch(name))
        if state(name)!="connected":
            raise RuntimeError("Registration not verified")
        if key==LEGACY:
            if config(name,key)!=previous:
                raise RuntimeError("Legacy registration changed")
            invoke(name,"remove",key=key)
            if config(name,key) is not None:
                raise RuntimeError("Previous registration remains")
    except Exception:
        if key==LEGACY and config(name,key)==previous and state(name)=="connected":
            invoke(name,"remove")
        if key==NAME and previous and config(name) is None:
            invoke(name,"add",[previous["command"], *previous["args"]])
        raise


async def probe(name):
    from mcp import ClientSession, StdioServerParameters
    from mcp.client.stdio import stdio_client
    parameters = StdioServerParameters(command=str(PYTHON),args=launch(name)[1:],cwd=str(ROOT))
    async with stdio_client(parameters) as streams, ClientSession(*streams) as client:
        if (await client.initialize()).serverInfo.name!="Omvia":
            raise RuntimeError("Unexpected MCP server")
        tools = {tool.name for tool in (await client.list_tools()).tools}
        if tools != {"watch_window","open_app","app_plan","app_goal","app_team","find_field","window_region","window_adjust","window_view","window_guide","draft_at","desktop_demo","desktop_sequence","desktop_pointer","desktop_notepad","app_action"}:
            raise RuntimeError("Unexpected tool list")
        result = await client.call_tool("app_action",dict(app="NoSuchCompanionTestProcess",
            title_contains="Companion verification fixture",control="Test",action="invoke"))
        if not result.isError or "found 0" not in result.content[0].text:
            raise RuntimeError("Missing-window guard failed")


async def verify():
    await asyncio.wait_for(asyncio.gather(*(probe(n) for n in CLIENTS)),timeout=35)


def main():
    action = sys.argv[1]
    if action in ("paste","extension"):
        sys.path.insert(0,str(ROOT))
        from offline import run
        run(action)
    elif action=="check":
        asyncio.run(verify())
        print("Both bridges and the window guard passed.")
    elif action=="status":
        for name in ALL_CLIENTS:
            try:
                print(state(name))
            except Exception:
                print("unreadable")
    elif action=="clear":
        import re
        data=Path(os.environ["LOCALAPPDATA"])/"Omvia"
        for directory in (data,data/"Logs",data/"Extensions"):
            if directory.is_symlink() or directory.is_junction():
                raise ValueError("Linked data directory")
        for rel in ("preferences.json","activity.json","dock-position.txt","Extensions/Omvia.mcpb"):
            (data/rel).unlink(missing_ok=True)
        for file in (data/"Logs").glob("crash-*.json"):
            if re.fullmatch(r"crash-\d{8}-\d{6}-\d{7}-[a-f0-9]{32}\.json",file.name):
                file.unlink()
        for directory in (data/"Logs",data/"Extensions",data):
            try:
                directory.rmdir()
            except OSError:
                pass
    elif action=="uninstall":
        failed = False
        for name in ALL_CLIENTS:
            try:
                status = state(name)
                if status=="connected":
                    change(name,"disconnect")
                elif status=="orphan":
                    failed = True
            except Exception:
                failed = True
        return int(failed)
    elif action in {"connect","disconnect","switch"} and sys.argv[2] in ALL_CLIENTS:
        change(sys.argv[2], action)
    else:
        return 2
    return 0


if __name__=="__main__":
    try:
        sys.exit(main())
    except Exception as error:
        print(type(error).__name__ + ". Check the installation and client settings.", file=sys.stderr)
        sys.exit(1)
