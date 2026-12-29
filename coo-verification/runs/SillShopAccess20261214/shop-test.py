from equip import *
import json
old='../LastCounterExpedition20261214/sill-shopping'
w='entrance'
def ledger(src):
 a=read(src); f=a['field_ref']; ids={i:(k,bp,body) for k,(i,bp,body) in a['entries'].items()}
 def position(i):
  return a['cells'].get(ids[i][0])
 def carried(i):
  return next((n for n,(k,_,_) in ids.items() if k==f(ids[i][2],'InInventory')),None)
 keeper=ids['52799'][0]
 return {'tick':a['metadata']['Turn'],'position':a['cells'][a['pid']],'cash':f(a['player'],'Drams'),'shopStone':position('52795'),'inn':[(i,position(i),f(ids[i][2],'HP')) for i in ('52068','52069','52070')],'keeper':position('52799'),'stall':position('52808'),'helmetOwner':carried('52804'),'mailOwner':carried('52805'),'shelf':sorted(i for i,(k,bp,body) in ids.items() if f(body,'InInventory')==keeper),'traveler':ids[next(i for i,(k,_,_) in ids.items() if k==a['pid'])][0]}
def ensure_unchanged(after,before):
 assert after['inn']==before['inn'] and after['keeper']==before['keeper'] and after['stall']==before['stall']
def play():
 prior=ledger(r/old);start(w,old);n.archive(w,'outside');restored=ledger(r/'outside');print('outside',restored,flush=True);ensure_unchanged(restored,prior)
 assert restored['tick']==prior['tick'] and restored['cash']==705 and restored['shopStone']==(21,7) and prior['shopStone']==(19,5) and restored['shelf']==prior['shelf']
 n.walk(w,'outside',19,4,'new-doorstep');print('reached north from square',ledger(r/'new-doorstep')['position'],flush=True)
 n.step(w,'tap S;wait 0.22;tap S;wait 0.3');n.archive(w,'inside');entered=ledger(r/'inside');print('inside',entered['position'],flush=True);assert entered['position']==(19,6)
 rows=merchant(w,'52799');print('wares',rows[:70],flush=True);capture(w,'same-armorer')
 buy(w,'chain mail','too-heavy');n.archive(w,'after-mail');refused=ledger(r/'after-mail');print('mail attempt',refused,flush=True)
 assert refused['cash']==705 and refused['mailOwner']=='52799' and refused['shelf']==prior['shelf']
 merchant(w,'52799');buy(w,'iron helmet','light-helmet');n.archive(w,'purchase');paid=ledger(r/'purchase');print('purchase',paid,flush=True)
 assert paid['cash']==654 and paid['helmetOwner']!='52799' and paid['mailOwner']=='52799' and set(prior['shelf'])-set(paid['shelf'])=={'52804'}
 n.step(w,'quit');start('reopened','purchase');n.archive('reopened','continued');again=ledger(r/'continued');assert paid==again;ensure_unchanged(again,prior)
 merchant('reopened','52799');capture('reopened','shelf-after-continue');close('reopened');n.step('reopened','quit')
 (r/'sill-access.json').write_text(json.dumps({'prior':prior,'outside':restored,'inside':entered,'refused':refused,'paid':paid,'continued':again},indent=2))
if __name__=='__main__':play()
