from browse import *
def held(src,bps):
 a=read(r/src);f=a['field_ref'];return {'tick':a['metadata']['Turn'],'hp':a['metadata']['HPSummary'],'cell':a['cells'][a['pid']],'items':[(i,bp,f(v,'StackCount') or 1) for i,bp,v in a['entries'].values() if f(v,'InInventory')==a['pid'] and bp in bps]}
def check(w,src,title,bp,supply,where):
 start(w,src);family=(bp,supply);before=held(src,family)
 try:
  pack(w);select(w,title);rows=n.snap(w,'how-to-read');print('MENU',rows[-9:],flush=True)
  cmd='read repair instructions';assert sum(cmd in l for l in rows)==1,rows
  n.cmd(r/'play.py','pick',w,cmd);rows=n.snap(w,'reader');print('TEXT',rows,flush=True)
  assert where in ' '.join(rows) and 'permanent' in ' '.join(rows) and 'REPAIR INSTRUCTIONS' in ' '.join(rows).upper(),rows
  capture(w,'guide');game(w);n.archive(w,w+'-after-reading');assert held(w+'-after-reading',family)==before
  if bp=='OvenBuildersGuide':
   q=n.cm(w,'Numpad1','firebox');n.pick(w,q,'rebuild the firebox');game(w);n.archive(w,'oven-repaired')
   after=held('oven-repaired',family);print('REPAIRED',before,after,flush=True);orig=[x for x in before['items'] if x[1]==bp];assert orig==[x for x in after['items'] if x[1]==bp]
   assert sum(x[2] for x in before['items'] if x[1]==supply)-sum(x[2] for x in after['items'] if x[1]==supply)==1
   assert after['tick']==before['tick']+10
  else:after=before
 finally:n.step(w,'quit')
 return {'before':before,'afterConsulting':held(w+'-after-reading',family),'after':after}
def continued(w,src,bp,mat,title):
 start(w,src);family=(bp,mat)
 try:
  pack(w);select(w,title);n.cmd(r/'play.py','pick',w,'read repair instructions');rows=n.snap(w,'same-instructions');assert 'permanent' in ' '.join(rows);game(w)
  if bp=='OvenBuildersGuide':
   q=n.cm(w,'Numpad1','oven');print('OPEN OVEN',q,flush=True);assert 'cook' in ' '.join(q).lower() and 'rebuild the firebox' not in ' '.join(q);capture(w,'oven-after-continue');game(w)
  n.archive(w,w+'-saved');assert held(w+'-saved',family)==held(src,family)
 finally:n.step(w,'quit')
def main():
 for w,src,t,b,s,k in [('oven-manual','../SillOvenRepair20261213/origin','oven builder','OvenBuildersGuide','FireClay','firebox'),('well-manual','../GroundRecipeBooks20261214/well-manual-given','well maintenance','WellMaintenanceManual','SilverSand','filtration ring')]:
  info=check(w,src,t,b,s,k);new='oven-repaired' if b=='OvenBuildersGuide' else w+'-after-reading'
  continued(w+'-continued',new,b,s,t);(r/(w+'-receipt.json')).write_text(json.dumps(info,indent=2))
if __name__=='__main__':main()
