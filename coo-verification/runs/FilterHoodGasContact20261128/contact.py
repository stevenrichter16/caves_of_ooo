from footing import *
from screen import choose_pack_item
label=sys.argv[1]
before=call('gas-state',label+'-before')
s=call('groundwire-state',label+'-before-gear')
assert before['zone']=='Overworld.15.8.0' and (before['x'],before['y'])==(43,12) and before['gas'] is None,before
m=next(i for i in before['items'] if i['gasId']=='marsh-gas' and (i['x'],i['y'])==(44,12) and i['creator']=='11384')
if label.startswith('worn'):
    choose_pack_item('15125','equip_auto',label)
    worn=call('groundwire-state',label+'-worn')
    assert any(i['id']=='15125' for i in worn['equipped']) and worn['tick']==before['tick'],worn
else:
    assert any(i['id']=='15125' for i in s['pack']) and all(i['id']!='15125' for i in s['equipped']),s
prior=call('gas-contact-events',label+'-pre-events')
assert prior['active'],prior
keys('RightArrow')
after=call('gas-state',label+'-after')
event=call('gas-contact-events',label+'-events')
assert (after['x'],after['y'])==(44,12) and after['tick']==before['tick']+10,after
assert any(e['Kind']=='Applied' for e in event['events']),event
print(label, 'tick',after['tick'],'HP',after['hp'],'gas',after['gas'],flush=True)
for e in event['events']:
    if e['Category']=='gas': print(e['Kind'],e['PayloadJson'],flush=True)
try:
    snap(label+'-first-contact')
except RuntimeError as failure:
    print('Capture deferred',str(failure)[:130],flush=True)
keep('Contact'+label.title().replace('-',''))
