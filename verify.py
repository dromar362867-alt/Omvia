from pathlib import Path
import subprocess,json,sys
root=Path(__file__).resolve().parent
exe=root/'Native/bin/Release/net10.0-windows/Omvia.exe'
for name in ('Codex','Claude'):
    data=json.dumps(dict(Agent=name,Action='demo'))
    p=subprocess.run([exe,'--test-pad'],input=data,capture_output=True,text=True,cwd=root)
    print(p.stdout,flush=True)
    if p.returncode:
        sys.exit(p.returncode)
