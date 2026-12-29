from frost_actions import *
from caravan_helpers import keep
from importlib.machinery import SourceFileLoader
snap=SourceFileLoader('media',str(ROOT/'caravan-media.py')).load_module().snap

def examine_east_vent(label):
    back_out()
    keys('C','LeftArrow')
    v=call('world-actions',label+'-adjacent')
    if any(x['Command']=='PickTarget:72051' for x in v['rows']):
        choose(v,'PickTarget:72051')
        v=call('world-actions',label+'-vent')
    choose(v,'Examine')
    r=call('reader-full',label)
    assert 'frost vent' in str(r).lower(),r
    return r

def pour_one(label):
    world_action('Period',lambda c:c.startswith('PourOneLiquidVessel|water|1|'),label+'-pour-menu')
    s=state(label+'-after-pour')
    assert item(s,'9873')['volume']==0,s
    return s

def coat_cloak():
    v=pack_item('10242')
    pack_action(v,lambda c:c is not None and c.startswith('CoatGarment|') and c.endswith('|2705'))
    after=state('after-coating-worn-cloak')
    assert item(after,'10242')['volume']==1 and after['coldResistance']==35,after
    back_out()

mode=sys.argv[1]
d=state(mode+'-start')
assert (d['x'],d['y'])==(62,13) and d['freeze'] is None and d['hp']>0 and d['coldResistance']==0,d
if mode in ('bare','updated'):
    reader=examine_east_vent(mode+'-vent-reader')
    print('Examine',reader['lines'],flush=True)
    if mode=='updated':
        assert any('Cold-proofed clothing can shorten the freeze.' in s['Text'] for s in reader['sections']),reader
    snap('01-'+mode+'-vent-reader')
    back_out()
if mode=='dry':
    keys('Numpad3')
    s=state('dry-shoulder')
    assert s['cellCold']==0 and (s['x'],s['y'])==(63,14),s
elif mode=='bare':
    keys('Period')
elif mode in ('coated','updated'):
    coat_cloak()
else:
    raise RuntimeError(mode)
s=pour_one(mode)
assert s['hp']==d['hp'],s
if mode=='dry':
    assert s['freeze'] is None and any(l['Id']=='water' for l in s['layers']),s
else:
    assert s['freeze'] is not None and any(l['Id']=='ice' for l in s['layers']),s
    snap('02-'+mode+'-frozen')
    keep(mode.capitalize()+'Frozen')
