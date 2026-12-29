from match import *
from start import start

def isolate(label, suffix):
    how=call('runtime-ready')
    if how['playing']:
        assert how['owned'],how
        wait_for_keys()
        assert call('stop')
        await_ready(lambda v:not v['playing'] and v['root'] is None,40)
    checkpoint=json.loads((ROOT/'archives'/label/'receipt.json').read_text())['archive']
    source=(ROOT/'fork-archive.cs').read_text().splitlines()
    source[1]='const string checkpoint = '+json.dumps(checkpoint)+';'
    script='fork-'+suffix
    (ROOT/(script+'.cs')).write_text('\n'.join(source)+'\n')
    return start(script,script,'Overworld.19.7.0')

def exposed():
    isolate('ControlledAtBank','exposed')
    s=state('exposed-exact-common-reload')
    assert s['tick']==5600 and s['lastClaim']==-1 and one(s,'CampPumpIntake')['hp']==12,s
    assess('exposed','fork-exposed')

def quiet_other_source():
    isolate('ControlledAtBank','quiet')
    s=state('quiet-other-bank-start')
    assert s['tick']==5600 and s['lastClaim']==-1,s
    v=menu('Y','quiet-remove-first-brace')
    choose(v,row(v,'TakeUp|'));back_out()
    set_down('UpArrow','braced pump intake','quiet-other-brace')
    set_down('RightArrow','camp guard frame','quiet-other-frame')
    v=menu('UpArrow','quiet-other-frame-assign')
    choose(v,row(v,'AssignFieldGuard|'));back_out()
    s=state('quiet-other-bank-assigned')
    source=one(s,'MirePool',15,17)
    v=menu('UpArrow','quiet-other-bank-pump')
    choose(v,row(v,'PumpLiquid|'+source['ID']+'|16|18|'));back_out()
    keys('Period','Period','Period')
    s=state('quiet-other-bank-after-draw')
    brace=one(s,'CampPumpIntake',15,18)
    assert not brace['attacked'] and brace['reserved'] is None and s['lastClaim']==-1 and brace['hp']==12,s
    assert one(s,'MirePool',15,17)['volume']==40 and one(s,'PouredLiquidPool',16,18)['volume']==20 and one(s,'MawToad',13,19)['hp']==22,s
    archive('QuietOutcome','fork-quiet')

def reserved_reload():
    isolate('ControlledCoverReserved','resumed')
    pending=state('fresh-pending-contact')
    brace=one(pending,'CampPumpIntake',14,18)
    home=one(pending,'MawToad',13,19)
    assert brace['reserved']==home['ID'] and brace['hp']==12 and not brace['attacked'],pending
    keys('Period')
    settled=state('resumed-native-interception')
    brace=one(settled,'CampPumpIntake')
    assert brace['attacked'] and brace['stopped'] and brace['hp']==12,settled
    corpse=next(i for i in settled['local'] if i['corpseSource']==home['ID'])
    keys('B')
    v=menu('Y','actual-remains-harvest')
    choose(v,row(v,'Harvest'))
    back_out()
    s=state('normal-frog-oil-recovery')
    print('recovered native oil', [x for x in s['pack'] if x['BlueprintName']=='FrogOil'],flush=True)
    archive('RecoveredOil','fork-resumed')
    assert call('stop')
    await_ready(lambda v:not v['playing'] and v['root'] is None,40)

if __name__=='__main__':
    globals()[sys.argv[1]]()
