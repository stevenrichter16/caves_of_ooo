import json
import subprocess
import sys
from pathlib import Path

root=Path(__file__).resolve().parent
label,operation,*values=sys.argv[1:]
receipt=json.loads((root/f'process-{label}.json').read_text())
owner=[str(receipt['pid']),receipt['executable']]
if operation=='keys':
    subprocess.run([str(root/'route-input'),'keys',*owner,*values],check=True)
else:
    assert operation=='capture' and len(values)==1 and values[0].endswith('.png')
    window=subprocess.check_output([str(root/'route-input'),'window',*owner],text=True).strip()
    subprocess.run(['/usr/sbin/screencapture','-x','-l',window,str(root/values[0])],check=True)
