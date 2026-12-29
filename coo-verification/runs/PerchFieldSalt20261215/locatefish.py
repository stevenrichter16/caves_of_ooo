from saltfield import *
def survey(src):
 a=read(r/src);p=a['pid'];f=a['field_ref'];q=a['cells'][p]
 instances=[(i,bp,f(b,'StackCount') or 1,a['cells'].get(k),f(b,'InInventory')) for k,(i,bp,b) in a['entries'].items() if (bp in ['LakePerch','CutlassPerch','PaleSalt','PaleSaltVein','GlacierSalt','SaltCuredPerch','FishTrap','CampFishTrap','CastNet','KnotflaxCord','StumpFishTrap'] or 'FishTrap' in bp or 'Shoal' in bp) and (f(b,'InInventory')==p or a['cells'].get(k) or f(b,'InInventory') in a['cells'])]
 print(src,q,a['metadata']['HPSummary'],' '.join(str(x[:4]) for x in instances)[:710],flush=True)
for src in sys.argv[1:]:survey(src)
