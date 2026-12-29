from play_helpers import *
s=call('groundwire-state','fresh-charged')
before=json.loads((ROOT/'charged-earned.json').read_text())['data']['result']
assert s==before,(s,before)
keys('Period')
r=call('groundwire-state','ordinary-wait-result')
print('Wait',(r['tick'], r['hp'],r['charge']),next(t for t in r['tiles'] if(t['X'],t['Y'])==(61,9)),flush=True)
assert (r['x'],r['y'])==(61,8) and r['tick']>s['tick'],r
assert r['charge'] is None and r['equipped']==s['equipped'],r
assert next(t['charge'] for t in r['tiles'] if(t['X'],t['Y'])==(61,9))==0,r
keep('Waited')
