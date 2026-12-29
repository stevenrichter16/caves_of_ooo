from pathlib import Path
d=Path(__file__).parent
tests,keys,projectile,ember,draw,line,cell,hot,ledger,classic,sidebar,renderer,inp,pad,snapshot,throw=map(Path,(d/'owned').read_text().splitlines())
s=cell.read_text();start=s.index('        internal static bool IsVisibleOccupant(');end=s.index('        internal bool IsSolid(',start)
cell.write_text(s[:start]+'''        // The caller has established occupancy. A visible footprint edge can
        // be in sight even when the entity's anchor is around a corner.
        internal bool ShowsOccupant(Entity entity) =>
            IsVisible && Explored && entity?.GetPart<RenderPart>()?.Visible == true;

'''+s[end:].replace('IsVisibleOccupant(', 'ShowsOccupant('))
line.write_text(line.read_text().replace('!Cell.IsVisibleOccupant(e)','!cell.ShowsOccupant(e)'))
s=throw.read_text();start=s.index('        public static bool IsKnownOwner(');end=s.index('        public static ThrowIntent ResolveIntent',start)
throw.write_text(s[:start]+'''        public static bool IsKnownOwner(Cell cell, Entity entity) =>
            cell?.ShowsOccupant(entity) == true && cell.Occupants.Contains(entity);

'''+s[end:])
s=tests.read_text()
start=s.index('        [Test]\n        public void FirstContact_DoesNot')
tests.write_text(s[:start]+'''        [Test]
        public void FirstContact_EightDirectionsFitWithoutHidingCostOrLaterTargets()
        {
            var zone = new Zone("Z");
            var caster = Caster(zone, 5, 5);
            var skill = Learn<Galvanism_ArcBolt>(caster);
            var bolt = caster.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID);
            Reveal(zone);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0)
                        MarlbackScrabbler(zone, 5 + dx, 5 + dy).AddPart(
                            new RenderPart { DisplayName = "especially long creature name" });
            var text = ReadAim(caster, zone, bolt);
            StringAssert.Contains("Misses cost a turn", text);
            foreach (var side in new[] { "N", "NE", "E", "SE", "S", "SW", "W", "NW" })
                StringAssert.Contains("\\n" + side + " 1  especially", text);
            Assert.AreEqual(0, bolt.CooldownRemaining);
        }

'''+s[start:])
f=d/'final-filter';f.write_text(f.read_text().rstrip()[:-1]+'|ThrowTrajectoryTests|ThrowingRulesTests|WorldCursorTests|ThrowPreviewTests)')
