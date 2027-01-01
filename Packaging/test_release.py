"""Check local release identity and integrity without launching or installing anything."""
import hashlib
import json
from pathlib import Path
import xml.etree.ElementTree as ET
from zipfile import ZipFile

root = Path(__file__).resolve().parents[1]
stage = root / "Packaging/work/app"
release = root / "release"
version = ET.parse(root / "Native/Companion.csproj").findtext(".//Version")
if not version:
    raise SystemExit("Missing product version")


def verify(folder, listing):
    paths = set()
    for line in listing.read_text(encoding="utf8").splitlines():
        expected, name = line.split("  ", 1)
        path = (folder / name).resolve()
        if name in paths or not path.is_relative_to(folder.resolve()):
            raise SystemExit(f"Invalid manifest entry {name}")
        with path.open("rb") as stream:
            if hashlib.file_digest(stream, "sha256").hexdigest() != expected:
                raise SystemExit(f"Checksum mismatch for {name}")
        paths.add(name)
    return paths


portable = f"Omvia-Portable-{version}-x64.zip"
extension = f"Omvia-{version}.mcpb"
artifacts = verify(release, release / f"SHA256SUMS-{version}.txt")
if artifacts != {portable, extension, f"Omvia-Setup-{version}-x64.exe"}:
    raise SystemExit("Unexpected release file list")
files = verify(stage, stage / "manifest.sha256")
for name in ("Credits.txt", "Guide.html", "crashlog.py"):
    if version not in (stage / name).read_text(encoding="utf8"):
        raise SystemExit(f"Version mismatch in {name}")
for name in (portable, extension):
    with ZipFile(release / name) as archive:
        if archive.testzip() or len(set(archive.namelist())) != len(archive.namelist()):
            raise SystemExit(f"Invalid archive {name}")
        if name == extension:
            if json.loads(archive.read("manifest.json"))["version"] != version:
                raise SystemExit("Extension version mismatch")
        elif archive.read("manifest.sha256") != (stage / "manifest.sha256").read_bytes():
            raise SystemExit("Portable manifest mismatch")
        for path in ("engine/Omvia.exe", "engine/Omvia.dll", "companion.py", "Credits.txt"):
            if path not in files or archive.read(path) != (stage / path).read_bytes():
                raise SystemExit(f"Stale payload in {name} at {path}")
print(f"{version} verified {len(files)} staged files, three release hashes and both archives")
