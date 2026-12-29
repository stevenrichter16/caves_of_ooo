from browse import *
import importlib.util
spec=importlib.util.spec_from_file_location('manual',r/'manual-field.py');mf=importlib.util.module_from_spec(spec);spec.loader.exec_module(mf)
def consult(w,title):
 pack(w);select(w,title);n.cmd(r/'play.py','pick',w,'read repair instructions');q=n.snap(w,'complete-text');print('READ',q,flush=True);assert 'Wellmeet' in ' '.join(q) and 'Sill' in ' '.join(q);capture(w,'full-manual');game(w)
def field(w,src,t,bp,mat,actor,startLine,accept):
 fam=(bp,mat);initial=mf.held(src,fam);start(w,src)
 try:
  consult(w,t);n.archive(w,w+'-consulted');assert mf.held(w+'-consulted',fam)==initial
  direction=approach(w,actor);q=n.chat(w,direction,'local');print('local',q[-36:],flush=True)
  q=n.choose(w,q,startLine,'work');print('work',q[-32:],flush=True)
  q=n.choose(w,q,accept,'paid');print('paid',q[-26:],flush=True);capture(w,'local-responds');game(w);n.archive(w,w+'-done');after=mf.held(w+'-done',fam)
  assert [x for x in initial['items'] if x[1]==bp]==[x for x in after['items'] if x[1]==bp]
  assert sum(x[2] for x in initial['items'] if x[1]==mat)-sum(x[2] for x in after['items'] if x[1]==mat)==1,(initial,after)
 finally:n.step(w,'quit')
 ww=w+'-reload';start(ww,w+'-done')
 try:
  consult(ww,t);n.archive(ww,ww+'-saved');assert mf.held(ww+'-saved',fam)==after
 finally:n.step(ww,'quit')
 (r/(w+'-receipt.json')).write_text(json.dumps({'source':src,'before':initial,'after':after,'freshContinue':mf.held(ww+'-saved',fam)},indent=2))
if __name__=='__main__':
 import sys
 key=sys.argv[1]
 if key=='oven':field('wellmeet-farmer','../VillageOvenHarvest20261213/at-wellmeet-farmer','oven builder','OvenBuildersGuide','FireClay','12553','the guide and fire clay',"Let's rebuild the firebox")
 if key=='well':field('sill-keeper','../GroundRecipeBooks20261214/well-manual-given','well maintenance','WellMaintenanceManual','SilverSand','10054','Tell me what the well','the manual and silver sand')
