from caravan_helpers import *
from caravan_media import snap

def select_ground(key,label):
    back_out()
    keys('C')
    if call('current')['mode']!='AwaitingTalkDirection':
        raise RuntimeError('No direction picker')
    keys(key)
    view=call('world-actions',label)
    print(label,[(a['Command'],a['Display']) for a in view['rows']],flush=True)
    return view

def find_group(view,label):
    for i in range(3):
        if any(r['Command'].startswith('MaterialField|') for r in view['rows']): return view
        if any(r['Command']=='ToolGroup|spread a material here' for r in view['rows']):
            choose(view,'ToolGroup|spread a material here')
        elif any(r['Command']=='PickCell' for r in view['rows']):
            choose(view,'PickCell')
        else: break
        view=call('world-actions',label+str(i))
        print(label,[(a['Command'],a['Display']) for a in view['rows']],flush=True)
    return view

def material(view,verb):
    return next(r['Command'] for r in view['rows'] if '|'+verb+'|' in r['Command'])

def read_ground(key,label,capture=None):
    view=select_ground(key,label+'-world')
    if not any(r['Command']=='Examine' for r in view['rows']):
        if any(r['Command']=='PickCell' for r in view['rows']): choose(view,'PickCell')
        view=call('world-actions',label+'-cell')
    choose(view,'Examine')
    reader=call('reader-full',label)
    print(label,reader.get('title'),reader.get('sections'),flush=True)
    if capture: snap(capture)
    back_out()
    return reader
