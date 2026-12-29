from pathlib import Path
import sys
r=Path(sys.argv[1])
c,l,b,t,a,v,test=map(Path,(r/'owned').read_text().splitlines())
for f,part,gate in [(t,'PreparationRecipePart','ParentEntity?.BlueprintName == "SalvagedTimber"'),(a,'ReagentPart','PropertiesRaw?.IndexOf(BrewProperties.Combustible, System.StringComparison.OrdinalIgnoreCase) >= 0'),(v,'LiquidVesselPart','LiquidId == "oil"')]:
 if f==t:continue
 s=f.read_text()
 if f==v:s=s.replace('|| CropWateringService.IsPackCommand(command)', '|| CropWateringService.IsPackCommand(command) || CarriedFireFuel.IsCommand(command)')
 else:
  i=s.index('\n',s.index('class '+part))
  s=s[:i]+', IInventoryActionReceiptOwner'+s[i:]
  i=s.index('        public override string Name')
  s=s[:i]+f'''        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<{part}>() == this
            && CarriedFireFuel.IsCommand(command);
'''+s[i:]
 marker='        public override bool HandleEvent(GameEvent e)\n        {'
 assert marker in s
 s=s.replace(marker,marker+'\n            if (('+gate+') && CarriedFireFuel.Handle(this, e)) return false;',1);f.write_text(s)
