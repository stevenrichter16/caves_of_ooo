from pathlib import Path
def replace(file,*changes):
 p=Path('Assets/'+file+'.cs');s=p.read_text()
 for a,b in changes:
  assert s.count(a)==1,(p,a,s.count(a));s=s.replace(a,b)
 p.write_text(s)
g='Scripts/Gameplay/'
replace(g+'Effects/Concrete/WetEffect',('        public float Moisture;','''        public float Moisture;

        internal const float IgnitionLimit = .35f;
        internal const float ShockLimit = .20f;
        internal bool SuppressesIgnition => Moisture > IgnitionLimit;
        internal bool AmplifiesShock => Moisture > ShockLimit;'''))
replace(g+'Effects/Concrete/ElectrifiedEffect',('bool moist = wet != null && wet.Moisture > 0.2f;', 'bool moist = wet?.AmplifiesShock == true;'))
replace(g+'Skills/PyroIgnition',('internal const float MoistureSuppressionThreshold = 0.35f;', 'internal const float MoistureSuppressionThreshold = WetEffect.IgnitionLimit;'))
replace(g+'Materials/ThermalPart',('if (wet != null && wet.Moisture > 0.35f)','if (wet?.SuppressesIgnition == true)'))
replace(g+'Effects/EffectDescriber',('''                case WetEffect w:
                    return "Soaked - " + (w.Moisture * 100f).ToString("0")
                        + "% drenched (douses flame, conducts shock).";''','''                case WetEffect w:
                {
                    // A rounded reading must not put the item on the wrong side of a cutoff.
                    string percent = (w.Moisture * 100f).ToString("0");
                    if ((percent == "35" && w.SuppressesIgnition) || (percent == "20" && w.AmplifiesShock))
                        percent = "over " + percent;
                    string text = (w.SuppressesIgnition ? "Soaked" : "Damp") + " - " + percent + "% moisture.";
                    if (w.Owner?.HasPart<TorchLightPart>() == true)
                    {
                        if (w.SuppressesIgnition) text += " Dry to 35% or less to light.";
                        else if (w.Owner.HasEffect<FrozenEffect>()) text += " Thaw before lighting.";
                        else if (w.Owner.GetPart<LightSourcePart>()?.Enabled != true) text += " Dry enough to light.";
                    }
                    else if (w.SuppressesIgnition) text += " Resists ignition from heat.";
                    if (w.AmplifiesShock) text += " Stronger shocks.";
                    return text;
                }'''))
replace(g+'Items/FlintStrikerPart',('const float WetLimit = 0.35f;','const float WetLimit = WetEffect.IgnitionLimit;'),('''            tx.Do(() => Strikes = before - 1, () => Strikes = before);''','''            tx.Do(() => Strikes = before - 1, () => { if (Strikes == before - 1) Strikes = before; });
            tx.BeforeCommit(() => owner.GetPart<FlintStrikerPart>() == this && ParentEntity == owner
                && Strikes == before - 1 && WorldResourceActions.Carried(actor, owner, false) && Dry(owner));'''))
