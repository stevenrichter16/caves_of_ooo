from packbed import *
origin='../RimStep20261215/rim-traveler-copy'
def grade(src):
 a=read(r/src);f=a['field_ref'];m=a['metadata']
 amounts={i:(bp,a['cells'].get(i),f(b,'Volume'),f(b,'Charges')) for k,(i,bp,b) in a['entries'].items() if i in ('2122','71825','71826','71827','71828')}
 v=(m['Turn'],a['cells'][a['pid']],m['HPSummary'],amounts);print(src,v,flush=True);return v
def look(w):
 pack(w);select(w,'waterskin');ls=itemopts(w);print('skin',ls,flush=True);return ls
def edges(w):
 for key in ['D','S','Numpad3']:
  rows=n.cm(w,key,'pond'+key);print(key,'|'.join(rows)[:400],flush=True);game(w)
def arrive(w,src):
 grade(src);start(w,src)
 try:
  print(n.step(w,'rep 8 S;rep 1 Numpad1;wait 0.5')[:420],flush=True);log(w)
  n.archive(w,w+'-bank');assert grade(w+'-bank')[1]==(72,17)
  edges(w);ls=look(w);capture(w,'old');game(w);n.archive(w,w+'-cancel');assert grade(w+'-bank')==grade(w+'-cancel')
  look(w);n.cmd(r/'play.py','pick',w,'fill from');log(w);game(w);n.archive(w,w+'-filled');grade(w+'-filled')
 finally:n.step(w,'quit')
if __name__=='__main__':arrive('old',origin)
