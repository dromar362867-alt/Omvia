"""Exercise approved Notepad actions in new, uniquely named files only."""
import argparse
import asyncio
from pathlib import Path
import subprocess
import sys
from uuid import uuid4

from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client


async def note(name):
    root = Path(__file__).resolve().parent
    folder = root / "Test pads"
    folder.mkdir(exist_ok=True)
    tag = f"Companion-{name}-{uuid4().hex[:10]}"
    file = folder / (tag + ".txt")
    file.touch(exist_ok=False)
    subprocess.Popen(["notepad.exe", str(file)], stdin=subprocess.DEVNULL,
                     stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    await asyncio.sleep(2)
    config = StdioServerParameters(command=sys.executable, args=[str(root / "companion.py"), name])
    async with stdio_client(config) as streams, ClientSession(*streams) as client:
        await client.initialize()
        result = await client.call_tool("desktop_notepad", dict(
            text="Hello from " + name + "!", title_contains=tag))
        message = result.content[0].text
        print(name, message, flush=True)
        return not result.isError and "readback verified" in message


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("agents", nargs="+", choices=("Codex", "Claude"))
    for agent in parser.parse_args().agents:
        if not asyncio.run(note(agent)):
            sys.exit(1)
