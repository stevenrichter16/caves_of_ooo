from pathlib import Path
import sys,json,struct
r=Path(__file__).resolve().parent
def read(path):
 a={};sys.argv=['',str(path)];exec((r/'walk.py').read_text().split('from collections import deque')[0],a)
 e=a['entries'];f=a['field_ref'];p=a['pid'];m=a['metadata'];cells=a['cells'];rows={};objects=[]
 for k,(i,b,raw) in e.items():
  item={'id':i,'kind':b,'n':f(raw,'StackCount') or 1}
  if f(raw,'InInventory')==p:rows[i]=item
  if k in cells and (any(x.lower() in b.lower() for x in ('crop','seamleaf','seed','timber','hatchet','branch','deadTree','camp','water','hoe','well','soil','box','chest','stump','kindle','store','tree')) or b=='Player'):
   objects.append([*cells[k],i,b]+[f(raw,n) for n in ('GrowthStage','MoistureTicks','Volume')])
 return {'tick':m['Turn'],'zone':m['ActiveZoneID'],'hp':m['HPSummary'],'pos':cells[p],'money':f(a['player'],'Drams'),'pack':rows,'objects':objects}
if __name__=='__main__':
 s=read(Path(sys.argv[1]));print({k:v for k,v in s.items() if k not in ('pack','objects')});print('pack', list(s['pack'].values()));print('visible candidates in saved terrain',s['objects'][:90])
