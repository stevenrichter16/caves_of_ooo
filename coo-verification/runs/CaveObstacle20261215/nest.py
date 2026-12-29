import sys
args=list(sys.argv)
from plants import *
base='../GinmereRopeReadout20261128/archives/LowerBothEndsNoCord'
def status(w):
 t=state(w)
 print(t.splitlines()[:2],[l[:160] for l in t.splitlines() if l.startswith(('log:','actor:'))][-5:],flush=True)
def info(src):
 a=read(r/src);f=a['field_ref'];p=a['pid']
 def flag(b,k):
  word=a['string'](k);j=b.index(word)+len(word);return b[j]
 nest,= [(i,a['cells'][k],flag(b,'Triggered')) for k,(i,bp,b) in a['entries'].items() if k in a['cells'] and bp=='PricklebrowNest']
 g=tuple(sorted(i for k,(i,bp,b) in a['entries'].items() if k in a['cells'] and bp=='PrickleBrowGecko'))
 result=(a['metadata']['ActiveZoneID'],a['metadata']['Turn'],a['metadata']['HPSummary'],a['cells'][p],nest,g)
 print(src,result,flush=True);return result
def keep(w,tag):
 game(w);n.archive(w,w+'-'+tag);return info(w+'-'+tag)
def shot(w,tag):
 capture(w,tag);tx=(r/w/(tag+'.labels.txt')).read_text()
 print(tag,' '.join(tx.split())[:550],flush=True);return tx
def inspect(w,d,tag):
 rows=n.cm(w,d,tag+'-options')
 print(rows[:17],flush=True)
 if not any('pricklebrow nest' in l for l in rows):raise RuntimeError('Missing nest')
 top=shot(w,tag+'-actions')
 n.pick(w,rows,'examine');body=shot(w,tag)
 game(w);return top,body
def reach(w):
 start(w,base)
 try:
  info(base);status(w);n.walk(w,base,53,19,w+'-by');info(w+'-by');status(w)
  inspect(w,'D','before');keep(w,'looked')
  n.step(w,'tap D;wait 0.4');status(w);keep(w,'over')
  inspect(w,'Period','after');keep(w,'read')
 finally:n.step(w,'quit')
if __name__=='__main__':reach('first')
