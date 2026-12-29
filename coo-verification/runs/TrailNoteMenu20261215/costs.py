from saltfield import *
def receipt(name):
 a=read(r/name);f=a['field_ref'];p=a['pid']
 items=sorted((i,bp,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p)
 return (a['metadata']['ActiveZoneID'],a['metadata']['Turn'],a['cells'][p],a['metadata']['HPSummary'],f(a['player'],'Drams'),items)
def changes(b,a):
 print(b,a,flush=True)
 start=receipt(b);end=receipt(a)
 assert start[0]==end[0] and start[2]==end[2] and start[4]==end[4]
 gone=sorted(set(start[5])-set(end[5]));added=sorted(set(end[5])-set(start[5]))
 print('TIME',start[1],end[1],'HP',start[3],end[3],'DRAMS',start[4],end[4],'SPENT',gone,'NEW',added,flush=True)
 return gone,added
if __name__=='__main__':
 for start in ['road-salt','field-fish']:
  assert receipt(start+'-walk')==receipt(start+'-cancel')
  gone,new=changes(start+'-walk',start+'-result')
  assert gone==[('42025','PaleSalt',1),('71588','LakePerch',2)] and len(new)==1 and new[0][1:]==('SaltCuredPerch',1)
 assert receipt('road-salt-result')==receipt('field-meal-check')
 assert receipt('field-after-check')==receipt('field-meal-eaten')
 print('Both Continues matched.');changes('field-meal-check','field-meal-eaten');changes('field-raw-walk','field-raw-result')
 for w,src in [('one','../SecondBowlPerchSale20261130/caught'),('low',base),('glacier','../VentDirection20261215/trial-opening')]:
  assert receipt('field-'+w+'-back')==receipt(src)
 print('No action on shortage comparisons.')
