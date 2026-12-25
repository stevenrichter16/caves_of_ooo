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

            var part = EnsureWorldMapPart(player);
            part.LastZoneIDOnSurface = currentZone.ZoneID;
            part.LastZoneX = srcCell.X;
            part.LastZoneY = srcCell.Y;
            if (srcCell.Level==WalkLevel.Upper) player.SetIntProperty("WorldMap.UpperReturn",1);
            else player.RemoveIntProperty("WorldMap.UpperReturn");

            // Auto-attach the travel-cost Part so worldmap steps burn
            // the 10-tick cost without explicit PlayerBuilder wiring.
            EnsureWorldMapTravelCostPart(player);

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
            currentZone.RemoveEntity(player);
            worldMap.AddEntity(player, targetX, targetY);
            if (player.GetPart<BrainPart>() is BrainPart brain) brain.CurrentZone = worldMap;

            // Discovery becomes visible on this return, even when the map
            // was cached before the visit. Failed ascents reveal nothing.
            if (zoneManager is OverworldZoneManager oz && oz.WorldMap != null)
            {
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

        internal static WorldMapCellPart SurfaceAddress(Cell cell)
        {
            for (int i = 0; i < cell.Objects.Count; i++)
                if (cell.Objects[i].GetPart<WorldMapCellPart>() is { } part) return part;
            return null;
        }

        // Resolve the same ground position for descent and for nearby sound.
        // The caller supplies an existing zone. No visit or map change.
        internal static string Landing(Entity player, Zone targetZone, ZoneManager zoneManager,
            out int arriveX, out int arriveY, out WalkLevel level)
        {
            // Where on the target zone? If we have a saved location AND it
            // refers to the same ground zone, use it. Otherwise zone center.
            var targetZoneID = targetZone.ZoneID;
            level = WalkLevel.Ground;
            var part = player.GetPart<WorldMapPart>();
            if (part != null && part.HasSavedSurface
                && part.LastZoneIDOnSurface == targetZoneID)
            {
                arriveX = part.LastZoneX;
                arriveY = part.LastZoneY;
                if (player.GetIntProperty("WorldMap.UpperReturn")==1 &&
                    targetZone.GetCell(arriveX,arriveY,WalkLevel.Upper)!=null) level=WalkLevel.Upper;
            }
            else if(SoddenDistrict.TryFirstArrival(targetZone,zoneManager,out int shoreX,out int shoreY))
            {
                arriveX=shoreX;arriveY=shoreY;
            }
            else
            {
                arriveX = Zone.Width / 2;
                arriveY = Zone.Height / 2;
            }

            // Check the complete arriving body with the normal collision rule.
            // IsPassable checks terrain tags, so it would accept a lair boss
            // (Physics.Solid) already occupying the default center cell.
            if (!targetZone.CanPlaceOnLevel(player,arriveX,arriveY,level))
            {
                if (level==WalkLevel.Upper)
                    return "Someone is standing on your landing.";
                (arriveX, arriveY) = FindPassableNear(targetZone, player, arriveX, arriveY);
                if (arriveX < 0)
                    return "No passable cell found on target zone.";
            }

            return null;
        }

        /// <summary>
        /// Send the player from the world-map zone down to the ground
        /// zone for their current world-map cell. Restores the player
        /// to their saved <c>LastLocationOnSurface</c> if available,
        /// otherwise places them at the zone center.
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

            var address = SurfaceAddress(srcCell);
            int destWorldX = address?.WorldX ?? -1;
            int destWorldY = address?.WorldY ?? -1;
            if (destWorldX < 0)
                return Fail("Player is not standing on a world-map cell.");

            // Resolve target ground zone (surface layer, z=0).
            string targetZoneID = WorldMap.ToZoneID(destWorldX, destWorldY, 0);
            Zone targetZone = zoneManager.GetZone(targetZoneID);
            if (targetZone == null)
                return Fail("Failed to resolve target ground zone.");

            var part = player.GetPart<WorldMapPart>();
            string blocked = Landing(player, targetZone, zoneManager, out int arriveX, out int arriveY, out var level);
            if (blocked != null) return Fail(blocked);

            currentZone.RemoveEntity(player);
            if (!targetZone.AddEntity(player,arriveX,arriveY,level))
            {
                currentZone.AddEntity(player,srcCell.X,srcCell.Y);
                return Fail("The landing is blocked.");
            }

            // The world map has no companion actors. Only after landing,
            // transit from the actual cached departure surface, including
            // across a save on the map. A return to the same zone leaves
            // positions alone. Never generate a zone to find a follower.
            Zone departure = null;
            if (part?.HasSavedSurface == true && WorldMap.FromZoneID(part.LastZoneIDOnSurface).z == 0
                && zoneManager.CachedZones.TryGetValue(part.LastZoneIDOnSurface, out var cached)
                && cached?.ZoneID == part.LastZoneIDOnSurface)
                departure = cached;
            ZoneTransitionSystem.TransitPartyMembers(player, departure, targetZone, arriveX, arriveY, fromWorldMap: true);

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

            var (wx, wy, wz) = WorldMap.FromZoneID(currentZone.ZoneID);
            // Must be a valid Overworld coordinate at the surface (z==0).
            // Underground zones (z>0) require StairsUp first — Qud's
            // CmdMoveU only flies to the worldmap when at/above surface.
            if (wx < 0 || wx >= WorldMap.Width || wy < 0 || wy >= WorldMap.Height
                || wz != 0)
                return Fail("No vertical world-map traversal available here.");

            return Ascend(player, currentZone, zoneManager);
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
