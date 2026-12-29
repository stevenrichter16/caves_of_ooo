from play_helpers import *
from caravan_helpers import moves, choose, back_out, keep
from collections import deque

def route_steps(pos,goals,rows):
    q=deque([(pos,[])])
    used={pos}
    while q:
        cur,path=q.popleft()
        if cur in goals:
            return path
        for d,key in moves.items():
            peer=cur[0]+d[0],cur[1]+d[1]
            if peer in used or not(0<=peer[0]<len(rows[0]) and 0<=peer[1]<len(rows)):
                continue
            used.add(peer)
            if rows[peer[1]][peer[0]] in '#!~':
                continue
            q.append((peer,path+[key]))
    raise RuntimeError((pos,goals,'no dry path'))

def walk_to(goals,label):
    last=None
    prefix=''
    for index in range(14):
        g=call('grid')
        pos=g['x'],g['y']
        if pos in goals:
            return call('rope-state',label)
        if last==pos: raise RuntimeError((pos,'movement did not progress',prefix))
        last=pos
        path=route_steps(pos,goals,g['rows'])
        prefix=path[:6]
        keys(*prefix)
    raise RuntimeError((pos,'walk exceeded expected route length'))

def read_anchor(state,label,capture=None):
    anchor=state['anchors'][0]
    back_out()
    for _ in range(3):
        keys('C')
        if call('current')['mode']=='AwaitingTalkDirection': break
    else: raise RuntimeError('Could not open the ordinary direction picker')
    keys(moves[(anchor['X']-state['x'],anchor['Y']-state['y'])])
    view=call('world-actions',label+'-menu')
    pick='PickTarget:'+anchor['ID']
    if any(r['Command']==pick for r in view['rows']):
        choose(view,pick)
        view=call('world-actions',label+'-anchor')
    choose(view,'Examine')
    reader=call('reader-full',label)
    if capture is not None: capture()
    back_out()
    return reader,view
