from basketplay import *
coinbase='../SourceOutletCampAudit20261201/pump-continued'
def paths():
 for src,x,y in [(coinbase,17,7),(coinbase,8,3),(coinbase,74,5),('../BellowsPassage20261201/cloud-displaced',15,11)]:
  a=read(r/src); f=a['field_ref'];es=a['entries'];p=a['pid']
  print(x,y,'carry',len([i for i,bp,b in es.values() if f(b,'InInventory')==p]),'drams',f(a['player'],'Drams'),a['metadata']['HPSummary'])
  for k,(i,bp,b) in es.items():
   if a['cells'].get(k)==(x,y):print('there',i,bp)
  for dx,dy,d in [(0,1,'W'),(0,-1,'S'),(1,0,'A'),(-1,0,'D'),(1,1,'Numpad7'),(1,-1,'Numpad1'),(-1,-1,'Numpad3'),(-1,1,'Numpad9')]:
   import contextlib,io
   try:
    args={};sys.argv=['',str(r/src),str(x+dx),str(y+dy)]
    with contextlib.redirect_stdout(io.StringIO()) as out,contextlib.redirect_stderr(io.StringIO()):exec((r/'walk.py').read_text(),args)
    print('beside',x+dx,y+dy,d,out.getvalue()[:200]);break
   except(SystemExit,Exception):pass
if __name__=='__main__':paths()
