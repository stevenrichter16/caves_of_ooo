from pathlib import Path
import sys, subprocess
root=Path(__file__).resolve().parent
keys=sys.argv[1:]
if not keys or not all(all(part.isalnum() for part in k.split("+")) for k in keys):
    raise SystemExit("Invalid keys")
expr="new [] {"+",".join("new [] {"+",".join("UnityEngine.InputSystem.Key."+part for part in k.split("+"))+"}" for k in keys)+"}"
code=(root/"keys-template.cs").read_text().replace("KEYS",expr)
path=root/"keys.cs"
path.write_text(code)
subprocess.run([sys.executable,str(root/"native.py"),str(path)],check=True)
