import json,subprocess
from pathlib import Path
def replace(filename,old,new):
 p=Path(filename);src=p.read_text();assert src.count(old)==1,(filename,old);p.write_text(src.replace(old,new))
def part(name,**kw):return dict(Name=name,Params=[dict(Key=k,Value=v) for k,v in kw.items()])
item=dict(Name='DriedPeatBrick',Inherits='ReagentItem',Parts=[
 part('Render',DisplayName='dried peat brick',RenderString='=',ColorString='&w'),
 part('Reagent',PropertiesRaw='combustible:2',FlavorText='Dry peat crumbles into a combustible brewing ingredient.'),
 part('Material',MaterialID='Peat',MaterialTagsRaw='Organic,Fuel'),
 part('Commerce',Value='2'),
 part('Examinable',Description='Feeds a campfire for up to 10 fuel. Light the fire separately. The cutter’s spade marks still show along one edge.')],Stats=[],Tags=[])
old='    {\n      "Name": "FireClay",'
replace('Assets/Resources/Content/Blueprints/Objects.json',old,'\n'.join('    '+s for s in json.dumps(item,ensure_ascii=False,indent=2).splitlines())+',\n'+old)
p='Assets/Resources/Content/Data/PlaceConditions.json'
for condition,number,remarks,line in [('EastCutCleared',2,"The east cut's being worked. Smell the racks.","Spades in the east cut again. The peat-cutters have dry bricks to sell."),('PestContract',1,"The Concord's pest man takes a share of every rack now.","The Concord takes its share. The peat-cutters still have a little dry fuel to sell.")]:
 old='        "'+remarks+'"\n      ]'
 new='        "'+line+'"\n      ],\n      "Stock": [\n        {\n          "Owner": "PeatCutter",\n          "Blueprint": "DriedPeatBrick",\n          "Count": '+str(number)+'\n        }\n      ]'
 replace(p,old,new)
p='Assets/Resources/Content/Data/Concerns/Sumphold.json'
replace(p,"Spades in the east cut again. The racks'll be full by the end of the week.","Spades in the east cut again. The racks'll be full by the end of the week. Once you're back in town, ask a cutter to trade. We can spare some dry peat from the west bank now.")
p='ArtSource/Live16x24/item-icons/make_inventory_item_icons.py'
replace(p,'    "clay": pixels(','''    "peat_brick": pixels(".....ooooooo", "...ooHHHAaaao", ".ooAAAAaaaaoo", "oaaaaaaaaoPpo",
                         "oPHAAAaaaotpo", "opaPpAAAaoppo", "otappaaaaopo", "oopaaaaaaoo", "..ooooooo"),
    "clay": pixels(''')
replace(p,'    "PreparedLiningClay": "clay",','    "DriedPeatBrick": "peat_brick", "PreparedLiningClay": "clay",')
p='Assets/Scripts/Presentation/Rendering/FlatPixelHarvestProductsCatalog.cs'
replace(p,'                case "FireClay": case "SalvagedTimber":','                case "DriedPeatBrick": case "FireClay": case "SalvagedTimber":')
replace(p,'                case "FireClay": group = _items; frame = 9; break;','                case "DriedPeatBrick":\n                case "FireClay": group = _items; frame = 9; break;')
subprocess.run(['python3','ArtSource/Live16x24/item-icons/make_inventory_item_icons.py'],check=True)
