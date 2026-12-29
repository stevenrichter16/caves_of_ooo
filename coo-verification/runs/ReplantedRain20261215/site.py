from field import *
def desc(d):
 a=read(d);p=a['pid'];f=a['field_ref'];pk=[(i,bp,f(b,'Charges') if bp and 'skin' in bp.lower() else f(b,'Volume')) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p and ('flask' in bp.lower() or 'skin' in bp.lower() or 'vial' in bp.lower())]
 print(d.name, a['metadata']['Turn'],a['cells'][p],a['metadata']['HPSummary'],entities(a,'CampAwning'),pk,flush=True)
if __name__=='__main__':
 for group,sk in [('ReadingKnotflaxCord20261214','after-inspected'),('SillHearthField20261127/archives','SeasonEarnedHeads'),('SillHearthField20261127/archives','EarnedClay'),('WritingVialReturn20261213','returned-shell')]:
  try:desc(r.parent/group/sk)
  except Exception as e:print(e)
