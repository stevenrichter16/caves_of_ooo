
from earned_flow import *

fork("AtSill")
s=state("funding-sill-start")
assert s["drams"]==31 and s["hp"]==40
travel_map(32,9,"western-bank")
s=state("western-bank-arrival")
assert s["zone"]=="Overworld.2.6.0" and any(e["ID"]=="7187" for e in s["targets"])
clay=harvest("7187","earned-four-clay")
assert sum(e["count"] for e in clay["pack"] if e["BlueprintName"]=="FireClay")==4,clay
take("EarnedClay","last-fork")
travel_map(35,9,"regional-iron")
s=state("regional-iron-arrival")
assert s["zone"]=="Overworld.5.6.0"
vein=next(e for e in s["targets"] if e["BlueprintName"]=="ChoirIronVein" and (e["x"],e["y"])==(3,3))
iron=harvest(vein["ID"],"earned-two-iron")
assert sum(e["count"] for e in iron["pack"] if e["BlueprintName"]=="ChoirIronOre")==2,iron
take("EarnedMaterials","last-fork")
travel_map(36,9,"cinderhold")
town=state("cinderhold-with-earned-materials")
assert town["zone"]=="Overworld.6.6.0"
take("CinderholdEntry","last-fork")
print([(e["ID"],e["name"],e["x"],e["y"]) for e in town["targets"] if
      any(k in e["name"].lower() for k in ("elder","perret","weaponsmith"))],flush=True)
