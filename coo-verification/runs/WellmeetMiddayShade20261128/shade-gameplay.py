from shade_common import *

try:
    kit=call('kit-and-placement','final-supplied-awning')
    before,merchant,player=state('before-final-awning-2930')
    assert kit['valid'] and (merchant['x'],merchant['y'])==(44,16) and not merchant['cover']
    keys('Numpad3')
    approach,merchant,player=state('approach-before-setting-down')
    assert (player['x'],player['y'])==(41,15) and (merchant['x'],merchant['y'])==(44,16)
    menu=select_item('awning')
    index=next(i for i,r in enumerate(menu['actions']) if '|41|15|42|16|' in r and 'SetDown|' in r)
    keys(chr(ord('A')+index))
    back_out()
    placed,merchant,player=state('new-awning-merchant-arrival')
    assert placed['tick']==2950 and merchant['cover'] and (merchant['x'],merchant['y'])==(43,16)
    assert player['cover']
    assert any(row['id']==kit['kit'] and row['standing'] and (row['x'],row['y'])==(42,16) for row in placed['shade'])
    keys('RightArrow')
    later,merchant,player=state('next-turn-both-under-awning')
    assert later['tick']==2960 and merchant['cover'] and player['cover']
    keep('ShadeBeforeInteraction')
    use(contact(later,merchant),'Examine')
    examined=call('reader-full','wayfarer-under-awning-reader')
    assert any('Resting in the shade' in s['Text'] for s in examined['sections']),examined
    media.snap('02-wayfarer-in-shade')
    back_out()
    use(contact(later,merchant),'Chat')
    conversation=call('dialogue','wayfarer-under-awning-dialogue')
    reply("Let's trade.")
    stock=call('trade-view','wayfarer-under-awning-trade')
    assert stock['trade'] and stock['vendor']['id']==TRADE_ID and len(stock['stock'])>0,stock
    media.snap('03-trade-under-awning')
    back_out()
    still,merchant,player=state('quiet-under-awning-before-save')
    assert still['tick']==2960 and merchant['cover']
    keep('UnderAwning')
    print('Native shade arrival, reader and trade',merchant['x'],merchant['y'],len(stock['stock']),flush=True)
finally:
    call('stop','shade-gameplay-stop')
    await_ready(lambda s:not s['playing'] and s['root'] is None,45)
