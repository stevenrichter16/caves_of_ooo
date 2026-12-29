from pathlib import Path
import sys, subprocess, re
r=Path(__file__).resolve().parent
def call(*args):
 return subprocess.check_output([sys.executable,str(r/'play-final.py'),*args],text=True)
def keys(w,steps):
 call('keys',w,steps)
 return (r/w/'state.txt').read_text()
def labels(w,tag):
 keys(w,'labels '+tag)
 return (r/w/(tag+'.labels.txt')).read_text().splitlines()
def shortcut(rows,label):
 return next(rows[i-1].upper() for i,el in enumerate(rows) if el.lower()==label and i>0 and re.fullmatch('[a-z]',rows[i-1]))
def start(w,src):
 call('start',w,src);st=keys(w,'wait 0.6;tap C;wait 0.9');assert 'input=Normal\n' in st,st[:300]
def finish(w,tag):
 keys(w,'tap F5;wait 0.4');call('archive',tag);keys(w,'quit')
w='release-market'
start(w,'at-sumphold-elder')
keys(w,'tap C;tap Numpad3;wait 0.3')
rows=labels(w,'contact')
keys(w,'tap '+shortcut(rows,'chat')+';wait 1.4')
rows=labels(w,'greeting')
if 'Finish text' in rows:
 keys(w,'tap Enter;wait 0.3');rows=labels(w,'greeting-read')
for attempt in range(3):
 st=keys(w,'tap '+shortcut(rows,'trade')+';wait 0.5')
 if 'input=TradeOpen' in st:break
 assert 'input=DialogueOpen' in st,st[:300]
 rows=labels(w,'greeting-retry')
else:raise RuntimeError('Could not open trade from the ordinary dialogue')
keys(w,'tap Tab;rep 11 Down;wait 0.35')
rows=labels(w,'selected');assert 'sumpsieve pad' in rows[-5:]
keys(w,'tap F1;wait 0.4')
rows=labels(w,'pad-examine')
s=' '.join(rows)
assert 'is spent' in s and 'Focused Splash' in s and 'no ground residue' in s and 'liquid budget' not in s and 'shatter' not in s,s[-1900:]
print('pad F1',s[:950],flush=True)
keys(w,'tap Escape;wait 0.3;tap Enter;wait 0.3')
rows=labels(w,'quote');assert 'Sell 1 / 2 · 1 dram' in rows
keys(w,'tap Y;wait 0.35;tap Escape;wait 0.3')
finish(w,'release-sold')
w='release-return';start(w,'release-sold')
st=keys(w,'wait 0.2');assert 'hp=20 drams=6' in st and 'sumpsieve pad' in st
print('continue',st.splitlines()[1],flush=True);finish(w,'release-continued')
