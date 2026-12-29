from pathlib import Path
import difflib,subprocess
r=Path(__file__).parent
p=Path('Assets/Scripts/Gameplay/Items/CookingService.cs')
old=subprocess.check_output(['git','show','HEAD:'+str(p)]).decode()
work=p.read_text()
(r/'foreign-before.cs').write_text(work)
def change(s,a,b):
 assert s.count(a)==1,a
 return s.replace(a,b)
def edit(s):
 s=change(s,'selected || source.Improvised || exact','selected || source.RequiresBoundSource || exact')
 start=s.index('            foreach (var entity in zone.GetReadOnlyEntitiesWithPart<CampfirePart>())',s.index('public static List<Entity> StationsBeside'))
 end=s.index('            foreach (var source in ImprovisedBeside',start)
 s=s[:start]+'            foreach (var source in AuthoredBeside(actor, zone)) found.Add(source.Owner);\n'+s[end:]
 at=s.index('            foreach (var fire in contact.Occupants)')
 end=s.index('            if (allowImprovised)',at)
 s=s[:at]+'''            foreach (var fire in contact.Occupants)
            {
                if ((!fire.HasPart<CampfirePart>() && !fire.HasPart<OvenSitePart>())
                    || !WorldResourceActions.DisclosedGroundOccupant(fire, zone, contact)) continue;
                var source = new StationProof(fire, zone);
                if (!source.Improvised && source.Current(actor, zone)) yield return fire;
            }
        }

        private static IEnumerable<StationProof> AuthoredBeside(Entity actor, Zone zone)
        {
            foreach (var entity in zone.GetReadOnlyEntitiesWithPart<CampfirePart>())
            {
                var source = new StationProof(entity, zone);
                if (source.Current(actor, zone)) yield return source;
            }
            foreach (var entity in zone.GetReadOnlyEntitiesWithPart<OvenSitePart>())
            {
                if (entity.HasPart<CampfirePart>()) continue;
                var source = new StationProof(entity, zone);
                if (!source.Improvised && source.Current(actor, zone)) yield return source;
            }
        }

        private static StationProof FindStation(Entity actor, Zone zone, bool allowImprovised)
        {
            if (actor == null || zone?.GetEntityCell(actor) == null) return null;
            foreach (var source in AuthoredBeside(actor, zone)) return source;
'''+s[end:]
 s=change(s,'                        if (source.Current(actor, zone)) yield return source;', '                        if (source.Improvised && source.Current(actor, zone)) yield return source;')
 s=change(s,'            readonly CampfirePart campfire;','            readonly CampfirePart campfire;\n            readonly OvenSitePart oven;\n            readonly RepairableSiteState workingSite;')
 s=change(s,'            internal bool Improvised => campfire == null;', '''            internal bool Improvised => campfire == null && workingSite == null;
            internal bool RequiresBoundSource => campfire == null;''')
 s=change(s,'                finite = campfire', '''                if (campfire == null)
                {
                    oven = owner.GetPart<OvenSitePart>();
                    workingSite = oven?.WorkingSite(zone);
                }
                finite = campfire''')
 s=change(s,'                if (Improvised) return BurningSceneryCurrent', '''                if (workingSite != null) return ReferenceEquals(workingSite, oven.WorkingSite(zone)) && DisclosedTo(actor, zone);
                if (Improvised) return BurningSceneryCurrent''')
 s=change(s,'''                if (Improvised) return true;
                if (!WorldResourceActions.ActorCurrent''','''                return RequiresBoundSource || DisclosedTo(actor, zone);
            }

            private bool DisclosedTo(Entity actor, Zone zone)
            {
                if (!WorldResourceActions.ActorCurrent''')
 return s
candidate=edit(old)
(r/'CookingService.cs').write_text(candidate)
(r/'owned-cooking.patch').write_text(''.join(difflib.unified_diff(old.splitlines(keepends=True),candidate.splitlines(keepends=True),fromfile='a/'+str(p),tofile='b/'+str(p))))
p.write_text(edit(work))
q=Path('Assets/Scripts/Gameplay/Settlements/OvenSitePart.cs')
s=change(q.read_text(),'public class OvenSitePart : Part','public class OvenSitePart : Part, IDescribeState')
s=change(s,'        private int _renderFrameCounter;', '''        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 30;

        private RepairableSiteState InstalledSite(Zone zone)
        {
            var owner = ParentEntity;
            if (zone == null || SettlementId != zone.ZoneID || SiteId != SettlementSiteDefinitions.VillageOvenSiteId
                || owner?.GetPart<OvenSitePart>() != this || owner.GetPart<PhysicsPart>()?.Takeable != false
                || owner.GetProperty("SettlementId") != SettlementId || owner.GetProperty("SettlementSiteId") != SiteId
                || !WorldResourceActions.Ground(owner, zone)) return null;
            var site = PlaceConditionLightPart.SettlementAt(zone)?.ExistingSettlement(SettlementId)?.GetSite(SiteId);
            return site?.SiteType == RepairableSiteType.HeatStone ? site : null;
        }

        private static bool HeatsFood(RepairStage stage)
            => stage == RepairStage.TemporarilyPurified || stage == RepairStage.StableRepair
                || stage == RepairStage.ImprovedWithCaretaker;

        internal RepairableSiteState WorkingSite(Zone zone)
        {
            var site = InstalledSite(zone);
            return site != null && HeatsFood(site.Stage) ? site : null;
        }

        public string DescribeState(DescribeContext context)
        {
            var site = InstalledSite(context.Zone ?? ParentEntity?.SpatialZone);
            if (site == null) return null;
            return HeatsFood(site.Stage) ? "Stand beside the oven to cook food from your pack."
                : "Mend the firebox to cook here.";
        }

        private int _renderFrameCounter;''')
q.write_text(s)
