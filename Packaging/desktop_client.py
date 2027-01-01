"""Claude Desktop's local stdio settings, independent of Claude Code."""
import json
import os
import tempfile
from pathlib import Path

def profile():
    roots=[Path(os.environ["APPDATA"])/"Claude",
           Path(os.environ["LOCALAPPDATA"])/"Packages/Claude_pzs8sxrjxfjjc/LocalCache/Roaming/Claude"]
    folders=[folder for folder in roots if folder.is_dir()]
    if len(folders)!=1:
        return None
    return folders[0]/"claude_desktop_config.json"

def unique(pairs):
    data=dict(pairs)
    if len(data)!=len(pairs):
        raise ValueError("Duplicate configuration key")
    return data

def manage(launch,operation="status"):
    path=profile()
    if path is None:
        return "missing" if operation=="status" else "unavailable"
    def snapshot():
        return path.read_bytes() if path.exists() else None
    original=snapshot()
    doc={} if original is None else json.loads(original.decode("utf-8-sig"),object_pairs_hook=unique)
    entries=doc.setdefault("mcpServers",{})
    entry={"command":launch[0],"args":launch[1:]}
    state="available" if "omvia" not in entries else "connected" if entries["omvia"]==entry else "custom"
    if operation=="status":
        return state
    if operation=="connect" and state=="available":
        entries["omvia"]=entry
    elif operation=="disconnect" and state=="connected":
        del entries["omvia"]
    else:
        raise ValueError("Registration changed")
    with tempfile.NamedTemporaryFile(dir=path.parent,delete=False) as f:
        temp=Path(f.name)
    try:
        temp.write_text(json.dumps(doc,indent=2,allow_nan=False),encoding="utf-8")
        if snapshot()!=original:
            raise ValueError("Settings changed")
        if original is None:
            temp.rename(path)
        else:
            temp.replace(path)
    finally:
        temp.unlink(missing_ok=True)
    return manage(launch)
