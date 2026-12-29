
from earned_flow import *
import sys

def talk(identity,label):
    normal()
    for n in range(3):
        m=aim(identity,label+'-world')
        if any('chat' in r['Display'].lower() for r in m['rows']):
            select_world(lambda r:'chat' in r['Display'].lower())
            return call('dialogue',label+'-dialogue')
        normal()
    raise RuntimeError(('No talk row',identity,m))

def choose(text,label):
    visible=call('dialogue',label+'-before')
    index=next(i for i,choice in enumerate(visible['choices']) if text.lower() in choice.lower())
    if visible['cursor']!=index:
        step=index-visible['cursor']
        batch('DownArrow' if step>0 else 'UpArrow',abs(step))
    for _ in range(3):
        if call('current')['mode'] not in ('DialogueOpen','ConversationOpen'):
            break
        p=call('dialogue')
        if p['choices']!=visible['choices']:
            break
        if p['cursor']!=index: raise RuntimeError(p)
        keys('Enter')
    next_page=call('dialogue',label+'-after')
    print(label,next_page['state'],next_page['choices'],flush=True)
    return next_page

def get_actor(name):
    s=call('hearth-state')
    people=[e for e in s['targets'] if name.lower() in e['name'].lower()]
    people.sort(key=lambda e:max(abs(s['x']-e['x']),abs(s['y']-e['y'])))
    return people[0]['ID']

def report_ore():
    s=call('hearth-state')
    smith=next(e for e in s['targets'] if e['request']=='cinderhold-iron')
    m=aim(smith['ID'],'iron-request')
    if any(a['Command']=='RegionalRequest:accept' for a in m['rows']):
        select_world(lambda a:a['Command']=='RegionalRequest:accept')
        normal()
        m=aim(smith['ID'],'iron-delivery')
    assert any(a['Command']=='RegionalRequest:deliver' for a in m['rows']),m
    select_world(lambda a:a['Command']=='RegionalRequest:deliver')
    normal()
    paid=state('iron-job-paid')
    assert paid['drams']==s['drams']+24,paid
    assert sum(e['count'] for e in paid['pack'] if e['BlueprintName']=='ChoirIron')==0
    take('IronPaid','last-fork')
    return paid

def pay_for_seal():
    elder=get_actor('elder')
    print('elder',elder,flush=True)
    talk(elder,'elder-first')
    choose('Is something wrong here?', 'drowned-level-question')
    choose("I'll see to it.", 'accept-drowned-level')
    normal()
    talk(elder,'elder-accepted')
    follow=choose('About the drowned level','drowned-level-offered-approaches')
    if '--inspect' in sys.argv:
        return
    handed=next(x for x in follow['choices'] if 'hand over' in x.lower() or 'use 4' in x.lower() or 'give 4 fire clay' in x.lower())
    choose(handed,'four-clay-handover')
    normal()
    s=state('sealed-by-four-authored-clay')
    keys('Period')
    talk(elder,'elder-complete')
    choose("It's done: the drowned level", 'report-clay-seal')
    if call('dialogue')['open']:
        choose('Glad to help','complete-report')
    normal()
    paid=state('clay-seal-paid')
    assert paid['drams']==s['drams']+50,paid
    take('ClayPaid','last-fork')
    return paid

if __name__=='__main__':
    if '--finish' not in sys.argv:
        pay_for_seal()
    if '--inspect' not in sys.argv:
        report_ore()
