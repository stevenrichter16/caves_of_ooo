"""Native keyboard play through the exact Gleaners-era Equipment changes."""
import json
from pathlib import Path
import runpy
from helpers import enter_game,keys,snap,stop
from play_helpers import ROOT,await_ready,call

base=runpy.run_path(str(ROOT/'play-equipment.py'))

def expect(test,detail):
    if not test: raise RuntimeError(detail)

def state(label=None):
    return base['state'](label)

def labels(observation):
    return ' '.join(observation['labels']).casefold()

def arm_ids(observation):
    return {part['name']:part['id'] for part in observation['worn'] if part['type']=='Hand'}

def run():
    original_file,archive,_=base['fixture']()
    enter_game(archive,original_file['files'],base['ZONE'],'equipment-placement')
    original=state('01-continued')
    before=base['worn_by_blueprint'](original)
    expect(original['tick']==5980 and set(before)==base['WORN'],original)
    supplied=call('gear-details-supplied','02-supplied')
    ids={item['BlueprintName']:item['ID'] for item in supplied['spares']}
    expect(len(ids)==13 and all(key in ids for key in ('Greatsword','LongSword')),supplied)

    base['open_equipment']()
    keys('Space')
    row=base['choose_gear']('Greatsword')
    rendered=state('03-fourteen-available-rows')
    text=labels(rendered)
    expect(len(rendered['rightRowLanes'])==14 and '1-14 / 16 rows' in text
           and 'replaces ' not in text and 'full details' not in text,rendered)
    snap('01-fourteen-available-rows')

    keys('Enter')
    popup=state('04-automatic-placement')
    text=labels(popup)
    expect(popup['popup']['automatic'] and not popup['popup']['chooser']
           and [popup['popup'][k] for k in ('x','y')]==[640,400],popup)
    expect(all(term in text for term in ('place equipment','auto-equip','choose a slot','will unequip','dagger','buckler')),popup)
    expect({move['item'] for move in popup['popup']['planned']}=={before[k]['id'] for k in ('Dagger','Buckler')},popup)
    expect(arm_ids(popup)==arm_ids(original),popup)
    snap('02-centered-placement')
    keys('Escape')
    cancelled=state('05-cancelled')
    expect(cancelled['popup'] is None and arm_ids(cancelled)==arm_ids(original),cancelled)

    base['choose_gear']('LongSword')
    keys('Enter','DownArrow','Enter')
    manual=state('06-slot-picker')
    expect(manual['popup']['chooser'] and 'equip to body part' in labels(manual),manual)
    choices=[part['ID'] for part in manual['popup']['parts']]
    target=choices.index(before['Buckler']['partId'])
    current=manual['popup']['partCursor']
    if target!=current:
        keys(*(['DownArrow' if target>current else 'UpArrow']*abs(target-current)))
    snap('03-manual-slot-picker')
    keys('Enter')
    replacement=state('07-exact-manual-replacement')
    expect(replacement['confirm']['target']==before['Buckler']['partId']
           and [x['item'] for x in replacement['confirm']['replacements']]==[before['Buckler']['id']]
           and arm_ids(replacement)==arm_ids(original),replacement)
    snap('04-manual-replacement')
    keys('Enter')
    manual_result=state('08-manual-right-hand')
    expect(manual_result['popup'] is None and manual_result['confirm'] is None
           and arm_ids(manual_result)=={'left hand':before['Dagger']['id'],'right hand':ids['LongSword']},manual_result)

    base['choose_gear']('Greatsword')
    keys('Enter','Enter')
    automatic=state('09-two-handed-automatic-placement')
    expect(automatic['popup'] is None and automatic['confirm'] is None
           and set(arm_ids(automatic).values())=={ids['Greatsword']}
           and {before['Dagger']['id'],before['Buckler']['id'],ids['LongSword']}<={item['id'] for item in automatic['pack']},automatic)
    expect(all(observation['tick']==5980 for observation in (row,popup,cancelled,manual,replacement,manual_result,automatic)),automatic)
    snap('05-greatsword-equipped')
    original_file,archive,_=base['fixture']()
    print('Verified fourteen rows, automatic and manual placement, cancellation and exact custody.',flush=True)

def main():
    before=call('final-environment','environment-before')
    expect(not before['playing'] and not before['changing'] and before['saveRoot'] is None,before)
    ordinary=base['ordinary_quick_saves']()
    try:
        await_ready(lambda s: not s['compiling'] and not s['playing'] and s['root'] is None)
        run()
    finally:
        stop('cleanup')
        after=call('final-environment','environment-after')
        expect(before==after,(before,after))
        expect(ordinary==base['ordinary_quick_saves'](),'Ordinary saves changed')
        (ROOT/'preservation.json').write_text(json.dumps({'ordinary':len(ordinary),'changed':[]},indent=2)+'\n')

if __name__=='__main__':main()
