from pathlib import Path
import sys,json
r=Path(__file__).resolve().parent
def read(save):
 a={};sys.argv=['',str(r/save)];exec((r/'walk.py').read_text().split('from collections import deque')[0],a)
 e=a['entries'];f=a['field_ref'];p=a['pid'];m=a['metadata'];c=a['cells']; rows={}
 def custody(k,raw):
  parent=f(raw,'InInventory');worn=f(raw,'Equipped')
  if p in (parent,worn):return 'player'
  if parent in e:return e[parent][0]
  if k in c:return list(c[k])
  return None
 weight=0;stock=[];invest={}
 for k,(i,b,raw) in e.items():
  held=custody(k,raw);n=f(raw,'StackCount') or 1
  if held=='player': weight+=(f(raw,'Weight') or 0)*n
  if i in ('15129','23283','regional:65:sumphold-oil:source','10241','2707'):rows[i]={'item':b,'where':held,'quantity':n}
  if held=='23141' and b=='WardOil':stock.append([i,n])
  if i=='23141':invest={'accepted':raw[raw.index(a['string']('Accepted'))+len(a['string']('Accepted'))] if a['string']('Accepted') in raw else None,'complete':raw[raw.index(a['string']('Completed'))+len(a['string']('Completed'))] if a['string']('Completed') in raw else None}
 return dict(tick=m['Turn'],zone=m['ActiveZoneID'],position=c[p],hp=m['HPSummary'],drams=f(a['player'],'Drams'),packLb=weight,tracked=rows,merchantWardOil=stock,merchantRequest=invest)
if __name__=='__main__':
 result={s:read(s) for s in ('origin','lightened','direct-load','direct-paid','depot-load','depot-paid','depot-returned','short-offer-pickup','heavy-after-unload','staged-heavy-pickup','staged-heavy-paid','heavy-continued','final-delivery','final-continued') if (r/s).exists()}
 print(json.dumps({k:(v['tick'],v['drams'],v['packLb'],v['merchantWardOil'],v['merchantRequest']) for k,v in result.items()}))
 (r/'outcomes.json').write_text(json.dumps(result,indent=2)+'\n')
