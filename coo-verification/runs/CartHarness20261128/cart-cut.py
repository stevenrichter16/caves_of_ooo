from cart_helpers import *
s=state('wounded-at-cold-cart')
assert s['zone']=='Overworld.10.11.0' and (s['x'],s['y'])==(61,2) and owned_cart(s)['hp']==12
for _ in range(2):
    if s['hp']>=26: break
    tonic=next(i for i in s['pack'] if i['BlueprintName']=='HealingTonic')
    pack_open(tonic['ID'])
    select_item('ApplyTonic')
    back_out()
    s=state('ordinary-healing-'+str(_))
assert s['hp']>=18
assert any(i['ID']=='2703' and i['BlueprintName']=='Dagger' for i in s['worn'])
keep('ColdHarness')
snap('01-loose-harness')
cart=owned_cart(s); m=cart_menu(cart)
(ROOT/'cart-cold-menu.json').write_text(json.dumps(m,indent=2)+'\n')
cmd=next(r['Command'] for r in m['rows'] if r['Display']=='Cut one leather offcut')
snap('02-cut-option')
choose(m,cmd)
cut=state('after-native-cut')
assert cut['tick']==s['tick']+10 and owned_cart(cut)['cut'] and not owned_cart(cut)['charred'] and owned_cart(cut)['hp']==12
assert cut['wayGoods']==s['wayGoods']
offcut=next(i for i in cut['pack'] if i['BlueprintName']=='CuredLeatherOffcut')
assert offcut['count']==1
snap('03-trimmed-harness')
keys('LeftShift+Comma','UpArrow','LeftShift+Period')
sill=state('sill-after-cart-salvage')
assert sill['zone']=='Overworld.10.10.0' and owned_cart(sill)['cut'] and owned_cart(sill)['hp']==12 and sill['wayGoods']==s['wayGoods']
keys('I','Tab','Tab','Tab','Tab','P')
v=call('recipes-view','leather-recipe-visible')
idx=next(i for i,r in enumerate(v['rows']) if r['name']=='cut_binding' and r['id']==offcut['ID'])
choices=[i for i,r in enumerate(v['rows']) if not r['header']]
delta=choices.index(idx)-choices.index(v['cursor'])
if delta: keys(*(['DownArrow' if delta>0 else 'UpArrow']*abs(delta)))
v=call('recipes-view','leather-binding-selected')
assert v['cursor']==idx and not v['rows'][idx]['disabled']
snap('04-binding-recipe')
keys('Enter')
after=state('leather-binding-made')
assert after['tick']==sill['tick']+10
assert not any(i['ID']==offcut['ID'] for i in after['pack'])
assert len([i for i in after['pack'] if i['BlueprintName']=='LeatherBindingComponent' and i['count']==1])==1
assert after['wayGoods']==s['wayGoods']
keep('BoundInSill')
stop('salvage')
fork_saved('BoundInSill')
continued=state('fresh-binding-continue')
for k in ('zone','x','y','tick','hp','drams','pack','worn','wayGoods'):
    assert continued[k]==after[k],(k,continued[k],after[k])
assert owned_cart(continued)['cut'] and not owned_cart(continued)['charred'] and owned_cart(continued)['hp']==12
stop('salvage-fresh')
