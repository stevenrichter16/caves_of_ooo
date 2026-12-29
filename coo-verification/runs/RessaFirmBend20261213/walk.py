import json, os, subprocess, sys
from pathlib import Path
r = Path(__file__).parent
s = Path.home() / 'Library/Application Support/CavesOfOooPlaytests/Caves of Ooo Field Checks/Saves'
env = dict(os.environ, COO_KEYS=str(r / 'controls'))
def read():
    return json.loads(subprocess.check_output([sys.executable, str(r.parent / 'RessaSoftRoute20261201/read-order.py'), str(s)]))
last = read()
for i in range(int(sys.argv[1])):
    subprocess.run(['bash','Tools/PlayHarness/keys.sh','tap Period; tap F5; wait 0.22'],env=env,stdout=subprocess.DEVNULL,check=True)
    now = read()
    assert now['tick'] == last['tick'] + 10, (last,now)
    with (r/'walk.jsonl').open('a') as f: print(json.dumps(now),file=f)
    print(now['tick'],now['buyerAt'],now['custody'],now['order']['Payout'],flush=True)
    last=now
