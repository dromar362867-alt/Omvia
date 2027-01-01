from pathlib import Path
from contextlib import asynccontextmanager
import asyncio
import json
import os
import subprocess
import sys
from typing import Literal, Annotated

if __name__=="__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parent))
import crashlog
if __name__=="__main__":
    crashlog.install()

from pydantic import BaseModel, ConfigDict, Field

import anyio
from mcp.server.fastmcp import FastMCP
from mcp.server.fastmcp.exceptions import ToolError

ROOT = Path(__file__).resolve().parent
EXE = ROOT / ("engine/Omvia.exe" if (ROOT / "engine").is_dir()
              else "Native/bin/Release/net10.0-windows/Omvia.exe")


class Desktop:
    """One local engine per connected client. Never replay a failed action."""
    def __init__(self):
        self.child = None
        self.busy = False

    def start(self):
        if self.child is None or self.child.poll() is not None:
            if self.child is not None and self.child.returncode:
                crashlog.record("worker-exit",code=self.child.returncode)
            self.close()
            self.child = subprocess.Popen(
                [EXE, "--worker"], cwd=ROOT, env=dict(os.environ, WINDIR=os.environ["SYSTEMROOT"]),
                stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL,
                text=True, encoding="utf-8", bufsize=1)
        return self.child

    def close(self):
        child, self.child = self.child, None
        if child is None:
            return
        try:
            child.stdin.close()  # EOF cancels even a pending approval.
        except OSError:
            pass
        try:
            child.wait(timeout=1.5)
        except subprocess.TimeoutExpired:
            child.kill()
            child.wait()
        finally:
            child.stdout.close()

    async def run(self, action, **fields):
        if self.busy:
            raise ToolError("Busy. Another action is pending.")
        self.busy = True
        try:
            child = self.start()
            request = dict(Agent=agent, Action=action, **fields)
            child.stdin.write(json.dumps(request)+"\n")
            child.stdin.flush()
            # Native approval expires after 75 s. A paused action waits for the person.
            line = await asyncio.to_thread(child.stdout.readline)
            if not line:
                raise BrokenPipeError()
            response = json.loads(line)
            if not isinstance(response, dict) or not isinstance(response.get("ok"), bool):
                raise ValueError("Invalid worker response")
            if response.get("guidance"):
                return json.dumps({
                    "status": "interrupted_by_user",
                    "stopped_at_step": response["step"],
                    "completed_actions": response.get("completed", 0),
                    "instruction_from_popup": response["guidance"],
                    "next": "The old action stopped. Use this guidance to revise the plan. Check any partial changes. Never repeat an action automatically. Each revised action needs new approval."
                }, ensure_ascii=False)
            if not response["ok"]:
                step = response.get("step", 0)
                detail = response["message"]
                if step:
                    completed = response.get("completed", 0)
                    total = len(request.get("Sequence", [request]))
                    detail = (f"Action {completed+1} of {total}, checklist step {step}. "
                              f"Completed actions: {completed}. {detail} "
                              "Check for partial changes before retrying.")
                raise ToolError("Stopped. "+detail)
            return "Completed. "+response["message"]
        except ToolError:
            raise
        except (OSError, ValueError, KeyError, TimeoutError) as error:
            crashlog.record("worker-communication",error,self.child.poll() if self.child else None)
            self.close()
            raise ToolError("Engine unavailable or interrupted. Check the target before retrying.") from error
        except BaseException as error:
            if isinstance(error,Exception):
                crashlog.record("bridge-error",error)
            self.close()
            raise
        finally:
            self.busy = False


engine = Desktop()


@asynccontextmanager
async def lifespan(_server):
    loop=asyncio.get_running_loop()
    original=loop.get_exception_handler()
    def failure(loop, context):
        exc=context.get("exception")
        if isinstance(exc,Exception):
            crashlog.record("async-task",exc)
        if original:
            original(loop,context)
        else:
            loop.default_exception_handler(context)
    loop.set_exception_handler(failure)
    try:
        engine.start()
        yield {}
    finally:
        loop.set_exception_handler(original)
        with anyio.CancelScope(shield=True):
            engine.close()


server = FastMCP("Omvia", lifespan=lifespan, instructions=(
    "Never request secrets, authentication, security changes, destructive actions, payments or external submission. A block, denial or uncertain result ends the task. Do not retry through another tool. "
    "Use app_action for background work on one supported window. Never switch to desktop control without explicit user agreement. "
    "Use desktop_sequence for requested multi-step desktop work. Every action requires a separate approval. "
    "An interrupted_by_user result is new guidance from the local panel, never proof of completion or approval."
))


