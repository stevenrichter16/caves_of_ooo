from mineral import *
def main():
 w='shallow-cache';rows=n.snap(w,'cache-view');capture(w,'salt-and-sweepings');n.step(w,'tap Enter;wait 0.25');print(n.snap(w,'after-take'),flush=True);close(w)
 n.archive(w,'one-salt');a=read(r/'one-salt');f=a['field_ref'];assert any(i=='45842' and f(b,'InInventory')==a['pid'] for i,bp,b in a['entries'].values())
 take(w,True,'Overworld.11.15.0','salt-on-surface')
 travel(w,-1,-5);n.archive(w,'back-in-sill');a=read(r/'back-in-sill');print('stills',entities(a,'AlchemyStill'),flush=True)
 d=approach(w,'52872');n.archive(w,'at-still');rows=n.cm(w,d,'old-still');print('old still offers',rows,flush=True);close(w);n.step(w,'quit')
if __name__=='__main__':main()
