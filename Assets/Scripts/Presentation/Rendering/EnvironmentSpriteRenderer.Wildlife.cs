using CavesOfOoo.Core;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    public partial class EnvironmentSpriteRenderer
    {
        // One short response per visible body. An interrupted action never follows
        // a creature into a different cell or resumes on returning to the zone.
        struct Response
        {
            internal Cell At;
            internal WildlifeGesture Kind;
            internal float Start;
            internal int Side;
        }
        readonly Dictionary<Entity, Response> responses = new();
        readonly List<Entity> finishedResponses = new();
        WildlifePose wildArt;
        FieldBehaviorArt fieldArt;

        Tile IdleBehavior(StaticAfflictionBody body, int step, bool free)
        {
            var owner = body.Owner;
            if (!free || responses.ContainsKey(owner) || !PresentAt(owner, body.Cell) ||
                owner.GetPart<BrainPart>() is not { Target: null, InConversation: false } ||
                owner.HasEffect<ParalyzedEffect>() || owner.HasEffect<FrozenEffect>() ||
                LimbSilhouette.Missing(owner) != 0)
            {
                body.Watch.Break();
                return null;
            }
            bool bank = body.Sheet == "Riverwarden" && !InShallows(body.Cell);
            int frame = body.Watch.Sample(body.Cell, step, owner.GetIntProperty("WildlifeStudy"), bank);
            int row = body.Watch.CloseRow(body.Sheet, ref frame);
            return fieldArt.Pose(body.Sheet, frame, _peatWorks?.Step ?? 0, row);
        }

        internal bool SpinningWheel(Sprite sprite, Rect rect) =>
            fieldArt != null && fieldArt.SpinningWheel(sprite, rect);

        static bool InShallows(Cell cell)
        {
            var zone = cell.ParentZone;
            foreach (var occupant in cell.Objects)
                if (occupant.HasPart<LiquidPoolPart>()) return OpenPool(zone, cell, occupant);
            var state = zone.TileState.Get(cell.X,cell.Y);
            return state is { Cold: 0 } && FlatPixelStumpMaterialsCatalog.PermanentWater(state);
        }

        WeatherPixels litter;
        float wildlifeTime;
        int wildlifeFrame = -1;
        bool hadThreat;
        internal SharedWoundArt Filaments;

        // The combat event arrives before damage, even for a miss. Read
        // the two occupied cells here. Never turn an actor to point at a
        // hidden target, write to RenderPart or start another simulation act.
        void OnWildlifeAttack(Entity actor, Entity target, Zone zone)
        {
            if (!RenderingEnabled || !FlatPixelGreyboxEnabled || !enabled || actor == null ||
                target == null || zone == null || zone != foliageZone || fieldArt == null) return;
            var at = zone.GetEntityCell(actor);
            if (!PresentAt(actor, at)) return;
            var pos = new Vector3Int(at.X, Zone.Height - 1 - at.Y, 0);
            if (!_staticAfflictionBodies.TryGetValue(pos, out var body) || body.Cell != at || body.Owner != actor)
            {
                // A paid step can be followed by melee before the destination
                // is repainted. Only trust a recorded visible departure.
                if (!_tileWalks.TryGetValue(actor, out var walk) || walk.Cell != at ||
                    walk.Departure is not { } old || old.Owner != actor ||
                    old.Cell is not { IsVisible: true, Explored: true }) return;
                body = old;
            }
            if (body.Watch == null || body.StrikeRow < 0) return;
            var other = zone.GetEntityCell(target);
            if (other is not { IsVisible: true, Explored: true } || other.Level != at.Level ||
                !other.ShowsOccupant(target) || other.GetTopVisibleObject() != target) return;
            int dx = other.X - at.X, dy = other.Y - at.Y;
            if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != 1) return;
            body.Watch.Break();
            if (dx != 0 && body.Watch.HasProfile)
                body.Watch.Face(body.Profile, dx < 0 ? EntityVisualFacing.West : EntityVisualFacing.East);
            BeginStrike(body, at, target, other);
            _lastAfflictionStep = -1;
            _bodyFrame = -1;
        }

        void OnFeeding(Entity actor, Entity target, Zone zone)
        {
            if (actor == null || target == null || zone != foliageZone || zone == null) return;
            if (target.HasPart<FieldHarvestPart>() && actor.HasPart<SpreadGrazerPart>())
                OnWildlife(actor,zone,WildlifeGesture.Graze,target);
            else if (actor.HasPart<SpreadPredatorPart>() && (target.HasTag("Corpse") ||
                target.BlueprintName is "RawMeat" or "DriedMeat"))
                OnWildlife(actor,zone,WildlifeGesture.Tear,target);
        }

        static bool PresentAt(Entity actor, Cell at) => at is { IsVisible:true, Explored:true }
            && at.Level == WalkLevel.Ground && actor.SpatialZone == at.ParentZone
            && at.ParentZone.GetEntityCell(actor) == at && at.GetTopVisibleObject() == actor
            && actor.GetStatValue("Hitpoints",1) > 0 && !actor.HasTag("Corpse");

        void OnWildlife(Entity actor, Zone zone, WildlifeGesture gesture, Entity source)
        {
            if (!RenderingEnabled || !FlatPixelGreyboxEnabled || !enabled || actor == null ||
                zone == null || zone != foliageZone) return;
            var at = zone.GetEntityCell(actor);
            if (!PresentAt(actor,at)) return;
            var origin = source == null ? null : zone.GetEntityCell(source);
            bool seen = origin is { IsVisible:true, Explored:true } && origin.ShowsOccupant(source);
            if (!seen && gesture is WildlifeGesture.Graze or WildlifeGesture.Tear) return;
            if (gesture == WildlifeGesture.Listen && responses.TryGetValue(actor,out var ear) &&
                ear.At == at && wildlifeTime-ear.Start < .32f) return;
            int dx = seen ? origin.X-at.X : 0, dy = seen ? origin.Y-at.Y : 0;
            float delay = gesture switch
            {
                WildlifeGesture.Emerge => .06f + ((at.X*17 + at.Y*7) % 6)*.03f,
                WildlifeGesture.Flare or WildlifeGesture.Bristle => .037f * Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dy)),
                _ => 0
            };
            responses[actor] = new Response
            {
                At = at, Kind = gesture, Start = wildlifeTime+delay, Side = System.Math.Sign(dx)
            };
            wildlifeFrame = -1;
        }

        internal Tile WildlifeFrame(Entity actor, Sprite source, bool flipped = false)
        {
            if (responses.Count == 0 || !responses.TryGetValue(actor,out var r) ||
                r.Kind == WildlifeGesture.Litter || wildlifeTime < r.Start || !PresentAt(actor,r.At)) return null;
            return (wildArt ??= new WildlifePose()).Frame(source,r.Kind,
                flipped ? -r.Side : r.Side,wildlifeTime-r.Start);
        }

        // Threat poses and feeding are sampled twice per affliction frame.
        // Force one last clean pose even if an effect ends between samples.
        bool AdvanceWildlife(float delta)
        {
            bool active = FlatThreatCueLayer.HasPoses || Filaments?.Reacting == true;
            if (!active && !hadThreat && responses.Count == 0) return false;
            wildlifeTime += delta;
            int frame = Mathf.FloorToInt(wildlifeTime*24);
            if (frame == wildlifeFrame && active == hadThreat) return false;
            hadThreat = active;
            wildlifeFrame = frame;
            if (responses.Count == 0) return true;
            litter?.Begin();
            foreach (var pair in responses)
            {
                var r = pair.Value;
                float age = wildlifeTime-r.Start;
                if (age >= .76f || !PresentAt(pair.Key,r.At))
                {
                    finishedResponses.Add(pair.Key);
                    continue;
                }
                if (age >= 0 && r.Kind is WildlifeGesture.Emerge or WildlifeGesture.Litter)
                    ScatterLeaves(r.At, age, r.Kind == WildlifeGesture.Litter);
            }
            foreach (var actor in finishedResponses) responses.Remove(actor);
            finishedResponses.Clear();
            litter?.Submit();
            return true;
        }

        void ScatterLeaves(Cell at, float age, bool hollow)
        {
            litter ??= new WeatherPixels(_overlayTilemap.transform.parent, "Disturbed litter", OverlaySortingOrder+1);
            int x = at.X*16+8, y = at.Y*24+21;
            for (int i=0; i<(hollow ? 9 : 4); i++)
            {
                int seed = at.X*13 + at.Y*23 + i*17;
                float t = age / (.36f+.042f*(seed%6));
                if (t >= 1) continue;
                int side = (seed&1)==0 ? -1 : 1;
                int dx = side * Mathf.RoundToInt(2 + (3+seed%3)*t*(2-t));
                int dy = Mathf.RoundToInt((hollow ? 7+seed%8 : 4+seed%7)*4*t*(1-t));
                var ink = (seed%3) switch
                {
                    0 => new Color32(211,167,76,242),
                    1 => new Color32(150,162,67,230),
                    _ => new Color32(123,77,42,240)
                };
                litter.Rect(x+dx,y-dy,1,1,ink);
                if ((i&1)!=0)
                {
                    int curl = Mathf.FloorToInt(t*5+i)%3-1;
                    litter.Rect(x+dx-side,y-dy+curl,1,1,new Color32(73,49,30,225));
                }
            }
        }

        void ClearWildlife()
        {
            _flatPixelGreybox?.CancelLanternVisits();
            responses.Clear();
            strikes.Clear();
            fieldArt?.Clear();
            wildlifeTime = 0;
            wildlifeFrame = -1;
            hadThreat = false;
            litter?.Hide();
        }

        void DisposeWildlife()
        {
            EntityVisualHooks.WildlifeCallback -= OnWildlife;
            EntityVisualHooks.AttackCallback -= OnWildlifeAttack;
            EntityVisualHooks.MeleeContactCallback -= OnWildlifeContact;
            EntityVisualHooks.DamageCallback -= OnWildlifeDamage;
            EntityVisualHooks.InteractionCallback -= OnFeeding;
            ClearWildlife();
            wildArt?.Dispose();
            fieldArt?.Dispose();
            strikeArt?.Dispose();
            litter?.Dispose();
        }
    }
}
