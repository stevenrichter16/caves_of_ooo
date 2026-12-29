from work import *

SCRAPER='7372'
VENT='14443'
HOLDER='14444'

def survey(name=None): return call('cave-survey', name)

def source(view,id=VENT): return next(o for o in view['sources'] if o['ID']==id)

def count(view, bp):
    return sum(e['units'] for e in view['inventory'] if e['BlueprintName']==bp)

def open_scraper(label):
    back_out()
    keys('I')
    view=call('pack-cursor')
    for _ in range(8):
        if view['panel']==1: break
        keys('Tab');view=call('pack-cursor')
    assert view['panel']==1,view
    valid=[n for n,e in enumerate(view['rows']) if e['id']]
    dest=next(n for n in valid if view['rows'][n]['id']==SCRAPER)
    n=valid.index(dest)-valid.index(view['cursor'])
    if n:keys(*(['DownArrow' if n>0 else 'UpArrow']*abs(n)))
    keys('Enter')
    return call('pack-cursor',label)

def select_scrape(view, command, image):
    rows=view['actions']
    i=next(i for i,r in enumerate(rows) if r['command']==command)
    n=i-view['popupCursor']
    if n:keys(*(['DownArrow' if n>0 else 'UpArrow']*abs(n)))
    assert call('pack-cursor')['actions'][i]['command']==command
    snap(image)
    keys('Enter')
    back_out()
