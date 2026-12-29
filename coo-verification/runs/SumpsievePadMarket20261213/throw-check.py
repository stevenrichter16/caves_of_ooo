from pathlib import Path
import sys
r=Path(__file__).resolve().parent
exec((r/'final-market.py').read_text().split("w='current-market'")[0])
from helpers import open_food,step
import drive
drive.cmd=lambda script,*args:call(*[str(a) for a in args])
w='throw-spare'
start(w,'current-continued')
st=open_food(w,'sumpsieve pad')
print(next(l for l in st.splitlines() if l.startswith('item menu')),flush=True)
call('pick',w,'Throw')
raw=(r/w/'state.txt').read_text()
print(raw.splitlines()[:7],flush=True)
if 'input=ThrowTargeting' in raw:
 st=keys(w,'tap D;wait 0.25;tap Enter;wait 0.45')
 print(st.splitlines()[:12],flush=True)
 if 'input=Normal\n' in st and 'is spent' in st:finish(w,'spare-spent')
