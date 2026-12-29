from pathlib import Path
import sys
r=Path(sys.argv[1])
c,l,b,t,a,v,test=map(Path,(r/'owned').read_text().splitlines())
s=l.read_text()
i=s.index('        static bool Ready(');j=s.index('        static bool BoxBeside',i)
ready=s[i:j].replace('static bool Ready(', 'internal static bool ReadyToFeed(').replace('CampfireWorkActions.','')
s=s[:i]+s[j:]
s=s.replace('!Ready(', '!CampfireWorkActions.ReadyToFeed(').replace('=> Ready(', '=> CampfireWorkActions.ReadyToFeed(')
s=s.replace('InventoryPart pack)\n        {','InventoryPart pack, Entity selected)\n        {\n            if (selected != null) { yield return (selected, null); yield break; }').replace('Sources(actor, hearth, zone, pack)','Sources(actor, hearth, zone, pack, selected)').replace('Choices(Entity actor, CampfirePart fire, Zone zone)','Choices(Entity actor, CampfirePart fire, Zone zone, Entity selected = null, string destination = null)').replace('box == null ? "feed coals" :','box == null ? destination ?? "feed coals" :')
l.write_text(s)
s=c.read_text().replace('        internal static bool Hot(',ready+'        internal static bool Hot(').replace('        static string Gain(', '        internal static string Gain(')
i=s.index('    internal static class StoredTimberFeed')
if s[:i].splitlines()[-1].strip().startswith('//'): i=s.rindex('    ///',0,i)
s=s[:i]+(r/'pack.inc').read_text()+s[i:];c.write_text(s)
s=b.read_text().replace('Stand beside a cooking fire, press C on the fire and choose Fuel fire. Select this ingredient.', 'Select this ingredient near a cooking fire to feed it, or choose Fuel fire on the fire.')
i=s.index('        internal static void AddActions(')
s=s[:i]+'''        static (string command, string gainText, string hint) Quote(Zone zone, Cell at, CampfirePart fire, FuelPart fuel, Entity item, int tier)
        {
            float offered = tier * FuelPerTier, gain = Gain(fuel, tier);
            if (gain <= 0) return default;
            string command = Prefix + E(zone.ZoneID) + "|" + at.X + "|" + at.Y + "|" + E(fire.ParentEntity.ID) + "|" + E(item.ID)
                + "|" + Count(item) + "|" + E(item.GetPart<ReagentPart>().PropertiesRaw) + "|" + E(Key(fire, fuel));
            string hint = "Uses one ingredient. " + (offered > gain ? N(offered - gain) + " fuel lost." : "No fuel lost.")
                + CampfireWorkActions.FeedEffect(fire, fuel, fuel.FuelMass + gain);
            return (command, "+" + N(gain) + " fuel", hint);
        }

        internal static RouteWorkMenu.Entry PackChoice(Entity actor, CampfirePart fire, Zone zone, Entity item, string destination)
        {
            if (!Target(actor, fire, zone, out var fuel) || !Input(actor, item, zone, out int tier)) return null;
            var at = zone.GetEntityCell(actor);
            var quote = Quote(zone, at, fire, fuel, item, tier);
            if (quote.command == null) return null;
            return new RouteWorkMenu.Entry
            {
                Key = quote.command, Label = destination + " (1 item, " + quote.gainText + ")", Hint = quote.hint,
                Before = () => Input(actor, item, zone, out int current) && current == tier
                    && Quote(zone, at, fire, fuel, item, current).command == quote.command,
                // TryAct registers its own exact post-payment and fuel checks on the same transaction.
                Apply = tx => TryAct(actor, fire, zone, quote.command, tx),
                After = () => true
            };
        }

'''+s[i:]
i=s.index('                float offered = tier');j=s.index('                    \'\\0\', 18, false',i)
s=s[:i]+'''                var quote = Quote(zone, at, fire, fuel, item, tier);
                if (quote.command == null) continue;
                var row = actions.AddActionWithHint("FeedReagentFuel", "feed coals (1 " + InventoryPart.GetUnitDisplayName(item) + ", " + quote.gainText + ")", quote.command, quote.hint,
'''+s[j:]
s=s.replace('row.WorldMenuItemAside = "+" + N(gain) + " fuel";','row.WorldMenuItemAside = quote.gainText;')
b.write_text(s)
for f,part,gate in [(t,'PreparationRecipePart','ParentEntity?.BlueprintName == "SalvagedTimber"'),(a,'ReagentPart','PropertiesRaw?.IndexOf(BrewProperties.Combustible, System.StringComparison.OrdinalIgnoreCase) >= 0'),(v,'LiquidVesselPart','LiquidId == "oil"')]:
 s=f.read_text()
 if f==v:s=s.replace('|| CropWateringService.IsPackCommand(command)', '|| CropWateringService.IsPackCommand(command) || CarriedFireFuel.IsCommand(command)')
 else:
  i=s.index('\n',s.index('public sealed class '+part))
  s=s[:i]+', IInventoryActionReceiptOwner'+s[i:]
  i=s.index('        public override string Name')
  s=s[:i]+f'''        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<{part}>() == this
            && CarriedFireFuel.IsCommand(command);
'''+s[i:]
 marker='        public override bool HandleEvent(GameEvent e)\n        {'
 assert marker in s
 s=s.replace(marker,marker+'\n            if (('+gate+') && CarriedFireFuel.Handle(this, e)) return false;',1);f.write_text(s)
