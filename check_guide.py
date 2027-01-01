"""Test the actual MCP bridges without approving any desktop action."""
import asyncio
import json
from pathlib import Path
import sys
import tempfile

from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client

ROOT = Path(__file__).resolve().parent
HELPER = ROOT / "Checks/bin/Release/net10.0-windows/Checks.dll"


def serve_under_test(name, pid_file):
    # Use the production bridge and its idempotent startup. Only this private
    # test process reports the worker PID; real MCP sessions expose no PID.
    import companion

    companion.agent = name
    try:
        worker = companion.engine.start()
        Path(pid_file).write_text(str(worker.pid), encoding="ascii")
        companion.server.run(transport="stdio")
    finally:
        companion.engine.close()


async def test(name):
    with tempfile.TemporaryDirectory(prefix="companion-guide-") as temp:
        pid_file = Path(temp) / "worker.pid"
        config = StdioServerParameters(
            command=sys.executable,
            args=[str(Path(__file__).resolve()), "--serve", name, str(pid_file)],
        )
        async with stdio_client(config) as streams, ClientSession(*streams) as client:
            await client.initialize()
            pid = int(pid_file.read_text(encoding="ascii"))
            task = asyncio.create_task(client.call_tool("desktop_demo", {}))
            helper = None
            try:
                helper = await asyncio.create_subprocess_exec(
                    "dotnet", str(HELPER), "--guide", name, str(pid)
                )
                if await asyncio.wait_for(helper.wait(), 12) != 0:
                    raise AssertionError("The guidance UI check failed")
                result = await asyncio.wait_for(task, 6)
                if result.isError:
                    raise AssertionError(result.content)
                response = json.loads(result.content[0].text)
                expected = "Use a shorter greeting for " + name + " ✓"
                if (response["status"] != "interrupted_by_user"
                        or response["instruction_from_popup"] != expected
                        or response["stopped_at_step"] != 1):
                    raise AssertionError("Guidance was not returned at the approval step")
                print(name, "guidance received, draft preserved, original action stopped", flush=True)
            finally:
                if helper is not None and helper.returncode is None:
                    helper.kill()
                    await helper.wait()
                if not task.done():
                    task.cancel()
                await asyncio.gather(task, return_exceptions=True)


async def main():
    if not HELPER.is_file():
        raise SystemExit("Build the helper with dotnet build Checks -c Release")
    for name in ("Codex", "Claude"):
        await test(name)


if __name__ == "__main__":
    if len(sys.argv) == 4 and sys.argv[1] == "--serve" and sys.argv[2] in ("Codex", "Claude"):
        serve_under_test(sys.argv[2], sys.argv[3])
    else:
        asyncio.run(main())
