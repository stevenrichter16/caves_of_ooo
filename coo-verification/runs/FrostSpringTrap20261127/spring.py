from play import *
S=json.loads((ROOT/"paired-site.json").read_text())
from ore_reader import inventory_search,close_inventory

def stop_and_restart(label):
    call('stop',label+'-prior-cleanup')
    await_ready(lambda s:not s['playing'] and not s['compiling'])
    start_checkpoint(label)

def lay():
    stop_and_restart('ShoulderBefore')
    a=probe(S["x"],S["y"],'paired-fresh')
    assert a['x']==S['fromX'] and a['y']==S['fromY'] and a['target']['ice']==0 and a['target']['water']==0
    inventory_search('spring')
    keys('F1')
    capture('04-spring-trap-guide')
    keys('Escape','Enter')
    s=call('action-popup','trap-load-menu')
    assert any('Command=LoadSpringTrap|FrostLichen' in row for row in s['actions'])
    select_item('Command=LoadSpringTrap|FrostLichen')
    close_inventory()
    loaded=probe(S["x"],S["y"],'packed-loaded')
    assert any(e['ID']=='15246' and e['kind']=='cold' and e['loaded']=='FrostLichen' for e in loaded['load'])
    assert sum(e['count'] for e in loaded['load'] if e['BlueprintName']=='FrostLichen') == sum(e['count'] for e in a['load'] if e['BlueprintName']=='FrostLichen') - 1
    keys('C',S['key'])
    select_world(lambda row: row['Command'].startswith('PourOneLiquidVessel|water|'))
    water=probe(S["x"],S["y"],'trap-branch-poured')
    assert water['target']['water']>0 and water['target']['ice']==0
    keys('C',S['key'])
    menu=call('world-actions','cold-trap-place-menu')
    print(menu,flush=True)
    select_world(lambda row: row['Command'].startswith('LaySpringTrap|'))
    armed=probe(S["x"],S["y"],'armed-over-water')
    assert armed['target']['water']>0 and armed['target']['ice']==0 and not any(e['ID']=='15246' for e in armed['load'])
    assert any(e['armed'] is True and e['kind']=='cold' for e in armed['target']['contents'])
    capture('05-armed-water')
    return take_save('ArmedWater',armed)

if __name__=='__main__': lay()
