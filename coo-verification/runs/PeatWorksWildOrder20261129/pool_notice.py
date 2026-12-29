from wild import *
from buy import keep as archive_save

POOL = '17832'
LOCATION = (52,3)
VIEWPOINT = (53,4)
FILL = f'FillLiquidVessel|{POOL}|bog-mire'
REASON = 'Your flasks are full. Use an empty flask to collect bog mire.'

def pool_menu(label):
    menu = work(*LOCATION,label+'-opening')
    if menu['target'] != POOL:
        menu = aims(menu,POOL,lambda _:False)
    assert menu['target'] == POOL,menu
    return call('world-actions',label)

def volumes(label):
    state=call('pool-notice-state',label)
    print(label,state,flush=True)
    return state

def go():
    start('fork-visitor','pool-notice-fork',ZONE)
    walk(*VIEWPOINT,'pool-notice-walk',minimum_health=20)
    before = volumes('pool-notice-before')
    assert before['flask']==12 and before['liquid']=='water' and before['pool']>=12,before
    menu=pool_menu('pool-notice-blocked')
    assert menu['status'].count(REASON)==1 and all(r['Command']!=FILL for r in menu['rows']),menu
    snap('pool-notice-flask-full')
    back_out()
    assert volumes('pool-notice-after-reading')==before
    pack_action(FLASK,lambda row: row['command'].startswith('PourLiquidVessel|water|12|') and row['command'].endswith('|54|4'),'pool-notice-spill-water')
    emptied=volumes('pool-notice-emptied')
    assert emptied['flask']==0 and emptied['pool']==before['pool'] and emptied['pouredWater']==12,emptied
    available=pool_menu('pool-notice-now-fillable')
    assert REASON not in available['status'] and sum(r['Command']==FILL and not r['IsDisabled'] for r in available['rows'])==1,available
    choose(available,FILL,'pool-notice-fill-available')
    back_out()
    filled=volumes('pool-notice-filled')
    assert filled['flask']==12 and filled['liquid']=='bog-mire' and filled['pool']==before['pool']-12 and filled['pouredWater']==12,filled

    archive_save('PoolNoticeFilled',filled['tick'],'pool-notice-fork')

if __name__=='__main__':
    try: go()
    finally: stop()
