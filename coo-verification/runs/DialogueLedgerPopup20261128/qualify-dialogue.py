from caravan_helpers import approach, use, reply, back_out
from play_helpers import call, keys, ROOT
from importlib.machinery import SourceFileLoader

media=SourceFileLoader('media', str(ROOT/'caravan-media.py')).load_module()
recording=SourceFileLoader('recording', str(ROOT/'record-game.py')).load_module()

def open_chat():
    route=approach('tally-route')
    assert route['distance']==1
    use(route,'Chat')
    assert call('dialogue')['open']

def inspect(name,node):
    for _ in range(10):
        view=call('dialogue-ledger',name)
        if not view['revealing']: break
    assert not view['revealing']
    assert view['ledger'] and view['open'] and view['mode']=='ScreenSpaceOverlay' and view['node']==node and view['tick']==5480,view
    text=[label['text'] for label in view['labels']]
    assert any('Darret Colwick' in t for t in text),text
    assert all('[Talk]' not in t for t in text)
    return text

back_out()
before=call('tally-ledger','modern-tally-before')
assert before['tick']==5480 and before['ink']==50
open_chat()
start=inspect('modern-greeting','Start')
assert 'Trade' in start and 'Attack' in start
media.snap('02-modern-greeting')
job=recording.record('conversation-popup-playtest',22)
reply("Show me what's on the rack")
rack=inspect('modern-rack','Wares')
assert any(t=='You have 50 Ink.' for t in rack) and any('86 Ink' in t and 'short 36' in t for t in rack),rack
recording.snap('03-modern-rack')
keys('DownArrow','DownArrow')
inspect('modern-moved-highlight','Wares')
recording.snap('04-modern-highlight')
reply("Let's trade.")
trade=call('trade-visible','trade-after-dialogue')
assert 'Trade' in trade['labels'] and not trade['chatOpen'] and not trade['chatCanvasActive'] and trade['tick']==5480,trade
recording.snap('05-trade-after-chat')
back_out()
closed=call('dialogue-ledger','closed-after-trade')
assert not closed['open'] and not closed['ledger'] and closed['phase']=='Normal',closed
assert call('tally-ledger','modern-tally-after')==before
recording.encode('conversation-popup-playtest',job)
