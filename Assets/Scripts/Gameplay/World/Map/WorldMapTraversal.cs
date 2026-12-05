using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Player-facing traversal between ground zones and the world-map
    /// zone (ZoneID = <see cref="WorldMap.WorldMapZoneID"/>). Mirrors
    /// Qud's CmdMoveU / CmdMoveD pattern:
    ///
    /// <list type="bullet">
    ///   <item><see cref="Ascend"/> — from an Overworld.X.Y.Z ground
    ///   zone, save <c>LastZoneIDOnSurface</c> + (x, y), then
    ///   transition the player to the worldmap zone at the embedded
    ///   cell that represents the parasang (worldX, worldY) the
    ///   player was in.</item>
    ///   <item><see cref="Descend"/> — from the worldmap zone, read
    ///   the <see cref="WorldMapCellPart"/> at the player's cell to
    ///   resolve the destination world coords, then transition to
    ///   "Overworld.wx.wy.0" at the player's saved
    ///   <c>LastLocationOnSurface</c> (or zone center on first
    ///   descent).</item>
    /// </list>
    ///
    /// <para>The methods are static helpers (no instance state) and
    /// tolerate null inputs without crashing. Used by the
    /// <c>InputHandler</c> bindings for <c>&lt;</c> (ascend) and
    /// <c>&gt;</c> (descend).</para>
    /// </summary>
    public static class WorldMapTraversal
    {
        /// <summary>
        /// Send the player from a ground (Overworld) zone up to the
        /// world-map zone. Returns a <see cref="ZoneTransitionResult"/>
        /// describing the outcome.
        ///
        /// <para>Saves <c>WorldMapPart</c> state on the player so a
        /// subsequent <see cref="Descend"/> can restore them. If the
        /// player has no <c>WorldMapPart</c>, one is added.</para>
        /// </summary>
        public static ZoneTransitionResult Ascend(
            Entity player,
            Zone currentZone,
            ZoneManager zoneManager)
        {
            if (player == null || currentZone == null || zoneManager == null)
                return Fail("Missing argument(s) to Ascend.");

            // Already on the worldmap — no-op (counter-check against
            // accidental ascend-from-worldmap loops).
            if (WorldMap.IsWorldMapZoneID(currentZone.ZoneID))
                return Fail("Already on the world map.");

            // Resolve current ground zone's world coordinates.
            var (wx, wy, wz) = WorldMap.FromZoneID(currentZone.ZoneID);
            // FromZoneID returns (-1,-1,-1) for invalid; also bounds-check
            // since WorldMap.InBounds is an instance method on the data.
            if (wx < 0 || wx >= WorldMap.Width || wy < 0 || wy >= WorldMap.Height)
                return Fail("Current zone is not on the overworld grid.");

            // Save the player's current cell so Descend can restore it.
            var srcCell = currentZone.GetEntityCell(player);
            if (srcCell == null)
                return Fail("Player is detached from current zone.");

            // Resolve the worldmap zone (built on demand) and target cell.
            Zone worldMap = zoneManager.GetZone(WorldMap.WorldMapZoneID);
            if (worldMap == null)
                return Fail("Failed to construct world-map zone.");

            var (targetX, targetY) = WorldMap.WorldCellToZoneCell(wx, wy);
            // Sanity-check the target is passable (the builder guarantees this
            // for the 20×20 region; if not, fall back to nearest passable).
            var targetCell = worldMap.GetCell(targetX, targetY);
            if (targetCell == null || !targetCell.IsPassable())
                return Fail($"World-map cell ({wx},{wy}) is not passable.");

            // Move the player.
            if (!currentZone.TryTransferEntityTo(player, worldMap, targetX, targetY))
                return Fail("Could not enter the world map.");

            var part = EnsureWorldMapPart(player);
            part.LastZoneIDOnSurface = currentZone.ZoneID;
            part.LastZoneX = srcCell.X;
            part.LastZoneY = srcCell.Y;
            EnsureWorldMapTravelCostPart(player);
            WorldMapCompanions.SetOut(player, part, currentZone, zoneManager);

            // Discovery becomes visible on this return, even when the map
            // was cached before the visit. Failed ascents reveal nothing.
            if (zoneManager is OverworldZoneManager oz && oz.WorldMap != null)
            {
                if (oz.WorldMap.SpreadGeography != null && player.GetIntProperty("SpreadMap.ReadMapHint") == 0)
                {
                    MessageLog.Add("Up to three marks show major terrain. [L] inspect all terrain, [Esc] back to travel. Move onto a cell to enter it.");
                    player.SetIntProperty("SpreadMap.ReadMapHint", 1);
                }
                oz.WorldMap.MarkVisited(wx, wy);
                new WorldMapZoneBuilder(oz.WorldMap).RefreshAppearance(worldMap);
                HeldFixtureReader.OnMapOpened(oz, wx, wy);
                ConcordCarriage.OnMapOpened(player);
            }

            if (Diag.IsChannelEnabled("worldmap"))
            {
                Diag.Record(
                    category: "worldmap", kind: "Ascended",
                    actor: player,
                    payload: new
                    {
                        fromZoneID = part.LastZoneIDOnSurface,
                        fromZoneX = part.LastZoneX,
                        fromZoneY = part.LastZoneY,
                        toWorldX = wx,
                        toWorldY = wy,
                        toZoneCellX = targetX,
                        toZoneCellY = targetY,
                    });
            }

            return new ZoneTransitionResult
            {
                Success = true,
                NewZone = worldMap,
                NewPlayerX = targetX,
                NewPlayerY = targetY,
            };
        }

        /// <summary>
        /// Send the player from the world-map zone down to the ground
        /// zone for their current world-map cell. Restores the player
        /// to their saved <c>LastLocationOnSurface</c> if available,
        /// otherwise uses the destination's default arrival.
        /// </summary>
        public static ZoneTransitionResult Descend(
            Entity player,
            Zone currentZone,
            ZoneManager zoneManager)
        {
            if (player == null || currentZone == null || zoneManager == null)
                return Fail("Missing argument(s) to Descend.");

            // Must be on the world-map zone.
            if (!WorldMap.IsWorldMapZoneID(currentZone.ZoneID))
                return Fail("Not on the world map.");

            // Read the WorldMapCellPart at the player's current cell.
            var srcCell = currentZone.GetEntityCell(player);
            if (srcCell == null)
                return Fail("Player is detached from world-map zone.");

            int destWorldX = -1, destWorldY = -1;
            for (int i = 0; i < srcCell.Objects.Count; i++)
            {
                var cellPart = srcCell.Objects[i].GetPart<WorldMapCellPart>();
                if (cellPart == null) continue;
                destWorldX = cellPart.WorldX;
                destWorldY = cellPart.WorldY;
                break;
            }
            if (destWorldX < 0)
                return Fail("Player is not standing on a world-map cell.");

            // Resolve target ground zone (surface layer, z=0).
            string targetZoneID = WorldMap.ToZoneID(destWorldX, destWorldY, 0);
            Zone targetZone = zoneManager.GetZone(targetZoneID);
            if (targetZone == null)
                return Fail("Failed to resolve target ground zone.");

            // Where on the target zone? If we have a saved location AND it
            // refers to the same ground zone, use it before any default arrival.
            int arriveX, arriveY;
            var part = player.GetPart<WorldMapPart>();
            if (part != null && part.HasSavedSurface
                && part.LastZoneIDOnSurface == targetZoneID)
            {
                arriveX = part.LastZoneX;
                arriveY = part.LastZoneY;
            }
            else if(SoddenDistrict.TryFirstArrival(targetZone,zoneManager,out int shoreX,out int shoreY))
            {
                arriveX=shoreX;arriveY=shoreY;
            }
            else
            {
                arriveX = Zone.Width / 2;
                arriveY = Zone.Height / 2;
                if (zoneManager is OverworldZoneManager overworld && overworld.WorldMap.SpreadGeographyVersion == WorldMap.DryLandfallEdition
                    && overworld.WorldMap.GetPOI(destWorldX, destWorldY) == null
                    && overworld.WorldMap.SpreadGeography?.At(destWorldX, destWorldY) != null)
                    (arriveX, arriveY) = PreferDryFooting(targetZone, player, arriveX, arriveY);
            }

            // Check the complete arriving body with the normal collision rule.
            // IsPassable checks terrain tags, so it would accept a lair boss
            // (Physics.Solid) already occupying the default center cell.
            if (!targetZone.CanPlaceFootprint(player, arriveX, arriveY))
            {
                (arriveX, arriveY) = FindPassableNear(targetZone, player, arriveX, arriveY);
                if (arriveX < 0)
                    return Fail("No passable cell found on target zone.");
            }

            if (!currentZone.TryTransferEntityTo(player, targetZone, arriveX, arriveY))
                return Fail("Could not land on the target ground.");

            WorldMapCompanions.Land(player, part, targetZone, zoneManager, arriveX, arriveY);

            if (Diag.IsChannelEnabled("worldmap"))
            {
                Diag.Record(
                    category: "worldmap", kind: "Descended",
                    actor: player,
                    payload: new
                    {
                        fromWorldX = destWorldX,
                        fromWorldY = destWorldY,
                        toZoneID = targetZoneID,
                        toZoneX = arriveX,
                        toZoneY = arriveY,
                        usedSavedLocation = part != null && part.HasSavedSurface
                            && part.LastZoneIDOnSurface == targetZoneID,
                    });
            }

            return new ZoneTransitionResult
            {
                Success = true,
                NewZone = targetZone,
                NewPlayerX = arriveX,
                NewPlayerY = arriveY,
            };
        }

        /// <summary>
        /// Resolve a vertical-traversal intent (`&lt;` ascend / `&gt;`
        /// descend) into a world-map transition. This is the testable
        /// seam the InputHandler stairs-fallback calls when the player
        /// pressed `&lt;`/`&gt;` and there are NO stairs in the cell.
        /// Mirrors Qud's CmdMoveU/CmdMoveD unification (XRLCore.cs:
        /// 1329-1426): the same keys do stairs OR worldmap depending
        /// on context.
        ///
        /// <list type="bullet">
        ///   <item><paramref name="goingDown"/>==false (`&lt;` ascend):
        ///   if on a ground Overworld zone at z==0 →
        ///   <see cref="Ascend"/>. Refused from underground (z&gt;0)
        ///   or already on the world map.</item>
        ///   <item><paramref name="goingDown"/>==true (`&gt;` descend):
        ///   if on the world-map zone → <see cref="Descend"/>.
        ///   Refused from a ground zone.</item>
        /// </list>
        ///
        /// <para>On refusal returns a failed
        /// <see cref="ZoneTransitionResult"/> so the InputHandler can
        /// fall back to its existing "no stairs here" message.</para>
        /// </summary>
        public static ZoneTransitionResult TryWorldMapVertical(
            Entity player,
            Zone currentZone,
            bool goingDown,
            ZoneManager zoneManager)
        {
            if (player == null || currentZone == null || zoneManager == null)
                return Fail("No vertical world-map traversal available here.");

            bool onWorldMap = WorldMap.IsWorldMapZoneID(currentZone.ZoneID);

            if (goingDown)
            {
                // `>` — only meaningful FROM the world-map zone.
                if (!onWorldMap)
                    return Fail("No vertical world-map traversal available here.");
                return Descend(player, currentZone, zoneManager);
            }

            // `<` — ascend to the world map from a surface ground zone.
            if (onWorldMap)
                return Fail("Already on the world map.");

            // Must be a valid Overworld coordinate at the surface (z==0).
            // Underground zones (z>0) require StairsUp first — Qud's
            // CmdMoveU only flies to the worldmap when at/above surface.
            if (!IsSurfaceZone(currentZone.ZoneID))
                return Fail("No vertical world-map traversal available here.");

            return Ascend(player, currentZone, zoneManager);
        }

        public static bool IsSurfaceZone(string zoneID)
        {
            var (x, y, depth) = WorldMap.FromZoneID(zoneID);
            return depth == 0 && x >= 0 && x < WorldMap.Width && y >= 0 && y < WorldMap.Height;
        }

        // ── helpers ──────────────────────────────────────────────────

        private static WorldMapPart EnsureWorldMapPart(Entity player)
        {
            var part = player.GetPart<WorldMapPart>();
            if (part == null)
            {
                part = new WorldMapPart();
                player.AddPart(part);
            }
            return part;
        }

        /// <summary>
        /// Auto-attach a <see cref="WorldMapTravelCostPart"/> to the
        /// player if absent so the 10-tick per-step travel cost applies
        /// from the first ascend onward — no PlayerBuilder wiring
        /// needed. Idempotent.
        /// </summary>
        private static void EnsureWorldMapTravelCostPart(Entity player)
        {
            if (player == null) return;
            if (player.GetPart<WorldMapTravelCostPart>() == null)
                player.AddPart(new WorldMapTravelCostPart());
        }

        private static ZoneTransitionResult Fail(string reason)
        {
            return new ZoneTransitionResult
            {
                Success = false,
                ErrorReason = reason,
            };
        }

        private enum Footing { Blocked, Damp, Dry }
        private static readonly (int x, int y)[] BankSteps = { (0, -1), (-1, 0), (1, 0), (0, 1) };

        // A chart arrival on a damp margin can put down on a nearby bank. Follow
        // connected footing from the normal landing; a pool, solid or closed building
        // cannot be crossed to choose a more convenient bank.
        private static (int x, int y) PreferDryFooting(Zone zone, Entity player, int cx, int cy)
        {
            if (FootingAt(zone, player, cx, cy) != Footing.Damp) return (cx, cy);
            const int maxSteps = 8;
            var open = new Queue<(int x, int y, int steps)>();
            var seen = new HashSet<(int, int)> { (cx, cy) };
            open.Enqueue((cx, cy, 0));
            while (open.Count > 0)
            {
                var from = open.Dequeue();
                foreach (var step in BankSteps)
                {
                    int x = from.x + step.x, y = from.y + step.y;
                    if (!seen.Add((x, y))) continue;
                    var footing = FootingAt(zone, player, x, y);
                    if (footing == Footing.Dry)
                    {
                        // A single dry island still forces the very next step into water.
                        foreach (var next in BankSteps)
                            if (FootingAt(zone, player, x + next.x, y + next.y) == Footing.Dry) return (x, y);
                    }
                    else if (footing == Footing.Damp && from.steps + 1 < maxSteps)
                        open.Enqueue((x, y, from.steps + 1));
                }
            }
            return (cx, cy);
        }

        private static Footing FootingAt(Zone zone, Entity player, int x, int y)
        {
            if (!zone.CanPlaceFootprint(player, x, y)) return Footing.Blocked;
            bool damp = false;
            foreach (var cell in zone.GetOccupiedCells(player, x, y))
            {
                if (cell.IsInterior || !cell.HasObjectWithTag("Terrain") || cell.HasObjectWithTag("ExcludeZoneArrival")
                    || cell.HasObjectWithTag("Stairs")) return Footing.Blocked;
                foreach (var owner in cell.Occupants)
                    if (owner.GetPart<LiquidPoolPart>() is { Volume: > 0 }) return Footing.Blocked;
                var state = zone.TileState.Get(cell.X, cell.Y);
                if (state == null) continue;
                foreach (var coating in state.Coatings)
                {
                    if (coating.Turns <= 0) continue;
                    // Only lasting geographic water defines a margin. A spilled
                    // waterskin on an otherwise dry landing does not move it.
                    if (coating.Id != "water" || coating.Turns != ZoneTileState.Permanent) return Footing.Blocked;
                    damp = true;
                }
            }
            return damp ? Footing.Damp : Footing.Dry;
        }

        private static (int x, int y) FindPassableNear(Zone zone, Entity player, int cx, int cy)
        {
            for (int radius = 1; radius <= 20; radius++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        int nx = cx + dx;
                        int ny = cy + dy;
                        if (!zone.InBounds(nx, ny)) continue;
                        if (zone.CanPlaceFootprint(player, nx, ny))
                            return (nx, ny);
                    }
                }
            }
            return (-1, -1);
        }
    }
}
