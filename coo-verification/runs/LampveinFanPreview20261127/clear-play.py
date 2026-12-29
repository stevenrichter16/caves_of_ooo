from fan_flow import *

def safe(state):
    return state['mode']=='Normal' and state['hp']>=18

def close_clouds(state):
    return [g for g in state['gas'] if g['visible'] and not g['Stable']
            and max(abs(state['x']-g['x']),abs(state['y']-g['y']))<=1
            and g['creator']=='11384' and g['Density']>0]

def apply_clear(state, gas):
    row=fan_row(open_target(state,gas,'clear-world-row'),gas)
    assert row['Display'].startswith('clear this cloud') and not row['IsDisabled'],row
    highlight(row)
    capture_to('03-fan-clear-preview')
    keys('Enter')
    after=note('clear-after',tick=state['tick']+10)
    assert select(gas['ID'],after) is None and 'You fan this cloud away.' in after['log'],after
    assert state['equipped']==after['equipped'],after
    capture_to('04-fan-clear-response')
    save('AfterClear','AfterFan')

resume('AfterFan')
try:
    boot(archived_tick('AfterFan'))
    s=note('thin-fresh')
    expected=json.loads((ROOT/'thin-after.json').read_text())['data']['result']
    fields=('x','y','tick','hp','equipped','fans','bellows')
    assert all(s[k]==expected[k] for k in fields), (s,expected)
    assert select(GAS,s)==select(GAS,expected),(s,expected)
    if select(GAS,s):
        initial=open_target(s,select(GAS,s),'later-douse-menu')
        if any(row['Command']=='DouseWorld|11384' and not row['IsDisabled'] for row in initial['rows']):
            select_world(lambda row: row['Command']=='DouseWorld|11384')
            s=note('doused-before-clear')
        else:
            normal()
    for i in range(16):
        s=note(f'clear-search-{i}')
        assert safe(s),s
        candidates=close_clouds(s)
        small=next((g for g in candidates if g['Density']<=5),None)
        if small:
            note('clear-before')
            apply_clear(s,small)
            break
        if not candidates:
            break
        medium=next((g for g in candidates if 8<=g['Density']<=18 and (g['x'],g['y'])!=(s['x'],s['y'])),None)
        if medium:
            row=fan_row(open_target(s,medium,f'clear-prep-row-{i}'),medium)
            select_world(lambda r:r['Command']==row['Command'])
        else:
            keys('Period')
    else:
        print('No near natural density of 1–5 within bounded play.',flush=True)
finally:
    leave('clear')
