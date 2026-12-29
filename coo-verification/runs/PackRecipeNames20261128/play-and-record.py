from play_helpers import *
from importlib.machinery import SourceFileLoader
m=SourceFileLoader('record_game',str(ROOT/'record-game.py')).load_module()

which=sys.argv[1]
if which=='haft':
    before=call('recipes-view','haft-before')
    recipe,source,result='shape_haft','SalvagedTimber','FieldHaftComponent'
    expected='Rough field haft'
    inspect='Cook'
    title='shape-a-field-haft'
else:
    before=call('recipes-view','bandage-before')
    recipe,source,result='bandage','KnotflaxCord','KnotflaxBandage'
    expected='Knotflax bandage'
    inspect='serrated_kit'
    title='make-a-knotflax-bandage'
original=next(x for x in before['items'] if x['bp']==source)
assert before['panel']==4,before
if before['subtab']!='Forge': keys('F')

def select(state, name):
    cursor=state['cursor']
    rows=state['rows']
    choices=[i for i,r in enumerate(rows) if not r['header']]
    target=next(i for i in choices if rows[i]['name']==name)
    delta=choices.index(target)-choices.index(cursor)
    if delta: keys(*[('DownArrow' if delta>0 else 'UpArrow')]*abs(delta))
    return target

video=m.record(title,26)
keys('P')
view=call('recipes-view',which+'-opened-recipes')
assert view['subtab']=='Recipes' and view['tick']==before['tick']
ia=select(view,inspect)
check=call('recipes-view',which+'-unavailable')
assert check['cursor']==ia and check['rows'][ia]['disabled'] and check['tick']==before['tick']
m.snap('02-food-effects' if which=='haft' else '04-missing-material')
if which!='haft':
    keys('Enter')
    refusal=call('recipes-view','serrated-refused')
    assert refusal['tick']==before['tick'] and refusal['cursor']==ia
select(check,recipe)
chosen=call('recipes-view',which+'-ready')
picked=chosen['rows'][chosen['cursor']]
assert picked['name']==recipe and picked['id']==original['id'] and picked['label']==expected and not picked['disabled'],picked
m.snap('01-weapon-parts' if which=='haft' else '05-medical-supplies')
time.sleep(1.3)
keys('Enter')
world=call('current',which+'-world')
after=call('recipes-view',which+'-after')
assert world['mode']=='Normal' and after['tick']==before['tick']+10,(world,after)
assert not any(x['id']==original['id'] for x in after['items'])
made=next(x for x in after['items'] if x['bp']==result)
print('Made',made,'from',original['id'],'tick',before['tick'],'to',after['tick'],flush=True)
keys('I','Tab')
m.snap('03-haft-in-inventory' if which=='haft' else '06-bandage-in-inventory')
m.encode(title,video)
