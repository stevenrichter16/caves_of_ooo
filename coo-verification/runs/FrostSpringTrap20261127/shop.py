from trade import *
for _ in range(6):
    if call('current')['mode']!='AnnouncementOpen': break
    keys('Escape')
current('post-reward-before-shop',mode='Normal')
target_actor('15243','vessil-approach')
select_world(lambda row:'chat' in row['Display'].lower())
dlg=call('dialogue','tinker-dialogue')
print(dlg['choices'],flush=True)
dialogue_select('trade')
shop=call('trade-cursor','tinker-real-stock')
print('stock',[(i['ID'],i['BlueprintName']) for i in shop['shop']], 'drams',shop['drams'],flush=True)
assert shop['drams']==28 and any(r['ID']=='15246' for r in shop['shop']),shop
keys('D')
trade_select('SpringTrap',False)
keys('Enter')
for bp in ['CandyCarrotSeed','EmberwheatSeed']:
    trade_select(bp,True)
    keys('A')
trade_select('DriedMeat',True)
keys('Enter')
p=call('trade-cursor','trap-quote')
print({'summary':p['summary'],'status':p['status']},flush=True)
keys('O')
p=call('trade-cursor','trap-payment-confirm')
print({'confirm':p['confirm'],'summary':p['summary'],'status':p['status']},flush=True)
assert p['confirm']
keys('Y')
p=call('trade-cursor','trap-bought')
print({'drams':p['drams'],'status':p['status'],'trap':[r for r in p['pack'] if r['BlueprintName']=='SpringTrap']},flush=True)
assert any(r['ID']=='15246' for r in p['pack']) and not any(r['ID']=='15246' for r in p['shop']),p
keys('Escape')
current('bought-trap-ready')
keys('F5')
archive('BoughtTrap','start-trade-receipt')
