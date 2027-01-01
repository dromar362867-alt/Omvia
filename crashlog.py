"""Local diagnostics. Never store raw messages, tracebacks, paths, prompts or arguments."""
import datetime as dt
import json
import os
from pathlib import Path
import re
import sys
import threading
import uuid


def record(kind, error=None, code=None):
    try:
        root=Path(__file__).resolve().parent
        folder=(root/"Data" if (root/"portable.flag").exists() else Path(os.environ["LOCALAPPDATA"])/"Omvia")/"Logs"
        folder.mkdir(parents=True,exist_ok=True)
        now=dt.datetime.now(dt.timezone.utc)
        name=f"crash-{now:%Y%m%d-%H%M%S-%f}0-{uuid.uuid4().hex}.json"
        frames=[]
        tb=error.__traceback__ if isinstance(error,BaseException) else None
        while tb and len(frames)<20:
            frames.append(f"{tb.tb_frame.f_code.co_name}:{tb.tb_lineno}")
            tb=tb.tb_next
        details=dict(utc=now.isoformat(),component="bridge",kind=kind,version="3.0.0-beta.2",
                     runtime=sys.version.split()[0],exception=type(error).__name__ if error is not None else None,
                     exit_code=code if isinstance(code,int) else None,frames=frames)
        (folder/name).write_text(json.dumps(details,indent=2),encoding="utf-8")
        logs=sorted((p for p in folder.glob("crash-*.json") if
                     re.fullmatch(r"crash-\d{8}-\d{6}-\d{7}-[a-f0-9]{32}\.json",p.name)),reverse=True)
        for old in logs[20:]:
            old.unlink(missing_ok=True)
    except Exception:
        pass


def install():
    def report(_, error, tb):
        if not isinstance(error,(KeyboardInterrupt,SystemExit)):
            record("unhandled",error)
    sys.excepthook=report
    threading.excepthook=lambda args:report(args.exc_type,args.exc_value,args.exc_traceback)
