from routes import *
def inventory_search(word):
    keys('I')
    state=call('inventory-state')
    if state['panel']==0: keys('Tab')
    for key in ('Slash',*word.upper(),'Enter'):
        keys(key)

def close_inventory():
    for _ in range(4):
        state=call('current')
        if state['mode']=='Normal': return
        keys('Escape')
    raise RuntimeError(state)

if __name__=='__main__':
    inventory_search('choir')
    keys('F1')
    r=call('reader','ore-reader-before')
    print(r,flush=True)
    assert r['open'] and r['blueprint']=='ChoirIron',r
    close_inventory()
    keys('F5')
    archive('CinderholdOre','start-rested-receipt')
