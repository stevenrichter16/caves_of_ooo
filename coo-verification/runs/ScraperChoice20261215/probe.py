from field import *
sources={'SteamVent','AshBed','IceSheet','FrostVent','BrinePool','AcidPool','MirePool'}
def info(path):
 a=read(path);p=a['pid'];f=a['field_ref'];x,y=a['cells'][p];near=[(max(abs(u-x),abs(v-y)),bp,(u,v),i) for i,(u,v),bp in entities(a,None) if bp in sources];print(path,a['metadata']['ActiveZoneID'],(x,y),[bp for i,bp,b in a['entries'].values() if f(b,'InInventory')==p and 'craper' in bp],len(near),sorted(near)[:7],flush=True)
if __name__=='__main__':
 for path in sys.argv[1:]:
  try:info(path)
  except Exception as ex: print(str(ex)[:170])
