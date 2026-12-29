from opened_route import *

def go():
    source=json.loads((ROOT/'same-rig-restored.json').read_text())['data']['result']
    start('fork-south-repaired','south-repaired-fork',ZONE)
    fresh=observe('south-fresh-continue')
    for key in ('tick','drams','hp','rig','order','plan','box','contents','pack','residents'):
        assert fresh[key]==source[key],(key,fresh[key],source[key])
    assert fresh['drams']==16 and fresh['rig']=={'ID':'15864','repaired':True},fresh
    assert fresh['box']==[40,3] and fresh['order']['Payout']==fresh['order']['Escrow']==0,fresh
    pools=call('read-crossing','south-pools-after-continue')['pools']
    assert pools==[{'x':52,'volume':0},{'x':53,'volume':12}],pools
    menu=work(55,5,'south-fresh-buyer-menu')
    menu=aims(menu,RESSA,lambda r:r['Command']=='Examine')
    assert not any(row['Command'].startswith(('PeatClayPayout|','PeatClayHandover|')) for row in menu['rows']),menu
    snap('04-south-result-after-continue')
    back_out()

if __name__=='__main__':
    try: go()
    finally: stop()