p=Path('Assets/Scripts/Gameplay/Items/TorchLightPart.cs')
s=p.read_text().replace('!(ParentEntity.GetEffect<WetEffect>()?.Moisture > 0.35f)','ParentEntity.GetEffect<WetEffect>()?.SuppressesIgnition != true')
a=s.index('                bool lit = ParentEntity.GetPart<LightSourcePart>()');b=s.index('            }\n            if (e.ID == "InventoryAction")',a)
s=s[:a]+'''                AddFlameAction(actor, e.GetParameter<InventoryActionList>("Actions"));
'''+s[b:]
a=s.index('        private bool TryAct(')
s=s[:a]+'''        private void AddFlameAction(Entity actor, InventoryActionList actions)
        {
            var zone = actor?.SpatialZone;
            if (actions == null || zone == null) return;
            bool lit = ParentEntity.GetPart<LightSourcePart>()?.Enabled == true;
            if (!CanTend(actor, zone, true)) return;
            string name = InventoryPart.GetUnitDisplayName(ParentEntity);
            if (lit)
            {
                actions.AddAction("Extinguish", "extinguish " + name, ExtinguishCommand, 'l', 15);
                return;
            }

            string label = "light " + name;
            if (!CanReach(actor, zone))
            {
                actions.AddDisabled("Light", label, "hold_light", "Hold it or place it on the ground beside you to light it.", 'l', 15);
                return;
            }
            var (code, reason) = LightingRefusal(actor, zone, out var source);
            if (code == "no_fire" && actions.Actions.Any(a => !a.IsDisabled
                && (a.Name == "KindleFuel" || a.Name == "LightTorchAtWick"))) return;
            if (source?.SpatialZone == zone) label += " at nearby fire";
            else if (source != null) label += " with " + IgnitionSources.Label(source);
            var row = reason == null ? actions.AddAction("Light", label, LightCommand, 'l', 15)
                : actions.AddDisabled("Light", label, code, reason, 'l', 15);
            // Fire-side entry points belong only to a held target and a visible flame.
            if (ParentEntity.SpatialZone == null)
                foreach (var fire in IgnitionSources.GroundFiresBeside(actor, zone, ParentEntity))
                    row.AtEntity(zone, fire);
        }

        private (string code, string reason) LightingRefusal(Entity actor, Zone zone, out Entity source)
        {
            source = null;
            var fuel = ParentEntity.GetPart<FuelPart>();
            var thermal = ParentEntity.GetPart<ThermalPart>();
            if (thermal == null || fuel == null || ParentEntity.GetPart<LightSourcePart>() == null)
                return ("invalid_torch", "This light cannot be used.");
            if (!UsableFuel(fuel) || !Finite(LightTemperature) || LightTemperature < thermal.FlameTemperature)
                return ("no_fuel", "No usable fuel. Refuel it before lighting.");
            if (ParentEntity.HasEffect<FrozenEffect>()) return ("frozen", "Let it thaw before lighting.");
            var wet = ParentEntity.GetEffect<WetEffect>();
            if (wet != null && (!Finite(wet.Moisture) || wet.SuppressesIgnition))
                return ("wet", "Too wet. Dry it to 35% moisture or less.");
            source = FindFire(actor, zone);
            if (source == null)
                return ("no_fire", "Stand beside a burning fire or bring a lit torch or flint striker." + FlintStrikerPart.WornHint(actor));
            return (null, null);
        }

'''+s[a:]
a=s.index('                if (!UsableFuel(fuel) || !Finite(LightTemperature)');b=s.index('            }\n            bool own = transaction == null;',a)
s=s[:a]+'''                var (code, reason) = LightingRefusal(actor, zone, out source);
                if (reason != null) return Reject(actor, code, reason);
'''+s[b:]
s=s.replace('''                if (extinguishing) transaction.BeforeCommit(() => CanTend(actor, zone, true));''','''                if (extinguishing) transaction.BeforeCommit(() => CanTend(actor, zone, true));
                else
                {
                    var target = ParentEntity;
                    var cell = zone.GetEntityCell(target);
                    var origin = zone.GetEntityCell(actor);
                    transaction.BeforeCommit(() => ParentEntity == target && CanReach(actor, zone)
                        && zone.GetEntityCell(target) == cell && zone.GetEntityCell(actor) == origin
                        && target.GetPart<FuelPart>() == fuel && target.GetPart<ThermalPart>() == thermal
                        && target.GetPart<LightSourcePart>() == light && ControlledFlameActive);
                }''')
p.write_text(s)
replace('Tests/EditMode/Gameplay/Items/DensityTorchLight',('''Assert.True(Act("ExtinguishTorch"));Assert.True(InventorySystem.GetActions(actor,torch).Any(a=>a.Command=="LightTorch"));''','''Assert.True(Act("ExtinguishTorch"));Assert.True(InventorySystem.GetActions(actor,torch).Single(a=>a.Name=="Light").IsDisabled);Fire();Assert.True(InventorySystem.GetActions(actor,torch).Any(a=>a.Command=="LightTorch"));'''))
replace('Tests/EditMode/Gameplay/Items/MachineTorchReadout',('''            Assert.AreEqual("light " + name + " at nearby fire", WorldInteractionSystem.GatherActions(item, actor)
                .Single(row => row.Command == "LightTorch").Display);''','''            Assert.That(WorldInteractionSystem.GatherActions(item, actor)
                .Single(row => row.Command == "LightTorch").Display, Does.StartWith("light " + name + " with torch"));'''))
