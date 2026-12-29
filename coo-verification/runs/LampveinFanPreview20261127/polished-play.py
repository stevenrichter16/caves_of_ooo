from fan_flow import *

def current_fan(state):
    return [r['ID'] for r in state['equipped'] if r['BlueprintName']=='LampveinFan']

def act_with_fan(state, cloud, mode, capture=None):
    remainder=max(0,cloud['Density']-5)
    assert (mode=='clear')==(remainder==0)
    expected='clear this cloud' if remainder==0 else f'thin this cloud by 5 ({remainder} remains)'
    row=fan_row(open_target(state,cloud,mode+'-final-menu'),cloud)
    assert row['Display'].startswith(expected+' - ') and not row['IsDisabled'],row
    assert row['Hint']=='Gas can change again as the turn advances.',row
    assert row['Command'].split('|')[7]==str(cloud['Density']),row
    highlight(row)
    if capture:
        capture_to(capture)
    keys('Enter')
    after=note(mode+'-final-after',tick=state['tick']+10)
    assert current_fan(after)==current_fan(state)==['23321']
    report='You fan this cloud away.' if remainder==0 else f'You thin this cloud by 5. Density remaining: {remainder}.'
    assert report in after['fanMessages'],(report,after)
    if remainder==0:
        assert select(cloud['ID'],after) is None,after
    else:
        assert select(cloud['ID'],after)['creator']==cloud['creator'],after
    return after

def local_clouds(state):
    return [gas for gas in state['gas'] if gas['visible'] and not gas['Stable'] and
            gas['creator']=='11384' and gas['Density']>0 and
            max(abs(state['x']-gas['x']),abs(state['y']-gas['y']))<=1]

if __name__=='__main__':
    resume('FanReady')
    try:
        boot(7120)
        start=note('thin-final-before',hp=33,tick=7120)
        cloud=select(GAS,start)
        assert (cloud['Density'],cloud['creator'])==(60,'11384')
        thin=act_with_fan(start,cloud,'thin','01-fan-thin-preview')
        capture_to('02-fan-thin-response')
        save('PolishedThin','FanReady')
    finally:
        leave('thin-final')

    resume('PolishedThin')
    try:
        boot(archived_tick('PolishedThin'))
        s=note('thin-final-fresh')
        assert all(s[k]==thin[k] for k in ('x','y','tick','hp','equipped','gas'))
        for attempt in range(13):
            state=note(f'clear-final-search-{attempt}')
            if state['hp']<18:
                break
            clouds=local_clouds(state)
            small=next((gas for gas in clouds if gas['Density']<=5),None)
            if small:
                note('clear-final-before')
                save('ClearReady','PolishedThin')
                cleared=act_with_fan(state,small,'clear','03-fan-clear-preview')
                capture_to('04-fan-clear-response')
                save('PolishedClear','PolishedThin')
                break
            medium=next((gas for gas in clouds if 7<=gas['Density']<=18),None)
            if medium:
                row=fan_row(open_target(state,medium,f'clear-final-prep-{attempt}'),medium)
                select_world(lambda r:r['Command']==row['Command'])
            else:
                keys('Period')
    finally:
        leave('clear-final')

    if (ROOT/'archives'/'PolishedClear').exists():
        resume('PolishedClear')
        try:
            boot(archived_tick('PolishedClear'))
            c=note('clear-final-fresh')
            assert all(c[k]==cleared[k] for k in ('x','y','tick','hp','equipped','gas'))
        finally:
            leave('clear-final-reload')
