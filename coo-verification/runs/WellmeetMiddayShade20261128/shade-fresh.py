from shade_common import *
try:
    fresh,merchant,player=state('fresh-continue-under-awning')
    assert fresh['tick']==2960 and merchant['cover'] and player['cover']
    assert (merchant['x'],merchant['y'])==(43,16)
    kit=next(row for row in fresh['shade'] if row['standing'])
    assert (kit['x'],kit['y'])==(42,16)
    use(contact(fresh,kit),'TakeUp|Overworld.19.14.0|'+kit['id'])
    after,merchant,player=state('after-awning-take-up')
    if (merchant['x'],merchant['y'])!=(44,16):
        keys('Period')
        after,merchant,player=state('after-take-up-next-turn')
    assert not after['shade'] and not player['cover'] and not merchant['cover']
    assert (merchant['x'],merchant['y'])==(44,16)
    assert call('awning-pack','taken-up-exact-awning')==[kit['id']]
    media.snap('04-back-at-the-original-post')
    keep('PackedAwning')
    print('Fresh Continue preserved shade and ordinary Take Up returned merchant home',after['tick'],flush=True)
finally:
    call('stop','shade-fresh-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
