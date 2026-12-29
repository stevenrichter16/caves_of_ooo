from devices import *
def tiles(src):
 a=read(r/src);f=a['field_ref'];print('TILES',src, a['metadata']['Turn'],a['cells'][a['pid']],[(i,bp,a['cells'].get(k)) for k,(i,bp,b) in a['entries'].items() if (bp=='CampSettlingTray' or bp=='FieldCampfire') and (a['cells'].get(k) in [(16,15),(15,16),(14,15),(16,16),(14,16)] or f(b,'InInventory')==a['pid'])],flush=True)
def probe(w,src,d,term):
 start(w,src)
 try:
  tiles(src);rows=look(w,d,'first')
  if any(term in el.lower() for el in rows):
   n.pick(w,rows,term);watch(w);game(w);n.archive(w,w+'-built');tiles(w+'-built')
   rows=look(w,d,'after');capture(w,'post');game(w)
  else:game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':
 probe('tray-check',outside,'D','set down east')
 probe('tray-beside',outside,'Numpad1','set down southwest')
