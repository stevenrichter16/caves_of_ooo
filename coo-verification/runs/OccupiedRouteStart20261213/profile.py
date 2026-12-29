import json,shutil,sys
from pathlib import Path
r=Path(__file__).parent
s=Path.home()/'Library/Application Support/CavesOfOooPlaytests/Route Start Check/Saves'
if s.exists():
    assert len(sys.argv)>2, s
    s.rename(r/sys.argv[2])
if sys.argv[1]!='end':
    old=r.parent/'RessaFirmBend20261213'/sys.argv[1]
    s.parent.mkdir(parents=True,exist_ok=True)
    shutil.copytree(old,s)
    p=next(s.glob('*/Quick.json')); print(p.parent.name,json.loads(p.read_text())['Turn'])
