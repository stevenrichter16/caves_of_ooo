from play_helpers import *
from caravan_helpers import approach,use,reply,back_out,keep

def open_talk():
    use(approach('tally-route'),'Chat')

def state(label):
    s=call('tally-ledger',label)
    print(label,s,flush=True)
    return s

initial=state('baseline-wallet')
assert initial['ink']==50 and initial['desk'] and sum(i['id']=='22542' for i in initial['stock'])==1,initial
open_talk()
reply("Show me what's on the rack")
call('dialogue','baseline-rack-rows')
reply("The loaner dagger.")
back_out()
rented=state('baseline-rented')
cost=next(i['cost'] for i in initial['stock'] if i['id']=='22542')
assert [i['id'] for i in rented['loans']]==['22542'] and rented['ink']==50-cost,rented
assert not any(i['id']=='22542' for i in rented['stock']),rented
keep('TallyOriginalRented')
open_talk()
reply("I'm here to return a weapon")
call('dialogue','baseline-return-row')
reply("Here you are")
back_out()
returned=state('baseline-returned')
assert returned['loans']==[] and returned['ink']==50-cost+cost//2,returned
assert any(i['id']=='22542' for i in returned['stock']),returned
call('stop','baseline-cycle-stop')
await_ready(lambda s:not s['playing'] and s['root'] is None,50)
