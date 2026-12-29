from packbed import *
origin='../PeatWater20261215/reedbank-drank'
def stats(src):
 a=read(r/src);f=a['field_ref']
 amounts={i:f(b,'Volume') for k,(i,bp,b) in a['entries'].items() if i in ['8822','10327','10346']}
 m=a['metadata'];result=(m['Turn'],a['cells'][a['pid']],m['HPSummary'],amounts)
 print(src,result,flush=True);return result
def glass(w):
 pack(w);select(w,'tonic flask');rows=itemopts(w);print('glass',rows,flush=True);return rows
def ground(w,key,tag):
 rows=n.cm(w,key,tag);print(tag,'|'.join(rows)[:440],flush=True);return rows
def prior(w):
 stats(origin);start(w,origin)
 try:
  ground(w,'A','bog');game(w);ground(w,'Numpad7','mire');game(w)
  glass(w);capture(w,'old-choice');game(w);n.archive(w,w+'-cancel')
  assert stats(w+'-cancel')==stats(origin)
  glass(w);n.cmd(r/'play.py','pick',w,'fill with water');log(w);game(w);n.archive(w,w+'-filled');stats(w+'-filled')
 finally:n.step(w,'quit')
if __name__=='__main__':prior('shore')
