from pathlib import Path
p=Path(__file__).parent
test,eq,fire,torch=map(Path,(p/'owned').read_text().splitlines())
s=eq.read_text()
s=s.replace('static bool TorchReady(Entity actor, Entity item)','internal static bool TorchReady(Entity actor, Entity item)')
s=s.replace('            switch (item.BlueprintName)\n            {\n                case "Torch": return TorchReady(actor,item) ? "TouchTorch" : null;', '''            if (item.HasPart<TorchLightPart>()) return TorchReady(actor, item) ? "TouchTorch" : null;
            switch (item.BlueprintName)
            {''')
i=s.index('        static void Add(InventoryActionList')
s=s[:i]+'''        // Both menus quote the same physical source, target layer and unrounded fuel.
        internal static string TorchCommand(Entity actor, Entity item, Zone zone, int x, int y, Entity target = null)
        {
            var origin = zone.GetEntityCell(actor);
            return "TouchTorch|" + Escape(zone.ZoneID) + "|" + N(origin.X) + "|" + N(origin.Y) + "|" + N(x) + "|" + N(y)
                + "|" + Escape(target?.ID) + "|" + Fingerprint(actor, item, target, "TouchTorch");
        }

'''+s[i:]
s=s.replace('string command = verb + "|" + Escape(zone.ZoneID)', 'string command = verb == "TouchTorch" ? TorchCommand(actor, item, zone, x, y, target) : verb + "|" + Escape(zone.ZoneID)')
s=s.replace('verb == "TouchTorch" ? "touch lit torch"', 'verb == "TouchTorch" ? (target == null ? "light the surface" : "set ablaze")')
s=s.replace('if (verb == "TouchTorch" && target != null)\n            {\n                row.InGroup(ToolGroups.Ignite);\n                row.WorldMenuItemAside = target.GetDisplayName() + " · 1 fuel";\n                row.Display += " (1 fuel, " + N(item.GetPart<FuelPart>().FuelMass) + " left)";\n                MaterialFieldActions.DescribeOpenFire(row, target, "1 torch fuel");','''if (verb == "TouchTorch")
            {
                string left = item.GetPart<FuelPart>().FuelMass.ToString("0.##", CultureInfo.InvariantCulture);
                string direction = SoundingRodPart.Bearing(x - origin.X, y - origin.Y);
                row.Display = (target == null ? "light the surface" : "set " + target.GetDisplayName() + " ablaze")
                    + " " + direction + " (1 fuel, " + left + " left)";
                row.Hint = target == null ? FireStarting.SurfaceHint + FireStarting.Warning(zone, zone.GetCell(x, y))
                    : "Lights the object itself. Fire can spread.";
                if (target != null)
                {
                    row.InGroup(ToolGroups.Ignite);
                    row.WorldMenuItemAside = target.GetDisplayName() + " · 1 fuel";
                    MaterialFieldActions.DescribeOpenFire(row, target, "1 fuel");
                }''')
s=s.replace('var fuel = item.GetPart<FuelPart>(); float before = fuel.FuelMass;', '''if (!tx.TryClaimAction(actor)) return Reject(actor,item,command,"in-progress");
                var fuel = item.GetPart<FuelPart>(); float before = fuel.FuelMass;''')
s=s.replace('tx.Do(() => fuel.FuelMass -= 1, () => fuel.FuelMass += 1);','tx.Do(() => fuel.FuelMass = before - 1, () => fuel.FuelMass = before);')
s=s.replace('if (verb != "FanGas") MessageLog.Add(Feedback(verb));','''if (verb != "FanGas") MessageLog.Add(verb == "TouchTorch" && target == null
                    ? "You light the surface. Fire can spread." : Feedback(verb));''')
s=s.replace('You spend torch fuel to kindle the existing material. Fire can spread.', 'You spend 1 fuel to light it. Fire can spread.')
s=s.replace('            var cell=zone.GetCell(x,y);\n            if(cell==null||!cell.IsVisible||!cell.IsPassable()', '''            if (verb == "TouchTorch") return FireStarting.Ignitable(actor, zone, x, y);
            var cell=zone.GetCell(x,y);
            if(cell==null||!cell.IsVisible||!cell.IsPassable()''')
s=s.replace('            if(verb=="TouchTorch")return MaterialFieldActions.CanKindleTile(zone,x,y);\n','')
s=s.replace('verb=="TouchTorch"?N(item.GetPart<FuelPart>().FuelMass)','verb=="TouchTorch"?Escape(item.ID)+":"+N(item.GetPart<FuelPart>().FuelMass)')
eq.write_text(s)
s=fire.read_text().replace('internal const string TorchCellPrefix = "TorchLightCell|";','internal const string SurfaceHint = "Lights the coating. Expect embers and smoke. Fire can spread.";')
s=s.replace('static string Warning(Zone zone, Cell cell)','internal static string Warning(Zone zone, Cell cell)')
s=s.replace('if (UsableTorch(actor, item))\n                {\n                    command = CellCommand(TorchCellPrefix, zone, origin, cell.X, cell.Y, item);\n                    aside = "Ground coating";\n                }','''if (EquipmentUtilityActions.TorchReady(actor, item))
                {
                    command = EquipmentUtilityActions.TorchCommand(actor, item, zone, cell.X, cell.Y);
                    aside = "Ground coating · 1 fuel";
                }''')
s=s.replace('rows.Add(new InventoryAction("LightCell", "light the surface with " + IgnitionSources.Label(item) + warning, command,', '''string cost = item.HasPart<TorchLightPart>() ? " · 1 fuel" : "";
                rows.Add(new InventoryAction("LightCell", "light the surface with " + IgnitionSources.Label(item) + cost + warning, command,''')
s=s.replace('Via = item, Group = ToolGroups.Ignite, WorldMenuItemAside = aside','Via = item, Group = ToolGroups.Ignite, WorldMenuItemAside = aside, Hint = SurfaceHint')
fire.write_text(s)
s=torch.read_text()
i=s.index('                if (command != null && command.StartsWith(FireStarting.TorchCellPrefix')
j=s.index('                if (IsLightCommand(command)',i)
s=s[:i]+s[j:]
i=s.index('        /// <summary>Touches this accessible burning torch')
j=s.index('        private void Extinguish',i)
torch.write_text(s[:i]+s[j:])
