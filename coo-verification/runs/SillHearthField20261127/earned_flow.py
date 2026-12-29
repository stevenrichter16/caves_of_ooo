
from branch_flow import *

def state(label):
    status=call("hearth-state",label)
    print(label,status["zone"],(status["x"],status["y"]),status["tick"],status["hp"],status["drams"],
          [(e["ID"],e["BlueprintName"],e["count"]) for e in status["pack"]],flush=True)
    return status

def aim(identity,label):
    for attempt in range(5):
        status=call('hearth-state')
        target=next(e for e in status["targets"] if e["ID"]==identity)
        dx,dy=target["x"]-status["x"],target["y"]-status["y"]
        if (dx,dy)==(0,0):
            keys('C','Period')
            return call('world-actions',label)
        key=next((key for x,y,key in DIRECTIONS if (dx,dy)==(x,y)), None)
        if key is not None:
            keys('C',key)
            offered=call('world-actions',label)
            if any(row['Command'].startswith('PickTarget') and identity in row['Command'] for row in offered['rows']):
                select_world(lambda row:row['Command'].startswith('PickTarget') and identity in row['Command'])
                offered=call('world-actions',label+'-selected')
            if any(row['Command']=='PickCell' for row in offered['rows']) and not any(
                    row['Command']=='Harvest' or 'chat' in row['Display'].lower() for row in offered['rows']):
                select_world(lambda row:row['Command']=='PickCell')
                possible=call('world-actions',label+'-pick')
                if any(row['Command'].startswith('PickTarget') and identity in row['Command'] for row in possible['rows']):
                    select_world(lambda row:row['Command'].startswith('PickTarget') and identity in row['Command'])
                    offered=call('world-actions',label+'-selected')
            return offered
        grid=call('grid')
        adjacent=[(target["x"]-x,target["y"]-y) for x,y,_ in DIRECTIONS if
                  0<=target["x"]-x<len(grid['rows'][0]) and 0<=target["y"]-y<len(grid['rows'])
                  and grid["rows"][target["y"]-y][target["x"]-x] not in '#!VF~']
        adjacent.sort(key=lambda p:max(abs(p[0]-status["x"]),abs(p[1]-status["y"])))
        walked=False
        for x,y in adjacent:
            try:
                walk(x,y,label+'-within-reach')
                walked=True
                break
            except RuntimeError:
                continue
        assert walked,(identity,target)
    raise RuntimeError(('not reached',identity))

def harvest(identity,label):
    menu=aim(identity,label+'-menu')
    assert any(row['Command']=='Harvest' and not row['IsDisabled'] for row in menu['rows']),menu
    select_world(lambda row:row['Command']=='Harvest' and not row['IsDisabled'])
    normal()
    return state(label)
