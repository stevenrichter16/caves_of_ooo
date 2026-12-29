from fan_flow import *

def check_same_fan(before, after):
    ids=lambda s: [item['ID'] for item in s['equipped'] if item['BlueprintName']=='LampveinFan']
    assert len(ids(before))==1 and ids(before)==ids(after), (before,after)

def thin_once(before, gas, screenshot=None):
    assert gas['Density']>5
    label=f"thin this cloud by 5 ({gas['Density']-5} remains)"
    row=fan_row(open_target(before,gas,'thin-world-row'),gas)
    assert row['Display'].startswith(label) and not row['IsDisabled'],row
    assert row['Command'].split('|')[7]==str(gas['Density']),row
    highlight(row)
    if screenshot:
        capture_to(screenshot)
    keys('Enter')
    after=note('thin-after',tick=before['tick']+10)
    assert f"You thin this cloud by 5. Density remaining: {gas['Density']-5}." in after['log'],after
    check_same_fan(before,after)
    return after

if __name__=='__main__':
    base_tick=archived_tick('FanReady')
    resume('FanReady')
    try:
        boot(base_tick)
        before=note('wait-before',tick=base_tick)
        gas=select(GAS,before)
        assert gas['visible'] and gas['Density']>5
        keys('Period')
        waited=note('wait-after',tick=base_tick+10)
        check_same_fan(before,waited)
    finally:
        leave('wait')

    resume('FanReady')
    try:
        boot(base_tick)
        base=note('thin-before',tick=base_tick)
        gas=select(GAS,base)
        assert gas==select(GAS,before) and base['equipped']==before['equipped']
        after=thin_once(base,gas,'01-fan-thin-preview')
        selected=select(GAS,after)
        assert selected and selected['creator']==gas['creator'],after
        capture_to('02-fan-thin-response')
        save('AfterFan','FanReady')
    finally:
        leave('thin')
