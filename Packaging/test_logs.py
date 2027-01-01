"""Exercise the production crash handlers only inside disposable child processes."""
import json
import os
from pathlib import Path
import subprocess as sp
import sys
import tempfile

ROOT=Path(__file__).resolve().parents[1]
with tempfile.TemporaryDirectory(dir=ROOT/"Packaging/work") as tmp:
    env=dict(os.environ,LOCALAPPDATA=tmp)
    directory=Path(tmp)/"Omvia/Logs"
    checks=ROOT/"Checks/bin/Release/net10.0-windows/Checks.exe"
    sp.run([checks,"--log-test"],cwd=ROOT,env=env,timeout=12,check=True)
    records=list(directory.glob("*.json"))
    assert len(records)==1
    report=json.loads(records[0].read_text())
    assert report["kind"]=="dispatcher" and report["exception"]=="System.InvalidOperationException"
    assert "PRIVATE_FIXTURE_SENTINEL" not in records[0].read_text()
    script="import crashlog;crashlog.install();raise ValueError('PRIVATE_FIXTURE_SENTINEL')"
    outcome=sp.run([sys.executable,"-c",script],env=env,cwd=ROOT,timeout=10,capture_output=True)
    assert outcome.returncode and not outcome.stdout and not outcome.stderr
    records=list(directory.glob("*.json"))
    assert len(records)==2 and any(json.loads(p.read_text())["kind"]=="unhandled" for p in records)
    assert all("PRIVATE_FIXTURE_SENTINEL" not in p.read_text() and str(ROOT) not in p.read_text() for p in records)
    marker=directory/"crash-my-notes.json"
    marker.write_text("KEEP")
    sp.run([sys.executable,"-c","import crashlog\nfor _ in range(23): crashlog.record('self-test')"],
           env=env,cwd=ROOT,timeout=12,check=True)
    assert len(list(directory.glob("*.json")))==21 and marker.read_text()=="KEEP"
    print("WPF dispatcher and Python fatal exception reports passed. Redaction and 20-file retention passed.")
