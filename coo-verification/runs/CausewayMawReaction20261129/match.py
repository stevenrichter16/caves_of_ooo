from prepare import *
import shutil

marker='c6079358f8fc4e4d83fd8416612932e3'

def archive(label, receipt='fork-receipt'):
    keys('F5')
    time.sleep(.65)
    subprocess.run([sys.executable,'archive.py',label,receipt+'.json',marker],check=True,capture_output=True)

def capture(label):
    call('capture')
    time.sleep(.35)
    shutil.copyfile(ROOT/'screens/current.png',ROOT/f'screens/{label}.png')

def one(s, blueprint, x=None, y=None):
    return next(i for i in s['local'] if i['BlueprintName']==blueprint and (x is None or (i['x'],i['y'])==(x,y)))

def set_down(direction, subject, label):
    v=menu(direction,label)
    command=next(a['Command'] for a in v['rows'] if a['Command'].startswith('SetDown|')
                 and subject in a['Display'] and not a['IsDisabled'])
    choose(v,command)
    back_out()

def assess(branch, receipt):
    covering=branch=='covering'
    prefix=branch
    set_down('B' if covering else 'RightArrow','camp guard frame',prefix+'-set-guard-menu')
    view=menu('Y',prefix+'-assign-menu')
    choose(view,row(view,'AssignFieldGuard|'))
    back_out()
    assigned=state(prefix+'-assigned')
    brace=one(assigned,'CampPumpIntake',14,18)
    assert brace['guard'] and brace['reserved'] is None and brace['hp']==12,assigned
    home=one(assigned,'MawToad',13,19)
    print('resident',home['ID'],'hp',home['hp'],'brain',home['goal'],flush=True)

    keys('Period')
    quiet=state(prefix+'-no-draw')
    assert quiet['tick']>assigned['tick'] and quiet['lastClaim']==-1 and one(quiet,'CampPumpIntake')['reserved'] is None,quiet
    source=one(quiet,'MirePool',14,17)
    assert source['volume']==60 and source['draw']==-1,source

    view=menu('Y',prefix+'-pump-menu')
    action=row(view,'PumpLiquid|'+source['ID']+'|15|18|')
    if covering:capture('01-working-intake')
    choose(view,action)
    back_out()
    stroked=state(prefix+'-stroke')
    assert one(stroked,'MirePool',14,17)['volume']==40 and one(stroked,'PouredLiquidPool',15,18)['volume']==20,stroked
    for attempt in range(6):
        pulse=state(prefix+'-native-'+str(attempt))
        exact=one(pulse,'CampPumpIntake',14,18)
        if exact['attacked']:break
        if exact['reserved'] is not None and not (ROOT/'archives'/('ControlledCoverReserved' if covering else 'ExposedReserved')).exists():
            archive('ControlledCoverReserved' if covering else 'ExposedReserved',receipt)
        keys('Period')
    else:raise RuntimeError('No native contact')
    assert exact['stopped']==covering and exact['spent']==home['ID'] and exact['reserved'] is None,pulse
    assert pulse['xp']==quiet['xp'],pulse
    if covering:
        assert exact['hp']==12 and not any(i['ID']==home['ID'] for i in pulse['local']),pulse
        corpse=next(i for i in pulse['local'] if i['corpseSource']==home['ID'])
        assert (corpse['x'],corpse['y'])==(13,19) and corpse['killer']==exact['guard'],pulse
    else:
        assert exact['hp']<12 and one(pulse,'MawToad',13,19)['hp']==22,pulse
        assert not any(i['corpseSource']==home['ID'] for i in pulse['local']),pulse
    print(branch,'health',exact['hp'],'reserve tick',pulse['lastClaim'],'normal XP',pulse['xp'],flush=True)
    view=menu('Y',prefix+'-outcome-menu')
    capture('02-covered-result' if covering else '03-exposed-result')
    back_out()
    archive('CoverOutcome' if covering else 'ExposedOutcome',receipt)
    return pulse

if __name__=='__main__':
    set_down('Y','braced pump intake','brace-siting-menu')
    s=state('matched-common-brace')
    assert one(s,'CampPumpIntake',14,18)['hp']==12
    archive('AtBank')
    assess('covering','fork-receipt')
