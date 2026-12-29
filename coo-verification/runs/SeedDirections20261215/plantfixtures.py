from pathlib import Path
d=Path('Assets/Tests/EditMode/Gameplay')
for name in ['FiftyWorldAdversarialTests','FiftyWorldFieldworkTests','FiftyWorldIntegrationTests','WorldToolFamilyRowsTests']:
 p=d/'World'/(name+'.cs'); s=p.read_text()
 if name=='WorldToolFamilyRowsTests':
  s=s.replace('a.Display.Contains("(11,10)")','a.Display.EndsWith(" east")')
  for a in ['Bed(11, 10); Bed(10, 10);','Bed(11, 10); Carry("CandyCarrotSeed");']:
   assert a in s;s=s.replace(a,'Zone.GetCell(11, 10).IsVisible = Zone.GetCell(11, 10).Explored = true;\n            '+a)
 else:
  lines=s.splitlines(True)
  s=''.join(('            Zone.GetCell(11, 10).IsVisible = Zone.GetCell(11, 10).Explored = true;\n' if 'Seed();' in t and 'Choice(seed, "PlantSeedAt|"' in t else '')+t for t in lines)
 p.write_text(s)
for name in ('CropPlantingTests','FarmingAuditFixTests'):
 p=d/'Farming'/(name+'.cs');s=p.read_text()
 i=s.index('            bool hasPlant = false;', s.index('public void Seed_OffersPlantAction()' if name=='CropPlantingTests' else 'public void Sm7a_CarriedSeed_InventoryUi_StillOffersPlantRow()'))
 j=s.index('\n        }',i)
 p.write_text(s[:i]+'''            var row = actions.Find(a => a.Name == "Plant");
            Assert.NotNull(row, "A carried seed still offers planting.");
            Assert.True(row.IsDisabled, "The empty test cell has no plantable ground.");
            StringAssert.Contains("hard", row.DisabledReason);''' + s[j:])
