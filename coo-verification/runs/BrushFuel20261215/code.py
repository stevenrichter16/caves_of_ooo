from pathlib import Path
r=Path(__file__).parent
tool,tests,world,route,destroy,fire=map(Path,(r/'owned').read_text().splitlines())
def change(p, *pairs):
 s=p.read_text()
 for old,new in pairs:
  assert old in s,(p,old)
  s=s.replace(old,new)
 p.write_text(s)
change(tool,
('static bool TimberCommand(string command) => command?.StartsWith(TimberKey + "|", StringComparison.Ordinal) == true;', '''const string BarrierKey = "CutBarrier";
        static bool WoodCommand(string command) => command?.StartsWith(TimberKey + "|", StringComparison.Ordinal) == true
            || command?.StartsWith(BarrierKey + "|", StringComparison.Ordinal) == true;'''),
('TimberCommand(', 'WoodCommand('),
('&& WoodStock && e.GetParameter<Cell>("WorldToolCell") == null)', '''&& WoodStock
                && (e.GetParameter<Cell>("WorldToolCell") is not Cell cell || cell.Objects.Any(Barrier)))'''),
('TimberChoices(actor, zone), true, packSource: this);','TimberChoices(actor, zone).Concat(BarrierChoices(actor, zone)), true, packSource: this);'),
('        // The guide and the pack', (r/'cut.txt').read_text()+'        // The guide and the pack'),
('                guide.How.Add(nearby ??', '''                var barrier = ready ? BarrierChoices(context.Viewer, context.Zone).FirstOrDefault() : null;
                if (barrier != null) guide.How.Add($"Choose \\"{barrier.Label}\\" here or press C toward the barrier.");
                else guide.How.Add("Cut back vine walls and hedges one chop at a time. They yield no timber.");
                if (nearby != null || barrier == null) guide.How.Add(nearby ??'''),
('else if (nearby == null) guide.WhyNot', 'else if (nearby == null && barrier == null) guide.WhyNot'))
change(route,('internal Entity Actor; internal Zone Zone; internal Cell Cell;', '''internal Entity Actor; internal Zone Zone; internal Cell Cell;
            internal Entity WorldTarget;
            internal Action Resolve;'''),
('if(packSource==null)row.AtCell','if(q.WorldTarget!=null)row.AtVisibleEntity(zone,q.WorldTarget);\n                else if(packSource==null)row.AtCell'),
('if(!q.Before() || !q.Apply(tx) || !q.After())return false;', '''if(!q.Before())return false;
            // Irreversible work such as structural damage runs with the claims
            // still held. A resisted attempt spends the action, a stale one never does.
            if(q.Resolve!=null)
            {
                tx.SealAction();
                q.Resolve();
                return true;
            }
            if(!q.Apply(tx) || !q.After())return false;'''))
change(world,('///   - Otherwise, the highest render-layer terrain entity','''///   - Otherwise, a disclosed solid terrain owner, then other terrain, by layer'''),
('if (topTerrain == null || RenderLayer(e) >= RenderLayer(topTerrain)) topTerrain = e;', 'if (PreferTerrain(e, topTerrain, cell)) topTerrain = e;'),
('        public static bool IsTerrain(Entity entity)', '''        // A high render layer of reeds must not hide the wall that stops you.
        // Only the candidate's own visible obstruction can change priority.
        static bool PreferTerrain(Entity candidate, Entity current, Cell cell)
        {
            if (current == null) return true;
            bool Blocks(Entity owner) => owner.GetPart<PhysicsPart>()?.Solid == true
                && WorldResourceActions.DisclosedGroundOccupant(owner, cell.ParentZone, cell);
            bool solid = Blocks(candidate);
            return solid != Blocks(current) ? solid : RenderLayer(candidate) >= RenderLayer(current);
        }

        public static bool IsTerrain(Entity entity)'''))
change(destroy,('public static DestroyVerdict Damage(Entity target, int amount, Entity source, Zone zone)\n', '''public static DestroyVerdict Damage(Entity target, int amount, Entity source, Zone zone)
            => ApplyStructuralDamage(target, amount, source, zone, narrateStrike: true);

        static DestroyVerdict ApplyStructuralDamage(Entity target, int amount, Entity source, Zone zone, bool narrateStrike)
'''),
('if (source != null && source.HasTag("Player"))\n                    MessageLog.Add($"You strike', 'if (narrateStrike && source != null && source.HasTag("Player"))\n                    MessageLog.Add($"You strike'),
('string wreckage = part != null ? part.WreckageBlueprint : null;', '''string wreckage = part != null ? part.WreckageBlueprint : null;
            // Plant walls inherit the stone Wall default, including in old saves.
            if (wreckage == "Rubble" && target.HasTag("Wall") && target.HasTag("Vegetation")
                && target.GetPart<MaterialPart>()?.MaterialID == "Plant") wreckage = null;'''),
('public static int RouteDamage(Entity target, Damage damage, Entity source, Zone zone)\n', '''public static int RouteDamage(Entity target, Damage damage, Entity source, Zone zone)
            => RouteDamage(target, damage, source, zone, narrateStrike: true);

        internal static int RouteDamage(Entity target, Damage damage, Entity source, Zone zone, bool narrateStrike)
'''),('var verdict = Damage(target, amount, source, zone);','var verdict = ApplyStructuralDamage(target, amount, source, zone, narrateStrike);'))
change(fire,('RouteDamage(target, fireDmg, IgnitionSource, zone);','RouteDamage(target, fireDmg, IgnitionSource, zone, narrateStrike: false);'))
