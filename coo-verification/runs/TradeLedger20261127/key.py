from pathlib import Path
import sys, subprocess
root=Path(__file__).resolve().parent
keys=sys.argv[1:]
if not keys or not all(k.isalnum() for k in keys):
    raise SystemExit("Invalid keys")
expr="new [] {"+",".join("UnityEngine.InputSystem.Key."+k for k in keys)+"}"
code=(root/"keys-template.cs").read_text().replace("KEYS",expr)
path=root/"keys.cs"
path.write_text(code)
subprocess.run([sys.executable,str(root/"native.py"),str(path)],check=True)
