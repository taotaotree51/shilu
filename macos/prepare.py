"""Fetch and verify the two uv wheels for the universal macOS helper."""
import hashlib
import io
from pathlib import Path
import subprocess
import urllib.request
from zipfile import ZipFile

assets = {
    "arm64": ("d7/ca/bf37d86af6e16e45fa2b1a03300784ff3297aa9252a23dfbeaf6e391e72e/uv-0.8.22-py3-none-macosx_11_0_arm64.whl",
              "6706b782ad75662df794e186d16b9ffa4946d57c88f21d0eadfd43425794d1b0"),
    "x86_64": ("28/e9/813f7eb9fb9694c4024362782c8933e37887b5195e189f80dc40f2da5958/uv-0.8.22-py3-none-macosx_10_12_x86_64.whl",
               "89944e99b04cc8542cb5931306f1c593f00c9d6f2b652fffc4d84d12b915f911")
}
out = Path("build/Shilu.app/Contents")
for sub in ["MacOS", "Resources"]:
    (out / sub).mkdir(parents=True, exist_ok=True)
tools = []
for arch, (rel, expected) in assets.items():
    with urllib.request.urlopen("https://files.pythonhosted.org/packages/"+rel, timeout=100) as response:
        data = response.read()
    if hashlib.sha256(data).hexdigest() != expected:
        raise RuntimeError("uv wheel checksum mismatch")
    with ZipFile(io.BytesIO(data)) as z:
        target = Path("build/uv-"+arch)
        target.write_bytes(z.read(next(p for p in z.namelist() if p.endswith("/scripts/uv"))))
        tools.append(str(target))
        for f in z.namelist():
            if "/licenses/" in f or Path(f).name.startswith(("LICENSE", "NOTICE")):
                (out/"Resources"/("uv-"+Path(f).name)).write_bytes(z.read(f))
subprocess.run(["lipo","-create",*tools,"-output",str(out/"MacOS/uv")],check=True)
(out/"MacOS/uv").chmod(0o755)
