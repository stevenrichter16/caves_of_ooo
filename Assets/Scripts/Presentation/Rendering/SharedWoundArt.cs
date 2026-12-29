using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    // One spoke per actual link. A hit at a leaf must cross its spoke before
    // entering the other spokes. These clocks never apply a second injury.
    internal sealed partial class SharedWoundArt : System.IDisposable
    {
        sealed class Spoke
        {
            internal Entity Root, Leaf;
            internal Cell From, To;
            internal float Born, Length, Fading = -1, Pulse = -10;
            internal bool Reverse, Live;
            internal readonly List<ThreadPixel> Ink = new(192);
            internal float Transit => .18f + Length*.0038f;
            internal float Growth => .42f + Length*.006f;
        }

        sealed class Wave
        {
            internal Entity Hit, Recipient;
            internal Cell Source, Destination;
            internal Spoke In, Out;
            internal string Strike;
            internal float Start = -1, Arrival;
            internal bool Applied;
        }

        readonly List<SharedWoundEffect> members = new(5);
        readonly List<Spoke> web = new(4);
        readonly List<Wave> waves = new(4);
        readonly Dictionary<Entity,float> seeds = new();
        readonly AnimatedEntityRenderer actors;
        readonly Transform grid;
        WeatherPixels mat, motes;
        Zone zone;
        float now;
        int lastFrame = -1;

        internal SharedWoundArt(Transform grid, AnimatedEntityRenderer actors)
        {
            this.grid = grid;
            this.actors = actors;
            SharedWoundEffect.Linked += Sow;
            SharedWoundEffect.Sending += Send;
            SharedWoundEffect.Echoed += Confirm;
        }

        internal bool Reacting => waves.Count > 0;

        static bool Seen(Cell at) => at is { IsVisible:true, Explored:true };

        static bool Shown(Entity e, Cell at) => Seen(at) && at.ShowsOccupant(e)
            && at.GetTopVisibleObject() == e;

        void Sow(Entity root, Zone where)
        {
            if (SpellFxSettings.Mode == SpellFxMode.Off || where == null || where != zone ||
                !Shown(root,where.GetEntityCell(root))) return;
            seeds[root] = now;
            lastFrame = -1;
        }

        Spoke Join(Entity root, Entity leaf, Cell from, Cell to)
        {
            foreach (var s in web)
            {
                if (s.Root != root || s.Leaf != leaf || s.Fading >= 0) continue;
                if (s.From != from || s.To != to) Trace(s,from,to);
                return s;
            }
            var arm = new Spoke { Root=root, Leaf=leaf, Born=seeds.TryGetValue(root,out float start) ? start : now-2 };
            Trace(arm,from,to);
            web.Add(arm);
            return arm;
        }

        void Send(Entity root, Entity hit, Entity recipient, Cell source, Cell destination)
        {
            if (SpellFxSettings.Mode == SpellFxMode.Off || zone == null ||
                source?.ParentZone != zone || destination?.ParentZone != zone ||
                !Shown(hit,source) || !Shown(recipient,destination)) return;
            var origin = root == hit ? source : zone.GetEntityCell(root);
            if (!Shown(root,origin)) return;
            waves.Add(new Wave
            {
                Hit=hit, Recipient=recipient, Source=source, Destination=destination,
                In=root==hit ? null : Join(root,hit,origin,source),
                Out=root==recipient ? null : Join(root,recipient,origin,destination),
                Strike=MeleeStrikeScope.Current.StrikeId
            });
            lastFrame = -1;
        }

        void Confirm(Entity root, Entity hit, Entity recipient, int loss, Cell source, Cell destination)
        {
            for (int i=waves.Count-1; i>=0; --i)
            {
                var wave = waves[i];
                if (wave.Applied || wave.Hit != hit || wave.Recipient != recipient ||
                    wave.Source != source || wave.Destination != destination) continue;
                if (loss <= 0) waves.RemoveAt(i);
                else
                {
                    wave.Applied = true;
                    recipient.GetPart<DamageFlashPart>()?.ConsumeRenderFlash();
                }
                return;
            }
        }

        internal bool Pending(Entity target, Cell cell)
        {
            foreach (var wave in waves)
                if (wave.Recipient == target && wave.Destination == cell &&
                    (wave.Start < 0 || now < wave.Arrival)) return true;
            return false;
        }

        internal bool Recoil(Entity target, Cell cell, out Matrix4x4 pose)
        {
            pose = Matrix4x4.identity;
            foreach (var wave in waves)
            {
                if (wave.Recipient != target || wave.Destination != cell || wave.Start < 0) continue;
                float t = now - wave.Arrival;
                if (t < 0 || t > .27f) continue;
                float jolt = Sin(PI*Clamp01(t/.135f)) - .32f*Sin(PI*Clamp01((t-.108f)/.162f));
                var origin = wave.Out?.From ?? wave.Source;
                float side = cell.X < origin.X ? -1 : 1;
                pose = Matrix4x4.TRS(new Vector3(side*Round(2*jolt),Round(jolt),0)/16f,
                    Quaternion.Euler(0,0,-side*11*jolt),new Vector3(1+.06f*jolt,1-.13f*jolt,1));
                return true;
            }
            return false;
        }

        void AdvanceWaves()
        {
            for (int i=waves.Count-1; i>=0; --i)
            {
                var w = waves[i];
                if (!w.Applied || !Seen(w.Source) || !Seen(w.Destination) || !Seen((w.Out ?? w.In).From) ||
                    w.Start >= 0 && now > w.Arrival+.42f)
                { waves.RemoveAt(i); continue; }
                if (w.Start >= 0 || actors && (actors.WaitingForMeleeContact(w.Hit,w.Source) ||
                    actors.WaitingForSkillStrike(w.Strike))) continue;
                w.Start = now;
                w.Arrival = now;
                if (w.In != null)
                {
                    w.In.Pulse = now;
                    w.In.Reverse = true;
                    w.Arrival += w.In.Transit;
                }
                if (w.Out != null)
                {
                    w.Out.Pulse = w.Arrival;
                    w.Out.Reverse = false;
                    w.Arrival += w.Out.Transit;
                }
                lastFrame = -1;
            }
        }

        internal void Advance(Zone current, float elapsed)
        {
            if (SpellFxSettings.Mode == SpellFxMode.Off) current = null;
            if (current != zone) { Clear(); zone=current; }
            if (zone == null) return;
            now += elapsed * SpellFxSettings.AnimationSpeed;
            AdvanceWaves();
            int frame = FloorToInt(now*30);
            if (lastFrame == frame) return;
            lastFrame = frame;
            SharedWoundEffect.Collect(zone,members);
            if (web.Count == 0 && members.Count == 0 && waves.Count == 0)
            { seeds.Clear(); return; }
            foreach (var s in web) s.Live = false;
            foreach (var link in members)
            {
                var root = link.Primary;
                var leaf = link.Owner;
                if (root == null || leaf == null || leaf == root) continue;
                var from = zone.GetEntityCell(root);
                var to = zone.GetEntityCell(leaf);
                if (Shown(root,from) && Shown(leaf,to)) Join(root,leaf,from,to).Live=true;
            }
            mat?.Begin();
            motes?.Begin();
            if (web.Count > 0)
            {
                // Static wildlife is painted at 3, animated bodies at 6.
                // Only the loose spores and impact drops pass in front.
                mat ??= new WeatherPixels(grid,"Shared Wound • mycelium",2);
                motes ??= new WeatherPixels(grid,"Shared Wound • spores",AnimatedEntityRenderer.BodySortingOrder+1);
            }
            for (int i=web.Count-1; i>=0; --i)
            {
                var s=web[i];
                if (!Seen(s.From) || !Seen(s.To) ||
                    !s.Live && (s.Root.HasEffect<SharedWoundEffect>() && !s.From.ShowsOccupant(s.Root) ||
                                s.Leaf.HasEffect<SharedWoundEffect>() && !s.To.ShowsOccupant(s.Leaf)))
                { web.RemoveAt(i); continue; }
                if (!s.Live && s.Fading<0 && !InFlight(s)) s.Fading=now;
                if (s.Fading>=0 && now-s.Fading>.74f) { web.RemoveAt(i); continue; }
                DrawThread(s);
                DrawEnd(s,false);
                bool first=true;
                for (int j=0; j<i; j++) if (web[j].Root == s.Root) { first=false; break; }
                if (first) DrawEnd(s,true);
            }
            foreach (var wave in waves)
                if (wave.Start >= 0 && now>=wave.Arrival) Burst(wave.Destination,now-wave.Arrival);
            mat?.Submit();
            motes?.Submit();
            if (web.Count == 0) seeds.Clear();
        }

        bool InFlight(Spoke s)
        {
            foreach (var wave in waves)
                if ((wave.In == s || wave.Out == s) && (wave.Start < 0 || wave.Arrival+.12f > now)) return true;
            return false;
        }

        internal void Clear()
        {
            mat?.Hide();
            motes?.Hide();
            zone=null;
            web.Clear();
            waves.Clear();
            seeds.Clear();
            members.Clear();
            lastFrame=-1;
            now=0;
        }

        public void Dispose()
        {
            SharedWoundEffect.Linked -= Sow;
            SharedWoundEffect.Sending -= Send;
            SharedWoundEffect.Echoed -= Confirm;
            Clear();
            mat?.Dispose();
            motes?.Dispose();
        }
    }
}
