from basket import *
s='../LampveinFanPreview20261127/archives/Thick'
def gas(src):
 a=read(r/src);f=a['field_ref'];q=a['pid'];print(src,a['metadata']['ActiveZoneID'],a['metadata']['Turn'],a['cells'][q],a['metadata']['HPSummary'],[(i,bp,a['cells'].get(k),f(b,'Density'),f(b,'_density')) for k,(i,bp,b) in a['entries'].items() if k in a['cells'] and 'gasCloud' in bp],flush=True)
def look(w,tag):
 rows=n.cm(w,'D',tag+'-c');print(rows[:24],flush=True)
 if 'gas' not in rows[0].lower() and any(t.lower().startswith('<< everything') for t in rows):
  n.pick(w,rows,'<< everything');rows=snap(w,tag+'-all')
 if 'gas' not in rows[0].lower() and any('marsh gas' in t.lower() for t in rows):
  n.pick(w,rows,'marsh gas');rows=snap(w,tag+'-chosen')
 if 'gas' in rows[0].lower() and 'examine' in rows:
  n.pick(w,rows,'examine');snap(w,tag+'-examine')
 back(w)
def play(w):
 gas(s);start(w,s)
 try:
  look(w,'now');n.archive(w,w+'-at');gas(w+'-at')
  n.step(w,'tap Period;wait 0.45');n.archive(w,w+'-later');gas(w+'-later');look(w,'later')
 finally:n.step(w,'quit')
if __name__=='__main__':play(args[1])
