from play import *
def trade_select(blueprint,player):
    s=call('trade-cursor')
    side='pack' if player else 'shop'
    cursor='right' if player else 'left'
    panel=1 if player else 0
    if s['panel']!=panel: keys('Tab')
    item=next(row for row in s[side] if row['BlueprintName']==blueprint)
    n=item['i']-s[cursor]
    if n: batch('DownArrow' if n>0 else 'UpArrow',abs(n))
    actual=call('trade-cursor')
    assert actual['panel']==panel and actual[cursor]==item['i'],(item,actual)
    return item
