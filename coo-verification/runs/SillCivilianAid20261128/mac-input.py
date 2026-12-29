from pathlib import Path
import json
import subprocess
import sys
import time

here=Path(__file__).resolve().parent
out=Path((here/'package-output.txt').read_text().strip())
label, operation, *arguments=sys.argv[1:]
receipt=json.loads((out/f'process-{label}.json').read_text())
base=[str(out/'route-input'),operation,str(receipt['pid']),receipt['executable']]
if operation=='keys':
    subprocess.run(base+arguments,check=True)
elif operation=='window':
    target=out/(arguments[0]+'.png')
    assert not target.exists(),target
    window=subprocess.check_output(base,text=True).strip()
    subprocess.run(['/usr/sbin/screencapture','-x','-l',window,str(target)],check=True)
    assert target.stat().st_size>0,target
else:
    raise ValueError(operation)