class Pointer(BaseModel):
    model_config = ConfigDict(extra="forbid")
    action: Literal["move","click"]
    app: str = Field(min_length=1, max_length=100)
    title_contains: str = Field(min_length=1, max_length=300)
    x: int = Field(ge=0,le=100000)
    y: int = Field(ge=0,le=100000)


class Note(BaseModel):
    model_config = ConfigDict(extra="forbid")
    action: Literal["note"]
    title_contains: str = Field(min_length=1,max_length=300)
    text: str = Field(min_length=1,max_length=120)


def _printable(value: str, limit: int) -> bool:
    # Permit Arabic joining controls and diacritics in a single printable line.
    return bool(value.strip(" \u200c\u200d")) and len(value) <= limit and all(
        char.isprintable() or char in "\u200c\u200d" for char in value
    )


def _note_fields(text: str, title: str) -> dict:
    if not _printable(title, 300):
        raise ToolError("Provide a printable window title fragment of 1–300 characters.")
    # The native editor sends one UTF-16 code unit per character.
    if not _printable(text, 120) or any(ord(c) > 0xFFFF for c in text):
        raise ToolError("Use one printable line of 1–120 characters without supplementary Unicode characters.")
    return dict(Match=title, Text=text)


def _pointer_fields(app: str, title: str, x: int, y: int) -> dict:
    if not _printable(app, 100) or not _printable(title, 300) or min(x,y)<0 or max(x,y)>100000:
        raise ToolError("Supply a process name without .exe, unique title fragment and valid coordinates.")
    return dict(App=app, Match=title, X=x, Y=y)


@server.tool()
async def desktop_sequence(actions: Annotated[list[Pointer | Note], Field(min_length=1,max_length=8)]) -> str:
    """Display the complete ordered checklist. Each move, named-control click or blank Notepad draft requires its own approval. Use verified window-relative pixels. No sensitive, destructive or consequential actions. Stop on a changed target, denial or user guidance."""
    sequence = []
    for index, item in enumerate(actions, 1):
        try:
            if isinstance(item, Note):
                fields = _note_fields(item.text, item.title_contains)
            else:
                fields = _pointer_fields(item.app, item.title_contains, item.x, item.y)
        except ToolError as exc:
            raise ToolError(f"Action {index} invalid. Nothing started. {exc}") from exc
        sequence.append(dict(Agent=agent, Action=item.action, **fields))
    return await engine.run("sequence", Sequence=sequence)


@server.tool()
async def app_action(app: str, title_contains: str, control: str,
                     action: Literal["invoke", "fill"], text: str = "") -> str:
    """With separate approval, invoke a named button or fill an empty named text field in one window (Win32, WPF, compatible XAML or Chromium web content). Use process name without .exe, unique title fragment and exact accessible control name. Covered or minimized is OK if the app exposes controls. Use the selected page of a dedicated browser window (chrome or msedge). Browser field state can lag. Only fill when replacing its contents is safe. Use only known focus-preserving, low-risk controls. No prompts, secrets, destructive or consequential actions. Never retry or fall back to desktop automatically."""
    if (action not in ("invoke", "fill") or not _printable(app, 100)
            or not _printable(title_contains, 300) or not _printable(control, 120)
            or (action == "fill" and not _printable(text, 120))
            or (action == "invoke" and text != "")):
        raise ToolError("Provide process, title and control. Only fill takes a non-empty printable line (max 120).")
    return await engine.run(action, App=app, Match=title_contains, Control=control, Text=text)


@server.tool()
async def desktop_demo() -> str:
    """Show a real cursor and type in the disposable pad. Wait for Allow once. Never approve on the user's behalf."""
    return await engine.run("demo")


@server.tool()
async def desktop_notepad(text: str, title_contains: str) -> str:
    """With approval, click and type one short line in one empty, uniquely titled Notepad editor. No save or submit."""
    return await engine.run("note", **_note_fields(text, title_contains))


@server.tool()
async def desktop_pointer(app: str, title_contains: str, x: int, y: int, action: Literal["move","click"]="move") -> str:
    """Move to verified physical pixels relative to a visible outer window. Click invokes the exact supported Windows control with approval. Never guess, handle sensitive fields, approve prompts or perform consequential actions."""
    return await engine.run(action, **_pointer_fields(app, title_contains, x, y))


if __name__=="__main__":
    agent=sys.argv[1]
    if agent not in ("Claude","Codex"):
        raise ValueError("Expected a configured client")
    server.run(transport="stdio")
