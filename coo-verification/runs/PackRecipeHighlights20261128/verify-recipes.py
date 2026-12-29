from play_helpers import *
from importlib.machinery import SourceFileLoader
media = SourceFileLoader('record_game', str(ROOT/'record-game.py')).load_module()
branch = sys.argv[1]
def select(view, expected):
    choices = [i for i, row in enumerate(view['rows']) if not row['header']]
    target = next(i for i in choices if view['rows'][i]['name'] == expected)
    delta = choices.index(target) - choices.index(view['cursor'])
    if delta:
        keys(*(['DownArrow' if delta > 0 else 'UpArrow'] * abs(delta)))
    return target
try:
    start = call('recipes-view')
    assert start['panel'] == 4
    if start['subtab'] != 'Forge':
        keys('F')
    job = media.record('recipe-effects-preview', 16) if branch == 'GrainCarried' else None
    keys('P')
    view = call('recipes-view', branch+'-recipes')
    assert view['subtab'] == 'Recipes' and view['tick'] == start['tick'], view
    checks = [('shape_haft', 'Strength cap 1', False, '01-haft'),
              ('Cook', '+20 heat resist (100 turns)', True, '02-food')] if branch == 'GrainCarried' else [
              ('serrated_kit', '+1 penetration', True, '03-weapon-effects'),
              ('bandage', 'Stops bleeding', False, '04-bandage')]
    for name, highlight, disabled, screenshot in checks:
        target = select(view, name)
        view = call('recipes-view', screenshot)
        row = view['rows'][target]
        assert view['cursor'] == target and view['tick'] == start['tick'], view
        assert row['disabled'] == disabled and highlight in row['highlights'], row
        rendered = [label for label in view['labels'] if highlight in label]
        assert rendered and (name != 'Cook' or any('Heals 3d4 HP' in label for label in rendered)), view['labels']
        assert name != 'serrated_kit' or any('20% bleed on damaging hit' in label for label in rendered), view['labels']
        print(row['label'], row['highlights'], 'unavailable' if row['disabled'] else 'available', flush=True)
        media.snap(screenshot)
        time.sleep(.8)
    if branch == 'GrainCarried':
        keys('Enter')
        refused = call('recipes-view', 'disabled-no-consumption')
        assert refused['tick'] == start['tick'] and refused['items'] == start['items'] and refused['subtab'] == 'Recipes'
        media.encode('recipe-effects-preview',job)
finally:
    state = call('runtime-ready')
    if state['playing'] and state['owned']:
        call('stop',branch+'-stop')
    await_ready(lambda state:not state['playing'] and state['root'] is None,45)
