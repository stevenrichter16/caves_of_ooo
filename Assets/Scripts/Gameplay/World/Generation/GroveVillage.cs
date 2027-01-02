using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>One floor plan drives the installed owners and the native slices.
    /// A coordinate alone never changes a legacy wilderness save into a village.</summary>
    internal abstract class GroveVillage
    {
        internal static readonly GroveVillage Theatre = new TheatrePlan();
        internal static readonly GroveVillage Weavers = new LooseEndPlan();
        internal static readonly GroveVillage Market = new BroadstepPlan();
        internal static readonly GroveVillage[] InOrder = { Theatre, Weavers, Market };

        internal readonly int X, Y;
        internal readonly string Id, Profile, Atlas, Cast, FloorID, FixtureID;

        protected GroveVillage(int x, int y, string id, string profile, string atlas, string cast)
        {
            X = x;
            Y = y;
            Id = id;
            Profile = profile;
            Atlas = "Sprites/Live16x24/" + atlas;
            Cast = cast;
            FloorID = profile + "Floor";
            FixtureID = profile + "Fixture";
        }

        internal static GroveVillage For(string id) => id switch
        {
            EarfoldPlan.ZoneID => Theatre,
            LooseEndPlan.ZoneID => Weavers,
            BroadstepPlan.ZoneID => Market,
            _ => null
        };

        internal static bool At(int x, int y) =>
            EarfoldPlan.At(x,y) || (x == LooseEndPlan.WorldX && y == LooseEndPlan.WorldY) ||
            (x == BroadstepPlan.WorldX && y == BroadstepPlan.WorldY);

        internal bool Matches(PointOfInterest poi) =>
            poi?.Type == POIType.Village && poi.Profile == Profile;
        internal bool Present(WorldMap map) =>
            map?.GetBiome(X,Y) == BiomeType.Grovelands && Matches(map.GetPOI(X,Y));
        internal static bool Occupied(WorldMap map, string id) => For(id)?.Present(map) == true;
        internal static GroveVillage Current(Zone zone)
        {
            var plan = For(zone?.ZoneID);
            return plan != null && plan.Built(zone) && plan.Present(WorldLocationContext.For(zone)?.WorldMap)
                ? plan : null;
        }

        internal static GroveVillage Home(Entity actor)
        {
            if (actor == null || !(actor.HasTag("GroveVillageResident") || actor.HasTag("EarfoldResident")))
                return null;
            var plan = For(actor.GetProperty("SettlementId"));
            return plan != null && actor.GetProperty("ResidentId") == actor.BlueprintName &&
                plan.CastIndex(actor.BlueprintName) >= 0 ? plan : null;
        }

        internal int CastIndex(string name)
        {
            for (int i = 0; i < Cast.Length; i++)
                if (Resident(Cast[i]) == name) return i;
            return -1;
        }

        internal bool Built(Zone zone)
        {
            if (zone?.ZoneID != Id) return false;
            bool Stamped(int x,int y)
            {
                var set = zone.GetCell(x,y).Objects;
                for (int i=0; i<set.Count; i++)
                    if (set[i].BlueprintName == "Grass" && set[i].GetProperty(FloorID) == "1") return true;
                return false;
            }
            return Stamped(0,0) || Stamped(Zone.Width-1,Zone.Height-1);
        }

        internal abstract char Mark(int x, int y);
        internal abstract string Resident(char key);
        internal abstract string Floor(char key);
        internal abstract string Fixture(int x, int y);
        internal virtual bool Overhang(int x,int y) => false;
        internal virtual bool Tall(char key) => false;
        internal virtual bool RaisedCanopy(char key) => false;
        internal virtual (int x,int y) Lamp(int x,int y) => default;
        internal virtual EntityVisualFacing Facing(char key) => EntityVisualFacing.South;
        internal virtual bool Plant(GrovelandsCompositionPlan wood,int x,int y) => false;
        internal virtual bool Finish(Zone zone, EntityFactory factory) => true;

        sealed class TheatrePlan : GroveVillage
        {
            internal TheatrePlan() : base(EarfoldPlan.WorldX,EarfoldPlan.WorldY,EarfoldPlan.ZoneID,
                EarfoldPlan.Profile,"earfold",EarfoldPlan.Cast) { }
            internal override char Mark(int x,int y) => EarfoldPlan.Mark(x,y);
            internal override EntityVisualFacing Facing(char key) => EarfoldPlan.Facing(key);
            internal override bool Plant(GrovelandsCompositionPlan wood,int x,int y) => EarfoldPlan.Plant(wood,x,y);
            internal override (int x,int y) Lamp(int x,int y) => (x,y)==(60,19) ? (8,17) : default;
            internal override string Resident(char key) => EarfoldPlan.Resident(key);
            internal override string Floor(char key) => EarfoldPlan.Floor(key);
            internal override string Fixture(int x,int y) => EarfoldPlan.Fixture(x,y);
            internal override bool Tall(char key) => key is '#' or 'a' or 'w' or 'h' or '-' or 't';
            internal override bool Overhang(int x,int y) => Mark(x,y)=='.' && Mark(x,y+1)=='#';
        }
    }
}
