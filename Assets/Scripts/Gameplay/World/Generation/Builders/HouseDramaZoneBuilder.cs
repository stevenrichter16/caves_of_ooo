using System.Collections.Generic;
using CavesOfOoo.Data;
using UnityEngine;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Spawns the living NPC roles of an assigned House Drama into a village zone.
    /// Priority 4500 — runs after VillagePopulationBuilder (4000) so drama NPCs
    /// layer on top of the baseline village population without disrupting it.
    ///
    /// Dead roles (FoundationalDead, LostDead) are skipped — they have no live entity.
    /// Each spawned NPC receives a HouseDramaPart (drama identity) and has its
    /// ConversationPart.ConversationID set to "Drama_{DramaID}_{Role}".
    /// </summary>
    public class HouseDramaZoneBuilder : IZoneBuilder
    {
        public string Name => "HouseDramaZoneBuilder";
        /// <summary>Named composed towns reserve dry approaches and work cells
        /// before late drama placement. Other villages keep their existing policy.</summary>
        public bool RespectReservations { get; set; }
        /// <summary>Enabled only by an ordinary village pipeline which supplies
        /// operable doors; authored composition permissions stay unchanged.</summary>
        public bool CanOpenOrdinaryDoors { get; set; }

        public int Priority => 4500;

        private readonly string _dramaId;

        // Role → fallback blueprint when NpcRoleData.BlueprintOverride is absent.
        private static readonly Dictionary<string, string> RoleBlueprints = new Dictionary<string, string>
        {
            { "DiminishedHead",  "Elder"    },
            { "RisingInheritor", "Villager" },
            { "NamedAntagonist", "Merchant" },
            { "SilencedHelper",  "Scribe"   },
        };

        private static readonly HashSet<string> DeadRoles = new HashSet<string>
        {
            "FoundationalDead",
            "LostDead",
        };

        public HouseDramaZoneBuilder(string dramaId)
        {
            _dramaId = dramaId;
        }

        public bool BuildZone(Zone zone, EntityFactory factory, System.Random rng)
        {
            if (string.IsNullOrEmpty(_dramaId)) return true;

            var data = HouseDramaLoader.Get(_dramaId);
            if (data == null)
            {
                Debug.LogWarning($"[HouseDramaZoneBuilder] Drama '{_dramaId}' not found in loader.");
                return true;
            }

            if (!HouseDramaRuntime.IsDramaActive(_dramaId))
            {
                if (!HouseDramaRuntime.IsDramaRegistered(_dramaId))
                    HouseDramaRuntime.RegisterDrama(data);
                HouseDramaRuntime.ActivateDrama(_dramaId);
            }

            if (data.NpcRoles == null || data.NpcRoles.Count == 0)
                return true;

            var interiorCells = new List<(int x, int y)>();
            var openCells = new List<(int x, int y)>();
            GatherHomes(zone, interiorCells, openCells);

            Entity holt = null, maren = null;
            foreach (var role in data.NpcRoles)
            {
                if (string.IsNullOrEmpty(role.Id) || string.IsNullOrEmpty(role.Role))
                    continue;
                if (DeadRoles.Contains(role.Role))
                    continue;
                if (!role.Alive)
                    continue;

                string blueprint = ResolveBlueprint(role, factory);
                if (string.IsNullOrEmpty(blueprint))
                {
                    Debug.LogWarning($"[HouseDramaZoneBuilder] No blueprint for role '{role.Role}' (NpcId: {role.Id}) in drama '{_dramaId}'; skipping.");
                    continue;
                }

                Entity npc = PlaceNPCInInterior(zone, factory, rng, interiorCells, openCells, blueprint);
                if (npc == null) continue;
                if (CanOpenOrdinaryDoors) npc.SetTag("CanOpenDoors");

                var part = new HouseDramaPart
                {
                    DramaID = _dramaId,
                    NpcRole = role.Role,
                    NpcId   = role.Id,
                };
                npc.AddPart(part);
                if (role.Id == "holt") holt = npc;
                if (role.Id == "maren") maren = npc;
                if (!string.IsNullOrWhiteSpace(role.DisplayName) && npc.GetPart<RenderPart>() is RenderPart render)
                    render.DisplayName = role.DisplayName;

                var conv = npc.GetPart<ConversationPart>();
                if (conv != null)
                {
                    // ALPHA narrative-feedback SM1: only hijack the NPC's
                    // dialogue when the drama conversation actually EXISTS.
                    // Drama_Vex_* was never authored, which left four NPCs
                    // per affected village completely mute (including a
                    // non-functional merchant). Missing content now falls
                    // back to the blueprint's working dialogue.
                    string dramaConvId = $"Drama_{_dramaId}_{role.Role}";
                    if (ConversationLoader.Get(dramaConvId) != null)
                        conv.ConversationID = dramaConvId;
                }
            }

            if (_dramaId == "Thresker" && holt != null && maren != null)
                PlaceSaltAccounts(zone, factory, openCells, holt, maren);

            Debug.Log($"[HouseDramaZoneBuilder] Seeded drama '{_dramaId}' into zone '{zone.ZoneID}'.");
            return true;
        }

        private static void PlaceSaltAccounts(Zone zone, EntityFactory factory, List<(int x, int y)> open,
            Entity holt, Entity maren)
        {
            // Use the household's existing placement, without another roll or a
            // blocking prop in a doorway. A satchel can be noticed without Holt.
            Cell Near(Entity resident, Cell except = null)
            {
                var home = zone.GetEntityCell(resident);
                if (home == null) return null;
                Cell best = null;
                int distance = int.MaxValue;
                foreach (var point in open)
                {
                    var cell = zone.GetCell(point.x, point.y);
                    if (cell == except || zone.GenReservedCells.Contains(point)) continue;
                    int dx = point.x - home.X, dy = point.y - home.Y;
                    int d = dx * dx + dy * dy;
                    if (d >= distance || !BareFloor(cell)) continue;
                    best = cell;
                    distance = d;
                }
                return best;
            }

            static bool BareFloor(Cell cell)
            {
                foreach (var e in cell.Objects)
                    if (e.BlueprintName is not ("Grass" or "Floor" or "StoneFloor" or "Dirt")) return false;
                return true;
            }

            var bagAt = Near(holt);
            var boxAt = Near(maren, bagAt);
            if (bagAt == null || boxAt == null) return;
            var bag = TryCreateEntity(factory, "FieldSatchel");
            var box = TryCreateEntity(factory, "Chest");
            var key = TryCreateEntity(factory, "IronKey");
            var book = TryCreateEntity(factory, "SennaLedger");
            if (bag == null || box == null || key == null || book == null) return;

            const string ward = "thresker-salt";
            bag.GetPart<RenderPart>().DisplayName = "Senna's satchel";
            bag.GetPart<ExaminablePart>().Text = "The flap has been patched with blue thread. Two small loops hold the lining shut.";
            key.GetPart<RenderPart>().DisplayName = "blue-threaded key";
            key.GetPart<ExaminablePart>().Text = "Two turns of blue thread around the bow. The bit has three fine teeth.";
            key.GetPart<KeyPart>().KeyId = ward;
            box.GetPart<RenderPart>().DisplayName = "Maren's account box";
            box.GetPart<ExaminablePart>().Text = "A low box with a salt-white rim. A strand of blue thread is caught in the keyhole.";
            box.GetPart<PhysicsPart>().Solid = false;
            box.AddPart(new LockPart { KeyId = ward, IsLocked = true });
            if (!bag.GetPart<ContainerPart>().AddItem(key) || !box.GetPart<ContainerPart>().AddItem(book)) return;
            if (!zone.AddEntity(bag, bagAt.X, bagAt.Y)) return;
            if (!zone.AddEntity(box, boxAt.X, boxAt.Y))
            {
                zone.RemoveEntity(bag);
                return;
            }
            // No promise of a find in a village generated before the objects existed.
            HouseDramaRuntime.RevealWitnessFact("Thresker", "holt", "satchel_key");
        }

        private string ResolveBlueprint(NpcRoleData role, EntityFactory factory)
        {
            if (!string.IsNullOrEmpty(role.BlueprintOverride) &&
                factory.Blueprints.ContainsKey(role.BlueprintOverride))
                return role.BlueprintOverride;

            if (RoleBlueprints.TryGetValue(role.Role, out var fallback) &&
                factory.Blueprints.ContainsKey(fallback))
                return fallback;

            return null;
        }

        private Entity PlaceNPCInInterior(Zone zone, EntityFactory factory, System.Random rng,
            List<(int x, int y)> interiorCells, List<(int x, int y)> openCells, string blueprint)
        {
            if (interiorCells.Count > 0)
            {
                int idx = rng.Next(interiorCells.Count);
                var (x, y) = interiorCells[idx];
                Entity npc = TryCreateEntity(factory, blueprint);
                if (npc != null)
                {
                    zone.AddEntity(npc, x, y);
                    interiorCells.RemoveAt(idx);
                    openCells.Remove((x, y));
                    return npc;
                }
            }

            if (openCells.Count > 0)
            {
                int idx = rng.Next(openCells.Count);
                var (x, y) = openCells[idx];
                Entity npc = TryCreateEntity(factory, blueprint);
                if (npc != null)
                {
                    zone.AddEntity(npc, x, y);
                    openCells.RemoveAt(idx);
                    return npc;
                }
            }

            return null;
        }

        private static Entity TryCreateEntity(EntityFactory factory, string blueprint)
        {
            if (factory == null || string.IsNullOrEmpty(blueprint) || !factory.Blueprints.ContainsKey(blueprint))
                return null;
            return factory.CreateEntity(blueprint);
        }

        private void GatherHomes(Zone zone, List<(int x, int y)> indoors, List<(int x, int y)> open)
        {
            zone.ForEachCell((cell, x, y) =>
            {
                // This pass runs after the ordinary villagers and their shops.
                // A tile that lets light through may already have a shopkeeper on it.
                if (RespectReservations && zone.GenReservedCells.Contains((x, y))) return;
                if (cell.BlocksMovement() || cell.HasObjectWithTag("Creature")
                    || cell.HasObjectWithPart<BrainPart>()) return;
                open.Add((x, y));
                for (int i = 0; i < cell.Objects.Count; i++)
                {
                    if (cell.Objects[i].BlueprintName != "StoneFloor") continue;
                    indoors.Add((x, y));
                    break;
                }
            });
        }
    }
}
