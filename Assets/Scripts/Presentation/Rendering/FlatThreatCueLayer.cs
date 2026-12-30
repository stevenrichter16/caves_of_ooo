using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    // Pose the original tile and draw accents in its native pixel grid.
    // The shadow is below bodies. Talons, coils and spray pass in front.
    [DefaultExecutionOrder(-10)]
    public sealed partial class FlatThreatCueLayer : MonoBehaviour
    {
        public const int SortingOrder = 5;
        const int Hz = 24;
        const double Duration = .46;

        readonly List<SpriteRenderer> pool = new();
        readonly Dictionary<Entity, (Cell cell, Matrix4x4 pose, int wing, int side)> poses = new();
        readonly List<(Entity actor, Cell from, Entity victim, Cell at, WildAttack kind, double time,
            Cell launch, bool hit, bool poised, Entity quarry, bool lethal, int side)> actions = new();
        static FlatThreatCueLayer posing;
        Tilemap world;
        Func<Zone> zoneSource;
        Func<bool> activeSource;
        Sprite shadow;
        Material material;
        WeatherPixels ink;
        Zone observed;
        long frame = -1;
        int shown;
        bool drewInk;

        public int ShownCount => shown;
        internal static bool HasPoses => posing && posing.poses.Count > 0;

        internal static bool TryPose(Entity owner, Cell cell, out Matrix4x4 pose)
        {
            pose = Matrix4x4.identity;
            if (!posing || !posing.poses.TryGetValue(owner, out var sample) || sample.cell != cell) return false;
            pose = sample.pose;
            return true;
        }

        public void Init(Tilemap worldTilemap, Func<Zone> zone, Func<bool> isActive)
        {
            world = worldTilemap; zoneSource = zone; activeSource = isActive;
            shadow = Resources.Load<Sprite>("Sprites/Actors/threat_stoop_shadow");
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (shader != null) material = new Material(shader) { name = "Flat threat cues (Runtime)", hideFlags = HideFlags.DontSave };
            Bind();
        }

        void Bind()
        {
            WildAttackHooks.Played -= Capture;
            WildAttackHooks.Played += Capture;
            EntityVisualHooks.DamageCallback -= ConfirmDive;
            EntityVisualHooks.DamageCallback += ConfirmDive;
        }

        void OnEnable() { if (zoneSource != null) Bind(); }
        void OnDisable()
        {
            WildAttackHooks.Played -= Capture;
            EntityVisualHooks.DamageCallback -= ConfirmDive;
            Clear();
        }

        void Clear()
        {
            if (posing == this) posing = null;
            approaches.Clear(); previousApproaches.Clear(); flying = false;
            poses.Clear(); actions.Clear(); observed = null; frame = -1;
            ink?.Hide();
            for (int i = 0; i < shown; i++) pool[i].enabled = false;
            shown = 0;
        }

        static bool Body(Entity actor, Cell cell) => cell != null && cell.ShowsOccupant(actor)
            && cell.GetTopVisibleObject() == actor && !CombatSystem.IsDeathHandled(actor)
            && actor.GetStatValue("Hitpoints") > 0;

        void Capture(Entity actor, Cell at, WildAttack kind, Entity victim)
        {
            var zone = at.ParentZone;
            if (zone == null || zone != zoneSource?.Invoke() || activeSource?.Invoke() != true
                || !at.IsVisible || !at.Explored) return;
            var from = zone.GetEntityCell(actor);
            if (!Body(actor,from) || victim != null && !Body(victim,at)) return;
            Entity quarry = null;
            if (kind == WildAttack.Dive && actor.BlueprintName == "SkySari" && from.Level == WalkLevel.Ground)
            {
                quarry = actor.GetPart<StoopPart>()?.Quarry;
                if (quarry == null || zone.GetEntityCell(quarry) != at || !Body(quarry,at)) return;
            }
            if (observed != zone) { Clear(); observed = zone; }
            for (int i = actions.Count-1; i >= 0; --i)
                if (actions[i].actor == actor && actions[i].victim == victim) actions.RemoveAt(i);
            // The simulation has landed already. Start from the last hover
            // the player actually saw, never a hidden point on the map.
            Cell launch = null;
            int side = at.X < from.X ? -1 : 1;
            if (kind is WildAttack.Dive or WildAttack.Miss && poses.TryGetValue(actor,out var hover)
                && hover.cell != from && ClearFlight(hover.cell,at))
            {
                launch = hover.cell;
                if (hover.side != 0) side = hover.side;
            }
            bool poised = approaches.TryGetValue(actor, out var climb) && climb.from == launch &&
                climb.mark == at && climb.ready;
            approaches.Remove(actor);
            actions.Add((actor,from,victim,at,kind,Time.unscaledTimeAsDouble,launch,false,poised,quarry,false,side));
            frame = -1;
        }

        void LateUpdate() => Sync(false);
        public void Sync(bool force) => Present(Time.unscaledTimeAsDouble,force);

        internal void Present(double now, bool force)
        {
            var zone = zoneSource?.Invoke();
            if (zone == null || activeSource?.Invoke() != true) { Clear(); return; }
            if (observed != zone) { Clear(); observed = zone; }
            long next = (long)(now * Hz);
            if (!force && frame == next) return;
            frame = next;
            float time = (float)(next/(double)Hz);
            int previous = shown;
            bool hadFlight = flying;
            flying = false;
            shown = 0; poses.Clear(); drewInk = false;

            // Only this presentation can renew an approach. A second bird in
            // view cannot hold a hidden or absent bird at the top of its arc.
            (previousApproaches, approaches) = (approaches, previousApproaches);

            var birds = zone.GetReadOnlyEntitiesWithPart<StoopPart>();
            for (int i = 0; i < birds.Count; i++)
            {
                var bird = birds[i];
                var stoop = bird.GetPart<StoopPart>();
                if (!stoop.IsAloft || stoop.MarkZone != zone.ZoneID) continue;
                var cell = zone.GetCell(stoop.MarkX,stoop.MarkY,zone.LevelOf(bird));
                if (cell is not { IsVisible:true, Explored:true } || !stoop.Shadows(zone,cell.X,cell.Y)) continue;
                if (shadow) Place(shown++,cell,stoop.Countdown == 1,time);
                var from = zone.GetEntityCell(bird);
                if (Body(bird,from))
                {
                    float beat = Mathf.Sin(10*time);
                    if (bird.BlueprintName == "SkySari" && from.Level == WalkLevel.Ground)
                        ApproachMark(bird,from,cell,stoop.Countdown == 1,now,beat);
                    else Pose(bird,from,0,-3-beat,6*Mathf.Sin(4*time),1+.11f*beat,1-.06f*beat);
                }
            }
            for (int i = shown; i < previous; i++) pool[i].enabled = false;
            previousApproaches.Clear();

            for (int i = actions.Count-1; i >= 0; --i)
            {
                var a = actions[i];
                double age = now - a.time;
                bool eagle = a.victim == null && a.actor.BlueprintName == "SkySari" &&
                    a.from.Level == WalkLevel.Ground;
                // Only an early dodge uses a post-resolution approach. Release
                // the action together with the last visible recovery drawing.
                double end = eagle ? EagleDuration(a.kind,a.from,a.at,a.launch,a.poised)
                    : Duration + (a.launch == null ? 0 : Approach);
                if (age >= end || !a.at.IsVisible || !a.at.Explored ||
                    a.launch != null && age < Approach && !ClearFlight(a.launch,a.at) ||
                    zone.GetEntityCell(a.actor) != a.from || !Body(a.actor,a.from)
                    || eagle && a.kind == WildAttack.Miss && !RoomForWing(a.at)
                    || a.quarry != null && !AtMark(a.quarry,a.at,a.lethal)
                    || a.victim != null && (zone.GetEntityCell(a.victim) != a.at || !Body(a.victim,a.at)))
                    actions.RemoveAt(i);
                else if (a.victim == null)
                {
                    if (eagle)
                        EagleStrike(a.actor,a.from,a.at,a.kind,(float)age,a.launch,a.hit,a.poised,a.side);
                    else Dive(a.actor,a.from,a.at,a.kind,(float)age,a.launch);
                }
            }

            // The hold remains visible between turns and after loading a save.
            // A saved hold does not replay the initial bite.
            var holders = zone.GetReadOnlyEntitiesWithPart<GrapplePart>();
            for (int i = 0; i < holders.Count; i++)
            {
                var holder = holders[i];
                var from = zone.GetEntityCell(holder);
                if (!Body(holder,from)) continue;
                for (int dy=-1; dy<=1; dy++)
                for (int dx=-1; dx<=1; dx++)
                {
                    var at = zone.GetCell(from.X+dx,from.Y+dy,from.Level);
                    if (at == from || at is not { IsVisible:true,Explored:true }) continue;
                    var target = at.GetTopVisibleObject();
                    if (target?.GetEffect<GrappledEffect>() is not { Broken:false } grip || grip.GrapplerId != holder.ID
                        || !Body(target,at) || !GrappledEffect.CanHold(holder,target)) continue;
                    WildAttack kind = WildAttack.Seize;
                    float age = 1;
                    foreach (var a in actions)
                        if (a.actor == holder && a.victim == target) { kind = a.kind; age = (float)(now-a.time); break; }
                    Grip(holder,from,at,holder.GetPart<GrapplePart>().Drag,kind,age,time);
                }
            }
            if (poses.Count != 0) posing = this;
            else if (posing == this) posing = null;
            if (flying || hadFlight) FlightFrame = Time.frameCount;
            if (drewInk) ink.Submit(); else ink?.Hide();
        }

        void Place(int index, Cell cell, bool near, float time)
        {
            if (pool.Count <= index)
            {
                var go = new GameObject("ThreatCue") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                go.layer = gameObject.layer;
                var r = go.AddComponent<SpriteRenderer>();
                r.sortingOrder = SortingOrder;
                if (material != null) r.sharedMaterial = material;
                r.sprite = shadow;
                pool.Add(r);
            }
            var cue = pool[index];
            float angle = time * (near ? 4.4f : 2.8f);
            // Centre the warning on the ground. At chest height a standing
            // target can mask the whole silhouette, especially broad sprites.
            float radius = near ? 2.5f : 5;
            float spread = (near ? 1.3f : .97f) + .08f*Mathf.Sin(angle*3);
            cue.transform.position = Centre(cell.X,cell.Y) + new Vector3(
                Mathf.Round(radius*Mathf.Cos(angle)), ArchwayArt.FootHeight(cell)-8+Mathf.Round(.6f*radius*Mathf.Sin(angle)),0)/16;
            cue.transform.localRotation = Quaternion.Euler(0,0,angle*Mathf.Rad2Deg);
            cue.transform.localScale = new Vector3(spread,near ? 1 : .8f,1);
            cue.color = new Color(1,1,1,near ? 1 : .74f);
            cue.enabled = true;
        }

        Vector3 Centre(int x, int zoneY)
        {
            int tileY = Zone.Height - 1 - zoneY;
            if (world == null) return new Vector3(x + 0.5f, 1.5f*tileY + 0.75f, -zoneY * 0.001f - 0.4f);
            var cell = new Vector3Int(x, tileY, 0);
            Vector3 origin = world.CellToWorld(cell);
            Vector3 centre = origin + (world.CellToWorld(cell + new Vector3Int(1, 1, 0)) - origin) * 0.5f;
            centre.z = -zoneY * 0.001f - 0.4f;
            return centre;
        }

        void OnDestroy() => Dispose();

        internal void Dispose()
        {
            OnDisable();
            ink?.Dispose();
            ink = null;
            foreach (var r in pool) if (r != null) DestroyImmediate(r.gameObject);
            pool.Clear();
            if (material != null) DestroyImmediate(material);
        }
    }
}
