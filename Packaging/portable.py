"""Build a clean folder distribution from the same staged payload as setup."""
from pathlib import Path
import zipfile

root=Path(__file__).resolve().parents[1]
app=root/"Packaging/work/app"
with zipfile.ZipFile(root/"release/Omvia-Portable-3.0.0-beta.3-x64.zip","w",zipfile.ZIP_DEFLATED,compresslevel=2) as z:
    for line in (app/"manifest.sha256").read_text(encoding="utf8").splitlines():
        _,rel=line.split("  ",1)
        z.write(app/rel,rel)
    z.write(app/"manifest.sha256","manifest.sha256")
    z.writestr("portable.flag","Omvia 3")
    z.writestr("Open Omvia.cmd",'@echo off\r\nstart "" "%~dp0engine\\Omvia.exe" --settings\r\n')
