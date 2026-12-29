from play import *
S=json.loads((ROOT/"paired-site.json").read_text())

def setup_ground():
    # Keep the exact original flask and load in one pre-treatment save.
    d=probe(S["x"],S["y"],'dry-target')
    assert d['target']['passable'] and d['target']['ice']==0 and d['target']['water']==0,d
    assert len(d['target']['contents'])==1,d
    assert len([e for e in d['load'] if e['BlueprintName']=='FrostLichen'])==1,d
    keys('C',S['key'])
    s=call('world-actions','dry-target-world-actions')
    assert not any(row['Command'].startswith('Freeze') or row['Display'].startswith('freeze wet') for row in s['rows']),s
    keys('Escape','F5')
    checkpoint=archive('ShoulderBefore','start-checkpoint-receipt')
    assert json.loads((checkpoint/'Quick.json').read_text())['Turn']==d['tick'],d
    return checkpoint

def pour():
    keys('C',S['key'])
    s=select_world(lambda row: row['Command'].startswith('PourOneLiquidVessel|water|'))
    assert s
    d=probe(S["x"],S["y"],'poured-water')
    assert d['target']['water']>0 and d['target']['ice']==0,d
    return d

def direct():
    pour()
    keys('C',S['key'])
    s=select_world(lambda row:row['Display'].startswith('freeze wet ground'))
    print(s,flush=True)
    d=probe(S["x"],S["y"],'immediate-freeze')
    assert d['target']['ice']>0 and d['target']['water']==0 and not any(e['type']=='FrozenEffect' for e in d['effects']),d
    capture('03-direct-ice')
    keys('F5')
    checkpoint=archive('DirectIce','start-checkpoint-receipt')
    assert json.loads((checkpoint/'Quick.json').read_text())['Turn']==d['tick'],d
    return checkpoint

if __name__=='__main__':
    setup_ground()
    direct()
