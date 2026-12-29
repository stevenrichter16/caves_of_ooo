from paid import *
from wild import stop

def go():
    start('fork-wild-repaired','wild-repaired-fork',ZONE)
    state=call('wild-restored-state','wild-repaired-fresh-continue')
    assert state['tick']==5020 and state['drams']==16 and state['hp']==33,state
    assert state['rig']=={'ID':'15864','repaired':True},state
    assert state['order']['phase']=='HandedOver' and state['order']['Payout']==state['order']['Escrow']==0,state
    assert state['box']==[48,6] and state['reserved'] is None and state['contents']==[],state
    assert not {'17865','17873'}.intersection(e['ID'] for e in state['pack']+state['buyerPack']),state
    assert {o['ID'] for o in state['residents'] if o['BlueprintName'] in ('MawToad','SariSnake')}=={'urqu:-1:s1','urqu:-1:s2','17440'},state
    menu=work(55,5,'wild-repaired-buyer-menu')
    menu=aims(menu,RESSA,lambda r:r['Command']=='Examine')
    snap('05-after-fresh-continue')
    assert all(not r['Command'].startswith(('PeatClayPayout|','PeatClayHandover|')) for r in menu['rows']),menu
    back_out()
    final=call('wild-restored-state','wild-repaired-after-reading')
    assert final['drams']==state['drams'] and final['tick']==state['tick'],final
    print('Verified exact original play result through fresh Continue',state['tick'],state['drams'],state['box'],state['rig'],flush=True)

if __name__=='__main__':
    try: go()
    finally: stop()
