from walk import walk
from footing import *
def choose_pack_item(id,command,label):
    keys('I')
    p=call('pack-cursor')
    for _ in range(7):
        if p['panel']==1: break
        keys('Tab')
        p=call('pack-cursor')
    assert p['panel']==1,p
    items=[i for i,o in enumerate(p['rows']) if o['id']]
    j=next(j for j in items if p['rows'][j]['id']==id)
    d=items.index(j)-items.index(p['cursor'])
    if d: keys(*(['DownArrow' if d>0 else 'UpArrow']*abs(d)))
    keys('Enter')
    menu=call('pack-cursor',label+'-item-actions')
    print(label,menu['actions'],flush=True)
    pos=next(i for i,r in enumerate(menu['actions']) if (r['command'].startswith(command) if command.endswith('|') else r['command']==command))
    d=pos-menu['popupCursor']
    if d: keys(*(['DownArrow' if d>0 else 'UpArrow']*abs(d)))
    keys('Enter')
    back_out()

if __name__=='__main__':
    start=call('groundwire-state','ordinary-peat-arrival')
    assert start['zone']=='Overworld.17.7.0' and any(i['bp']=='GroundwireScreen' for i in start['locker']['contents']),start
    t=start['locker']; screen=next(i for i in t['contents'] if i['bp']=='GroundwireScreen')['id']
    walk(t['x'],t['y']+1,'peat-walk-to-locker')
    view=select_ground('UpArrow','locker-world')
    if any(row['Command']=='PickTarget:'+t['id'] for row in view['rows']):
        choose(view,'PickTarget:'+t['id'])
        view=call('world-actions','locker-selection')
    choose(view,'OpenContainer')
    c=call('pickup-state','screen-in-original-locker')
    assert c['open'] and c['container']==t['id'],c
    index=next(i for i,r in enumerate(c['items']) if r['ID']==screen)
    d=index-c['cursor']
    if d: keys(*(['DownArrow' if d>0 else 'UpArrow']*abs(d)))
    keys('Enter')
    back_out()
    carried=call('groundwire-state','took-one-screen')
    assert any(i['id']==screen for i in carried['pack']),carried
    choose_pack_item(screen,'equip_auto','groundwire')
    worn=call('groundwire-state','screen-worn')
    assert worn['resistance']==50 and any(i['id']==screen for i in worn['equipped']),worn
    print('Equipped',screen,'at',worn['x'],worn['y'],worn['tick'],worn['hp'],'HP',flush=True)
    keep('ScreenWorn')
