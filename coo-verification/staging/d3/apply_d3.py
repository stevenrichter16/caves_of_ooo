import json, shutil
N='/Users/steven/coo-verification/clone'; S='/private/tmp/claude-501/-Users-steven-caves-of-ooo/25f5aada-b900-417a-98cd-2a1d350c09e5/scratchpad/d3/src'
def patch(rel, old, new, count=1):
    p=f'{N}/{rel}'; s=open(p).read(); assert s.count(old)==count, (rel, s.count(old), old[:70]); open(p,'w').write(s.replace(old,new)); print('patched', rel)
for f in ('WaterskinPart.cs','WaterskinPart.cs.meta'): shutil.copy(f'{S}/{f}', f'{N}/Assets/Scripts/Gameplay/Items/{f}')
# per-item charges never stack (the grimoire rule, extended)
patch('Assets/Scripts/Gameplay/Items/StackerPart.cs', '''            if (ParentEntity.GetPart<GrimoireChargePart>() != null
                || other.GetPart<GrimoireChargePart>() != null)
                return false;''', '''            if (ParentEntity.GetPart<GrimoireChargePart>() != null
                || other.GetPart<GrimoireChargePart>() != null)
                return false;
            // D.3 (Docs/DAY-TO-DAY.md): a waterskin's drinks are per skin, like a grimoire's charges.
            if (ParentEntity.GetPart<WaterskinPart>() != null || other.GetPart<WaterskinPart>() != null)
                return false;''')
# the item (surgical splice before a stable anchor; parse-validated)
O='Assets/Resources/Content/Blueprints/Objects.json'
bp='''    {
      "Name": "Waterskin",
      "Inherits": "Item",
      "Parts": [
        { "Name": "Render", "Params": [
          { "Key": "DisplayName", "Value": "waterskin (3/3)" },
          { "Key": "RenderString", "Value": "!" },
          { "Key": "ColorString", "Value": "&b" },
          { "Key": "RenderLayer", "Value": "5" }
        ] },
        { "Name": "Physics", "Params": [
          { "Key": "Takeable", "Value": "true" }, { "Key": "Weight", "Value": "3" }
        ] },
        { "Name": "Commerce", "Params": [ { "Key": "Value", "Value": "12" } ] },
        { "Name": "Examinable", "Params": [
          { "Key": "Description", "Value": "A leather skin with a wooden stopper, good for three long drinks. Fill it at a well, a cistern or clean standing water; each drink pushes the Beating's parch back a step." }
        ] },
        { "Name": "Waterskin", "Params": [ { "Key": "Charges", "Value": "3" }, { "Key": "MaxCharges", "Value": "3" } ] }
      ],
      "Tags": [ { "Key": "Tier", "Value": "1" } ]
    },
'''
patch(O, '    {\n      "Name": "HelmwoodWaterPassage",', bp+'    {\n      "Name": "HelmwoodWaterPassage",')
json.load(open(f'{N}/{O}')); print('Waterskin spliced; JSON parses')
# stock rows
L='Assets/Resources/Content/Data/Loot/LootTables.json'; p=f'{N}/{L}'; s=open(p).read()
for table, ch in (('ProvisionerStock',100),('WellKeeperStock',100),('MorrowfastProvisionerStock',100),('MerchantStock',35)):
    key=f'      "Name": "{table}",\n'; assert s.count(key)==1, table; i=s.index(key); j=s.index('\n      ]\n    }', i)
    s=s[:j]+f',\n        {{\n          "Blueprint": "Waterskin",\n          "Chance": {ch}\n        }}'+s[j:]
open(p,'w').write(s); d=json.load(open(p)); by={t['Name']:t for t in d['Tables']}
assert all(any(e.get('Blueprint')=='Waterskin' for e in by[t]['Entries']) for t in ('ProvisionerStock','WellKeeperStock','MorrowfastProvisionerStock','MerchantStock')); print('stock rows added; JSON parses')
# the Salt-Vault Field Note says where the water is
F='Assets/Resources/Content/Data/Storylets/StillleafArchive.json'
patch(F, 'They are the only index that finds the keeper\'s file; the key should be filed beside it."', 'They are the only index that finds the keeper\'s file; the key should be filed beside it. The Salt-Vault stands in the Beating: carry water, or cross at dusk."')
json.load(open(f'{N}/{F}')); print('D.3 applied')
