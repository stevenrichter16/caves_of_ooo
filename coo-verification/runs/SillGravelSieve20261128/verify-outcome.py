from play_helpers import *
after=call('bank-state','fresh-comparison')
original=json.loads((ROOT/(sys.argv[1]+'.json')).read_text())['data']['result']
for key in ('zone','x','y','tick','hp','purse','deposit','stock','well','marks'):
    assert after[key]==original[key],(key,after[key],original[key])
print(after['tick'],after['hp'],after['well'],[(i['ID'],i['BlueprintName']) for i in after['stock']],flush=True)
print(call('stop','fresh-bank-stop'),flush=True)
await_ready(lambda s:not s['playing'] and not s['compiling'] and s['root'] is None,30)
