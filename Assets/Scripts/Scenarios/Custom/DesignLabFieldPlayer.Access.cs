using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Rendering;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CavesOfOoo.Scenarios.Custom
{
    // A frozen report recipe, not a search policy or a gameplay setting. The
    // Editor launcher reads it only from the marked verification project root.
    [Serializable]
    public sealed class DesignLabAccessFixture
    {
        public int seed;
        public string evidenceSource, kind, zone, policy, hunterBlueprint;
        public string checkpointFile, checkpointSha256, playerId, daggerId, hunterId, stairId;
        public int checkpointTick;
        public int approachX, approachY, hunterX, hunterY, stairX, stairY, landingX, landingY;
        public List<Point> route = new List<Point>();
        [Serializable] public sealed class Point { public int x, y; }

        public void Validate()
        {
            if ((seed != 64 && seed != 65) || string.IsNullOrWhiteSpace(evidenceSource)
                || (kind != "pressure" && kind != "easy-control") || (policy != "throw" && policy != "direct")
                || string.IsNullOrWhiteSpace(zone) || string.IsNullOrWhiteSpace(hunterBlueprint))
                throw new InvalidOperationException("Access recipe needs a reserved seed, report source, kind, direct/throw policy and exact generated owners.");
            if (string.IsNullOrWhiteSpace(checkpointFile) || checkpointFile != Path.GetFileName(checkpointFile)
                || checkpointFile.IndexOfAny(new[] { '/', '\\' }) >= 0 || !checkpointFile.EndsWith(".bin", StringComparison.Ordinal)
                || checkpointSha256 == null || checkpointSha256.Length != 64 || checkpointSha256.Any(c => !Uri.IsHexDigit(c))
                || checkpointTick < 0 || new[] { playerId, daggerId, hunterId, stairId }.Any(string.IsNullOrWhiteSpace))
                throw new InvalidOperationException("Access recipe needs a clone-local .bin basename, SHA256, tick and exact checkpoint entity IDs.");
            if (WorldMap.FromZoneID(zone).z != 12 || !InBounds(approachX, approachY)
                || !InBounds(hunterX, hunterY) || !InBounds(stairX, stairY)
                || (policy == "throw" && !InBounds(landingX, landingY)))
                throw new InvalidOperationException("Access recipe coordinates must describe an ordinary depth12 candidate.");
            if (route == null || route.Count == 0 || route.Count > 15)
                throw new InvalidOperationException("Access route must fit the fixed sixteen-action budget including ascent.");
            int x = approachX, y = approachY;
            foreach (var point in route)
            {
                if (point == null || !InBounds(point.x, point.y)
                    || Math.Max(Math.Abs(point.x - x), Math.Abs(point.y - y)) != 1)
                    throw new InvalidOperationException("Access route must contain consecutive native one-cell steps, excluding its starting cell.");
                x = point.x; y = point.y;
            }
            if (x != stairX || y != stairY || route.Count + 1 + (policy == "throw" ? 1 : 0) > 16)
                throw new InvalidOperationException("Access route must end on the selected stair within the paid-action budget.");
        }
        static bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < CavesOfOoo.Core.Zone.Width && y < CavesOfOoo.Core.Zone.Height;
    }

    public sealed partial class DesignLabFieldPlayer
    {
        const int AccessActionBudget = 16;
        const string AccessFixtureDescription = "Frozen seed64/65 generated-objective checkpoint and report recipe, with original Classic dagger. The comparison harness selected the cave and placed the player at an assisted approach before normal scheduler startup; this run imports those exact checkpoint bytes under the isolated save root and presses native boot C. Production ApplyLoadedGame hooks run normally. Exact-owner inventory popup entry is assisted, then native aim/throw or direct walking and Shift+Comma ascent. This driver does not rewrite terrain, actors, hearing Window1, goals or RNG. The fixed route and candidate were selected with source/world access, not by a player. At most sixteen observed paid actions, including automatically skipped turns; a throw may wait twice only when the visible selected hunter blocks the next step. No recovery detour: a thrown weapon is deliberately left in the source zone and its custody is checked through same-process F5/F6.";
        const string AccessCanVerify = "Actual native stair ascent from the selected generated access problem, paid actions/ticks/HP, ordinary direct or throwing policy, and retained exact original dagger custody after leaving and in-session reload. Separate pressure/direct runs can transfer a qualified comparison to native input; each run alone does not establish comparative benefit.";
        const string AccessCannotVerify = "No full journey, uncoached discovery, matched RNG counterfactual, exhaustive detour search, human comprehension/enjoyment, fresh-process Continue or general cave balance. This is an experimental checkpoint resume in the running editor, not a fresh native Classic playthrough. Production load normalization may differ from the comparison's narrative-free setup; any geometry/tick/identity mismatch or route refusal is retained instead of altering terrain or actors.";
        DesignLabAccessFixture accessFixture;
        int accessPaid;
        string accessTrace, accessSaveRoot;

        IEnumerator ResumeVerifiedCheckpoint(string checkpointFile, string checkpointSha256, object recipe, string phase)
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            Require(File.Exists(Path.Combine(root, ".design-lab-verification")), "marked verification source");
            accessSaveRoot = Path.GetFullPath(SaveGameService.SaveRootOverride);
            string auditParent = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "coo-native-save-audits"));
            Require(Path.GetDirectoryName(accessSaveRoot) == auditParent
                && Guid.TryParseExact(Path.GetFileName(accessSaveRoot), "N", out _) && Directory.Exists(accessSaveRoot),
                "checkpoint import owns a NativeSaveIsolation temporary root");
            byte[] checkpoint = File.ReadAllBytes(Path.Combine(root, checkpointFile));
            using (var sha = SHA256.Create())
                Require(BitConverter.ToString(sha.ComputeHash(checkpoint)).Replace("-", "").Equals(checkpointSha256, StringComparison.OrdinalIgnoreCase),
                    "checkpoint SHA256 matches the frozen recipe");
            // Read only the header here. QuickLoad owns the actual graph restore;
            // a safe fixed GameID also keeps subsequent autosaves in this root.
            using (var stream = new MemoryStream(checkpoint, false))
            {
                var reader = new SaveReader(stream, Manager.Factory);
                reader.ReadHeader(); reader.ExpectCheck("GameSession.Begin");
                Require(reader.ReadInt() == SaveWriter.FormatVersion && reader.ReadString() == "dl010-generated-access",
                    "checkpoint has the expected session version and isolated game ID");
            }
            const string importSlot = "DesignLabAccessImport";
            SaveGameService.SetActiveGameID(importSlot);
            RequireAccessSaveRoot();
            string slot = Path.Combine(accessSaveRoot, importSlot); Directory.CreateDirectory(slot);
            using (var file = File.Create(Path.Combine(slot, "Quick.sav.gz")))
            using (var gzip = new GZipStream(file, CompressionMode.Compress)) gzip.Write(checkpoint, 0, checkpoint.Length);
            observations.Add(new { phase = phase + "-checkpoint-import", recipe, bytes = checkpoint.Length,
                boundary = "Verified raw checkpoint wrapped as Quick gzip in owned audit root; no owner save or preference is imported. Native boot C performs production load normalization." });
            var priorPlayer = Player;
            yield return Tap(Key.C); yield return Settled();
            Require(Player != priorPlayer && !((BootMenuController)Field(input, "_bootMenuController")).IsActive,
                "native Continue loads the experimental checkpoint");
            RequireAccessSaveRoot();
        }

        IEnumerator ResumeGeneratedAccess()
        {
            yield return ResumeVerifiedCheckpoint(accessFixture.checkpointFile, accessFixture.checkpointSha256, accessFixture, "access");
            Require(Manager.WorldSeed == accessFixture.seed && Zone.ZoneID == accessFixture.zone
                && Player.ID == accessFixture.playerId && input.TurnManager.TickCount == accessFixture.checkpointTick
                && At.X == accessFixture.approachX && At.Y == accessFixture.approachY,
                "loaded checkpoint preserves the exact seed, zone, player, tick and assisted approach");
            daggerId = accessFixture.daggerId; var dagger = FindOwned(daggerId);
            Require(dagger != null && dagger.BlueprintName == "Dagger", "loaded original dagger remains owned");
            Check("experimental_classic_checkpoint_resumed", Player.GetProperty(StartingBuildService.PropertyName) == "classic"
                && !DebugInvincibility.IsEnabled(Player));
            yield return RunGeneratedAccess(dagger);
        }

        IEnumerator RunGeneratedAccess(Entity dagger)
        {
            Require(Manager.WorldSeed == accessFixture.seed, "bootstrap uses the frozen recipe seed");
            var source = Zone;
            var address = WorldMap.FromZoneID(source.ZoneID);
            var plan = UndergroundLayoutPlan.Select(Manager.WorldSeed, source.ZoneID,
                Manager.WorldMap.GetBiome(address.x, address.y), Manager.WorldMap.GetPOI(address.x, address.y), Manager.Factory);
            Require(plan.IsOrdinaryColumn && plan.SurfaceBiome == BiomeType.Spread && ZoneTierPolicy.TierFor(source.ZoneID) == 5,
                "the recorded access zone is an ordinary tier5 Spread cave");
            hunter = source.GetReadOnlyEntities().Single(e => e.ID == accessFixture.hunterId && e.BlueprintName == accessFixture.hunterBlueprint
                && e.HasPart<HuntsBySoundPart>() && source.GetEntityPosition(e) == (accessFixture.hunterX, accessFixture.hunterY));
            var stair = source.GetReadOnlyEntities().Single(e => e.ID == accessFixture.stairId && e.HasPart<StairsUpPart>()
                && source.GetEntityPosition(e) == (accessFixture.stairX, accessFixture.stairY));
            var approach = source.GetCell(accessFixture.approachX, accessFixture.approachY);
            Require(At == approach && !approach.BlocksMovement(Player), "loaded player already occupies the recorded approach");
            string configuration = CaveConfiguration(), stairId = stair.ID, hunterId = hunter.ID;
            observations.Add(new { phase = "access-frozen-recipe", recipe = accessFixture, configuration,
                sourceResidents = CaveRoster(source), stairId, hunterId, originalDagger = daggerId,
                boundary = "Recipe comes from prior generated comparison; native execution does not search for a replacement encounter." });
            Check("access_generated_geometry_preserved", Zone == source && Zone.GetEntityCell(stair) == Zone.GetCell(accessFixture.stairX, accessFixture.stairY)
                && CaveConfiguration() == configuration && hunter.GetPart<HuntsBySoundPart>().Window == 1
                && hunter.GetPart<BrainPart>().Wanders && hunter.GetPart<BrainPart>().WandersRandomly);
            yield return Capture("access-01-generated-approach");

            Require(Diag.IsRecordEnabled("turn", "End"), "production player-turn diagnostics are enabled for paid-action observation");
            accessTrace = Diag.Snapshot(1).LastOrDefault().TraceId;
            Require(!string.IsNullOrEmpty(accessTrace), "paid-action observation has an existing diagnostic boundary");
            int startTick = input.TurnManager.TickCount, initialHp = Player.GetStatValue("Hitpoints");
            if (accessFixture.policy == "throw")
            {
                soundX = accessFixture.landingX; soundY = accessFixture.landingY;
                var landing = Zone.GetCell(soundX, soundY);
                Require(landing.IsVisible && SafeCell(Zone, landing), "recorded landing is currently visible and clear");
                var trace = ThrowTrajectory.Trace(Zone, Player, dagger, ThrowIntent.Ground(soundX, soundY), HandlingService.GetThrowRange(Player, dagger), true);
                Require(trace.RestCell == landing && trace.HitEntity == null, "visible native throw retains the recorded ground landing");
                yield return InventoryChoice(dagger, "throw", "access-02-original-dagger-menu", "ThrowTargeting");
                yield return SelectGroundAim(); var cursor = (WorldCursorState)Field(input, "_worldCursorState");
                for (int n = 0; cursor.X != soundX || cursor.Y != soundY; n++)
                {
                    Require(n < 100, "bounded native access aim");
                    yield return Tap(cursor.X < soundX ? Key.RightArrow : cursor.X > soundX ? Key.LeftArrow : cursor.Y < soundY ? Key.DownArrow : Key.UpArrow);
                }
                RequireGroundPreview(soundX, soundY); yield return Capture("access-03-native-throw-preview");
                RequireAccessReady(); yield return Tap(Key.Enter); yield return Settled(); AccessActionObserved("throw");
                var heard = hunter.GetPart<HuntsBySoundPart>();
                Check("access_policy_keeps_or_commits_original_dagger", FindOwned(daggerId) == null && Zone.GetEntityCell(dagger) == landing
                    && heard.SoundZoneID == Zone.ZoneID && heard.SoundX == soundX && heard.SoundY == soundY
                    && input.TurnManager.TickCount > startTick);
            }
            else Check("access_policy_keeps_or_commits_original_dagger", FindOwned(daggerId) == dagger && accessPaid == 0);
            yield return Capture("access-04-policy-outcome");

            int waits = 0;
            foreach (var point in accessFixture.route)
            {
                var next = Zone.GetCell(point.x, point.y);
                while (next.BlocksMovement(Player) && accessFixture.policy == "throw" && waits < 2
                    && Zone.GetEntityCell(hunter) == next && next.IsVisible)
                {
                    RequireAccessReady(); waits++; yield return Tap(Key.Period); yield return Settled(); AccessActionObserved("blocked-route-wait");
                }
                Require(!next.BlocksMovement(Player), "recorded route is blocked; do not replace a native move with forced movement or melee");
                RequireAccessReady(); yield return Tap(AccessDirection(next.X - At.X, next.Y - At.Y)); yield return Settled();
                AccessActionObserved("walk"); Require(At == next, "native movement reaches the recorded next route cell");
            }
            Check("access_native_route_reaches_generated_stair", At == Zone.GetEntityCell(stair)
                && Player.GetStatValue("Hitpoints") > 0 && accessPaid < AccessActionBudget);
            yield return Capture("access-05-real-stair-before-ascent");
            int ascentTick = input.TurnManager.TickCount;
            RequireAccessReady(); yield return TapAccessAscent(); yield return Settled(); AccessActionObserved("ascend");
            string destinationId = WorldMap.ToZoneID(address.x, address.y, address.z - 1);
            Check("access_native_ascent_changes_zone", Zone.ZoneID == destinationId && Zone != source
                && input.TurnManager.TickCount > ascentTick && Player.GetStatValue("Hitpoints") > 0);
            Require(Zone.ZoneID == destinationId && Zone != source, "the actual native ascent must reach the next depth");
            yield return Capture("access-06-actual-destination");
            string custody = AccessCustody(source);
            Check("access_original_weapon_custody_accounted", custody != null);
            observations.Add(new { phase = "access-outcome", recipe = accessFixture, actions = accessPaid, waits,
                beforeTick = startTick, afterTick = input.TurnManager.TickCount, initialHp, hp = Player.GetStatValue("Hitpoints"),
                destination = Zone.ZoneID, custody, sourceResidents = CaveRoster(source), sourceHunter = hunterId,
                limitation = "This run reaches the actual destination but does not itself compare alternative policies." });

            // The shared reload helper expects an observed hunter in the active
            // zone. After ascent this one remains in the source zone instead.
            hunter = null; int savedHp = Player.GetStatValue("Hitpoints");
            yield return SaveReload("access-07-restored-destination-and-custody");
            var restoredSource = Manager.GetZone(accessFixture.zone);
            Check("access_saved_destination_and_custody", Zone.ZoneID == destinationId && Player.GetStatValue("Hitpoints") == savedHp
                && AccessCustody(restoredSource) == custody && custody != null
                && restoredSource.GetReadOnlyEntities().Any(e => e.ID == stairId && e.HasPart<StairsUpPart>()));
        }

        void RequireAccessReady()
        {
            RequireAccessSaveRoot(); ObserveAccessPaidActions();
            Require(accessPaid < AccessActionBudget && Player.GetStatValue("Hitpoints") > 0
                && !CombatSystem.IsDeathHandled(Player) && Player.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true,
                "live unblocked player and remaining paid-action budget");
        }
        void AccessActionObserved(string action)
        {
            int before = accessPaid; ObserveAccessPaidActions();
            observations.Add(new { phase = "access-native-action", action, paidActions = accessPaid, snapshot = Snapshot() });
            Require(accessPaid > before, "native policy command pays at least one observed player turn");
            Require(accessPaid <= AccessActionBudget, "scheduler-paid blocked turns also count toward the sixteen-action limit");
        }
        void ObserveAccessPaidActions()
        {
            Require(Diag.IsRecordEnabled("turn", "End"), "player-turn diagnostic capture remains enabled");
            var records = Diag.Snapshot(Diag.BufferCapacity);
            int boundary = -1;
            for (int i = records.Count - 1; i >= 0; i--)
                if (records[i].TraceId == accessTrace) { boundary = i; break; }
            Require(boundary >= 0, "paid-action diagnostic boundary was not overwritten");
            for (int i = boundary + 1; i < records.Count; i++)
                if (records[i].Category == "turn" && records[i].Kind == "End" && records[i].ActorId == Player.ID) accessPaid++;
            accessTrace = records[records.Count - 1].TraceId;
        }
        void RequireAccessSaveRoot()
        {
            Require(!string.IsNullOrEmpty(SaveGameService.SaveRootOverride)
                && Path.GetFullPath(SaveGameService.SaveRootOverride) == accessSaveRoot
                && File.Exists(Path.Combine(Application.dataPath, "../.design-lab-verification")),
                "access witness still owns its isolated save root");
        }
        string AccessCustody(Zone source)
        {
            var owned = FindOwned(daggerId); var ground = source.GetReadOnlyEntities().Where(e => e.ID == daggerId).ToArray();
            if (accessFixture.policy == "direct") return owned != null && ground.Length == 0 ? "player:" + daggerId : null;
            if (owned != null || ground.Length != 1) return null;
            var cell = source.GetEntityCell(ground[0]);
            return cell == null ? null : "ground:" + source.ZoneID + ":" + cell.X + "," + cell.Y + ":" + daggerId;
        }
        static Key AccessDirection(int x, int y)
        {
            if (x == -1 && y == -1) return Key.Numpad7;
            if (x == 1 && y == -1) return Key.Numpad9;
            if (x == -1 && y == 1) return Key.Numpad1;
            if (x == 1 && y == 1) return Key.Numpad3;
            return Direction(x, y);
        }
        IEnumerator TapAccessAscent()
        {
            yield return new WaitForSecondsRealtime(.12f); keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift, Key.Comma)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            yield return new WaitForSecondsRealtime(.06f);
        }
    }
}
