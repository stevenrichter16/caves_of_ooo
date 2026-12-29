using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>The west inlet of the field country east of the glade.
    /// Installed only by cold surface generation. All subsequent changes belong
    /// to ordinary zone objects, including inventories and the winch position.</summary>
    internal static class MarketLandingSite
    {
        internal const string ZoneID = "Overworld.13.10.0";
        internal const string GroundKey = "MarketLanding.Tile", RoleKey = "MarketLanding.Role";
        internal const int Width = 19, Height = 10;
        internal enum Role { None, Porter, Rack, Grain, Stack, Crate, Bundle, Windlass }

        static readonly string[] Required = {
            "Grass", "RoadStone", "Floor", "WaterPuddle", "Merchant", "WoodenBarrel",
            "WeaponRack", "Crate", "Sack", "BoatFrame", "DriedMeat", "Emberwheat",
            "EmberwheatSeed", "LakePerch", "Starapple"
        };

        internal static bool Supports(EntityFactory factory)
        {
            foreach (string id in Required)
                if (!factory.Blueprints.TryGetValue(id, out var bp) || !bp.Parts.ContainsKey("Render")) return false;
            return true;
        }

        internal static bool Contains(int x, int y) => x >= 2 && x < 2 + Width && y >= 1 && y <= Height;
        internal static int TileIndex(int x, int y) => (y - 1) * Width + x - 2;

        // Both east-west approaches continue past the inlet. The gangway only
        // touches dry ground at its southern end. Deep water stops movement
        // without the line-of-sight or projectile occlusion of a wall.
        internal static string Ground(int x, int y)
        {
            if (y == 9 || y == 10) return "RoadStone";
            if (y >= 4 && y <= 5 && x >= 5 && x <= 17 ||
                y >= 6 && y <= 8 && x >= 10 && x <= 12) return "Floor";
            if (y == 3 && x == 7) return "Floor";
            if (y == 1 && (x < 8 || x > 17) || y == 2 && (x < 6 || x > 19) ||
                y == 3 && x == 2 || y == 8) return "Grass";
            return "WaterPuddle";
        }

        internal static bool PlaceGround(Zone zone, EntityFactory factory, int x, int y)
        {
            string id = Ground(x, y);
            var floor = BuilderSpawn.TryPlace(zone, factory, id, x, y);
            if (floor == null) return false;
            floor.SetIntProperty(GroundKey, TileIndex(x, y) + 1);
            zone.GenReservedCells.Add((x, y));
            var render = floor.GetPart<RenderPart>();
            if (id == "Floor")
            {
                render.DisplayName = y == 8 ? "landing steps" : "market pier";
                render.ColorString = "&w";
            }
            if (id == "WaterPuddle")
            {
                floor.GetPart<PhysicsPart>().Solid = true;
                render.DisplayName = "deep inlet";
                floor.GetPart<ExaminablePart>().Text = "The water drops away under the piles. A skiff rides the current beside the market pier.";
                zone.TileState.WriteCoating(x, y, "water", ZoneTileState.Permanent);
            }
            return true;
        }

        internal static bool Furnish(Zone zone, EntityFactory factory)
        {
            Entity Fixture(string bp, Role role, int x, int y, string name, string description)
            {
                var e = BuilderSpawn.TryPlace(zone, factory, bp, x, y);
                if (e == null) return null;
                e.SetIntProperty(RoleKey, (int)role);
                e.GetPart<RenderPart>().DisplayName = name;
                var examine = e.GetPart<ExaminablePart>();
                if (examine == null) { examine = new ExaminablePart(); e.AddPart(examine); }
                examine.Text = description;
                e.GetPart<PhysicsPart>().Solid = true;
                return e;
            }

            bool Store(string bp, Role role, int x, int y, string name, string description, string item)
            {
                var box = Fixture(bp, role, x, y, name, description)?.GetPart<ContainerPart>();
                return box != null && box.AddItem(factory.CreateEntity(item));
            }

            var porter = Fixture("Merchant", Role.Porter, 13, 5, "dock merchant",
                "A red cap keeps the river glare out of the merchant's eyes. Grain dust coats the apron.");
            if (porter == null) return false;
            porter.Tags.Remove("AllowIdleBehavior");
            var winch = Fixture("BoatFrame", Role.Windlass, 17, 5, "cargo winch",
                "A tarred line runs from the windlass to a net of bound straw above the skiff. Turn the handle to work the sling.");
            if (winch == null) return false;
            winch.AddPart(new MarketWinchPart());
            return Store("WeaponRack", Role.Rack, 7, 3, "drying rack", "Strips of salted meat hang from brass hooks.", "DriedMeat")
                && Store("WoodenBarrel", Role.Grain, 6, 5, "grain barrel", "A scoop rests in a barrel of grain.", "Emberwheat")
                && Store("WoodenBarrel", Role.Grain, 7, 5, "seed barrel", "Planting stock for the farms upriver.", "EmberwheatSeed")
                && Store("Crate", Role.Stack, 14, 5, "stacked fish crates", "A sharp smell of fresh catch rises from the slats.", "LakePerch")
                && Store("Crate", Role.Crate, 15, 5, "fruit crate", "A sweet smell drifts through the lid.", "Starapple")
                && Store("Sack", Role.Bundle, 16, 5, "bound provisions", "Reed twine cinches the straw tightly around the food.", "DriedMeat");
        }
    }
}
