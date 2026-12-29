from pathlib import Path
d=Path(__file__).parent
test,wood,yard=map(Path,(d/'owned').read_text().splitlines())
for p in (wood,yard):
 assert p.read_bytes()==(d/'before'/p).read_bytes()
def change(p, pairs):
 s=p.read_text()
 for old,new in pairs:
  assert s.count(old)==1,old
  s=s.replace(old,new)
 p.write_text(s)
change(wood,[
('        private bool ReachableTimber(Entity actor, Zone zone)', '''        // Generation and cutting must agree about the physical source and its yield.
        // Temporary claims, reach and carried tools are checked at the time of use.
        internal static bool HasStandardLooseTimberYield(Entity owner) => LooseTimberSource(owner)
            && owner.GetPart<HarvestablePart>() is HarvestablePart stock
            && stock.ParentEntity == owner && stock.GetType() == typeof(HarvestablePart)
            && stock.NeedsHatchet && stock.YieldMin == 2 && stock.YieldMax == 2 && stock.YieldChance == 100
            && owner.Parts.Count(p => p is HarvestablePart) == 1;

        private bool ReachableTimber(Entity actor, Zone zone)'''),
('''                if (!LooseTimberSource(source) || !NeedsHatchet || YieldMin != 2 || YieldMax != 2 || YieldChance != 100
                    || GetType() != typeof(HarvestablePart) || source.GetPart<HarvestablePart>() != this
                    || source.Parts.Count(p => p is HarvestablePart) != 1)''','''                if (source.GetPart<HarvestablePart>() != this || !HasStandardLooseTimberYield(source))''')])
change(yard,[
('''A fallen roof beam blocks the dispatch yard's service opening. There is room outside to haul it back, turn aside, and release it clear of the entrance. A heavy load slows its hauler; the supply cache remains inside.''','''A fallen beam blocks the service opening. Haul it back, step aside and let go to clear a path to the cache. Or cut it up with a hatchet for 2 timber.'''),
('''&&handling.Weight==60&&handling.MinLiftStrength==0&&!handling.Carryable&&!e.HasPart<HarvestablePart>()&&!e.HasPart<DestructiblePart>();''','''&&handling.Weight==60&&handling.MinLiftStrength==0&&!handling.Carryable&&!e.HasPart<DestructiblePart>()
    &&HarvestablePart.HasStandardLooseTimberYield(e)&&!e.GetPart<HarvestablePart>().Harvested;''')])
