import json
N='/Users/steven/coo-verification/clone'
F=f'{N}/Assets/Resources/Content/Data/Loot/LootTables.json'
s=open(F).read(); before=json.load(open(F)); names_before={t['Name'] for t in before['Tables']}
POOLS={
 'FindWeaponT1':[('Dagger',30),('ShortSword',25),('Hatchet',20),('Spear',15),('Cudgel',10)],
 'FindWeaponT2':[('LongSword',20),('Mace',20),('Battleaxe',15),('VenomDagger',12),('AcidicDagger',12),('Warhammer',11),('GlassblownStiletto',10)],
 'FindWeaponT3':[('Greatsword',18),('Claymore',16),('Warhammer',14),('FlamingSword',12),('IceSword',12),('EmberSpear',10),('CryoLance',9),('ThunderHammer',9)],
 'FindArmorT1':[('LeatherCap',25),('LeatherBoots',20),('LeatherGloves',20),('Cloak',15),('Buckler',10),('LeatherArmor',10)],
 'FindArmorT2':[('LeatherArmor',25),('IronHelmet',20),('ChainMail',15),('Buckler',15),('IronshodBoots',12),('Cloak',8),('WardedCloak',5)],
 'FindArmorT3':[('ChainMail',25),('IronHelmet',15),('IronBuckler',15),('IronshodBoots',15),('WardedCloak',15),('PlateArmor',15)],
 'FindOffenseT1':[('FireTonic',25),('FrostTonic',25),('PoisonTonic',20),('PoisonGasGrenade',15),('StunGasGrenade',15)],
 'FindOffenseT2':[('FireTonic',15),('FrostTonic',15),('AcidTonic',15),('LightningTonic',15),('PoisonGasGrenade',15),('StunGasGrenade',15),('SleepGasGrenade',10)],
 'FindOffenseT3':[('AcidTonic',15),('LightningTonic',15),('BleedTonic',10),('PoisonGasGrenade',20),('StunGasGrenade',20),('SleepGasGrenade',20)],
}
ROWS={  # table: [(pool stem, chance)]
 'CrateT1':[('FindWeaponT1',25),('FindArmorT1',20),('FindOffenseT1',20)], 'CrateT2':[('FindWeaponT2',30),('FindArmorT2',25),('FindOffenseT2',25)], 'CrateT3':[('FindWeaponT3',35),('FindArmorT3',30),('FindOffenseT3',30)],
 'UrnT1':[('FindWeaponT1',15),('FindArmorT1',10)], 'UrnT2':[('FindWeaponT2',20),('FindArmorT2',15)], 'UrnT3':[('FindWeaponT3',25),('FindArmorT3',20)],
 'BoneCacheT1':[('FindWeaponT1',25),('FindArmorT1',20)], 'BoneCacheT2':[('FindWeaponT2',30),('FindArmorT2',25)], 'BoneCacheT3':[('FindWeaponT3',35),('FindArmorT3',30)],
 'StrongBoxT1':[('FindWeaponT1',20),('FindArmorT1',25),('FindOffenseT1',20)], 'StrongBoxT2':[('FindWeaponT2',25),('FindArmorT2',30),('FindOffenseT2',25)], 'StrongBoxT3':[('FindWeaponT3',30),('FindArmorT3',35),('FindOffenseT3',30)],
 'ReliquaryT1':[('FindWeaponT1',15),('FindArmorT1',15),('FindOffenseT1',10)], 'ReliquaryT2':[('FindWeaponT2',20),('FindArmorT2',20),('FindOffenseT2',15)], 'ReliquaryT3':[('FindWeaponT3',25),('FindArmorT3',25),('FindOffenseT3',20)],
 'AlchemyShelfT1':[('FindOffenseT1',30)], 'AlchemyShelfT2':[('FindOffenseT2',35)], 'AlchemyShelfT3':[('FindOffenseT3',40)],
 'DeathHumanoidT1':[('FindOffenseT1',20)], 'DeathHumanoidT2':[('FindOffenseT2',25)], 'DeathHumanoidT3':[('FindOffenseT3',30)],
}
for table, rows in ROWS.items():
    key=f'      "Name": "{table}",\n'; assert s.count(key)==1, table
    i=s.index(key); end='\n      ]\n    }'; j=s.index(end, i)
    add=''.join(f',\n        {{\n          "TableRef": "{ref}",\n          "Chance": {ch}\n        }}' for ref,ch in rows)
    s=s[:j]+add+s[j:]
tail='\n  ]\n}'; assert s.rstrip().endswith(tail.strip()) and s.rstrip()[-len(tail):]==tail, 'file tail'
k=s.rstrip().rfind(tail)
new=''
for name, entries in POOLS.items():
    assert name not in names_before, name
    ents=',\n'.join(f'        {{\n          "Blueprint": "{bp}",\n          "Weight": {w}\n        }}' for bp,w in entries)
    new+=f',\n    {{\n      "Name": "{name}",\n      "PickOne": true,\n      "MinPicks": 1,\n      "MaxPicks": 1,\n      "Entries": [\n{ents}\n      ]\n    }}'
s=s[:k]+new+s[k:]
open(F,'w').write(s)
after=json.load(open(F)); by={t['Name']:t for t in after['Tables']}
assert len(after['Tables'])==len(before['Tables'])+len(POOLS)
for table, rows in ROWS.items():
    refs=[(e.get('TableRef'),e.get('Chance')) for e in by[table]['Entries'] if e.get('TableRef','').startswith('Find')]
    assert refs==rows, (table, refs)
print(f'L.2 applied: {len(POOLS)} pools, {sum(len(r) for r in ROWS.values())} rows across {len(ROWS)} tables; JSON parses')
