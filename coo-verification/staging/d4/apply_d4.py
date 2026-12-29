import json, shutil
N='/Users/steven/coo-verification/clone'; S='/private/tmp/claude-501/-Users-steven-caves-of-ooo/25f5aada-b900-417a-98cd-2a1d350c09e5/scratchpad/d4/src'
def patch(rel, old, new, count=1):
    p=f'{N}/{rel}'; s=open(p).read(); assert s.count(old)==count, (rel, s.count(old), old[:70]); open(p,'w').write(s.replace(old,new)); print('patched', rel)
for f in ('CookablePart.cs','CookablePart.cs.meta'): shutil.copy(f'{S}/{f}', f'{N}/Assets/Scripts/Gameplay/Items/{f}')
patch('Assets/Scripts/Presentation/Bootstrap/GameBootstrap.cs', '                LootDropSystem.Factory = _factory;\n', '                LootDropSystem.Factory = _factory;\n                CookablePart.Factory = _factory; // D.4: cooking at a fire makes the cooked item\n')
O='Assets/Resources/Content/Blueprints/Objects.json'
for raw, into in (('RawMeat','CookedMeat'),('Starapple','RoastedStarapple'),('Mushroom','RoastedMushroom')):
    a=f'      "Name": "{raw}",\n      "Inherits": "FoodItem",\n      "Parts": [\n'
    patch(O, a, a+f'        {{ "Name": "Cookable", "Params": [ {{ "Key": "Into", "Value": "{into}" }} ] }},\n')
bp='''    {
      "Name": "RoastedMushroom",
      "Inherits": "FoodItem",
      "Parts": [
        { "Name": "Render", "Params": [ { "Key": "DisplayName", "Value": "roasted mushroom" }, { "Key": "RenderString", "Value": "%" }, { "Key": "ColorString", "Value": "&w" }, { "Key": "RenderLayer", "Value": "5" } ] },
        { "Name": "Physics", "Params": [ { "Key": "Takeable", "Value": "true" }, { "Key": "Weight", "Value": "1" } ] },
        { "Name": "Food", "Params": [ { "Key": "Healing", "Value": "2d4" }, { "Key": "Cooking", "Value": "Meal" } ] },
        { "Name": "Commerce", "Params": [ { "Key": "Value", "Value": "5" } ] },
        { "Name": "Examinable", "Params": [ { "Key": "Description", "Value": "A mushroom cap roasted until the edges crisp. It smells better than it has any right to." } ] },
        { "Name": "Material", "Params": [ { "Key": "MaterialID", "Value": "Plant" }, { "Key": "Combustibility", "Value": "0.25" }, { "Key": "MaterialTagsRaw", "Value": "Organic,Food,Cooked" } ] },
        { "Name": "Thermal", "Params": [ { "Key": "FlameTemperature", "Value": "340" }, { "Key": "HeatCapacity", "Value": "1.0" } ] }
      ],
      "Tags": [ { "Key": "Tier", "Value": "1" } ]
    },
'''
patch(O, '    {\n      "Name": "HelmwoodWaterPassage",', bp+'    {\n      "Name": "HelmwoodWaterPassage",')
json.load(open(f'{N}/{O}')); print('D.4 applied; JSON parses')
