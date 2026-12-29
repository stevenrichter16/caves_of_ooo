using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    internal enum CriticalTake : byte
    {
        None, ThroughCut, BellStroke, SplinterFan, Crosscut, GroundBreak,
        Heartwood, ReapingHook, HighSpray, Shatter, SnappedSinew
    }

    // Only committed, visible melee wounds enter this layer. The simulation
    // can have removed the victim by the time the blade reaches that cell.
    internal sealed partial class CriticalStrikeArt : System.IDisposable
    {
        readonly AnimatedEntityRenderer actors;
        readonly AnimationShuffle takes = new(unchecked(System.Environment.TickCount ^ 0x27e3a5),
            (int)CriticalTake.SnappedSinew);
        readonly List<Hit> active = new();
        readonly Stack<Hit> spare = new();
        WeatherPixels pixels;
        Zone zone;
        bool reduced;

        sealed class Hit
        {
            internal Cell From, At;
            internal Entity Target;
            internal string Strike;
            internal CriticalTake Take;
            internal Vector2 Center, Forward, Entry;
            internal int Dark, Body, Light;
            internal float Age;
            internal float Side => Forward.x < 0 ? -1 : 1;
            internal Vector2 Normal => new(-Forward.y, Forward.x);
            internal Vector2 Exit => Center + Forward * 5;
            internal Vector2 Out(float x, float y) => new(Side * x, y);
        }

        internal CriticalStrikeArt(AnimatedEntityRenderer actors) => this.actors = actors;

        internal CriticalTake Queue(Entity target, Cell from, Cell at, string strike)
        {
            var hit = spare.Count > 0 ? spare.Pop() : new Hit();
            hit.From = from;
            hit.At = at;
            hit.Target = target;
            hit.Strike = strike;
            hit.Age = -1;
            int pin = target.GetIntProperty("CriticalAnimationTake");
            hit.Take = (CriticalTake)(pin >= 1 && pin <= (int)CriticalTake.SnappedSinew ? pin : 1 + takes.Next());
            hit.Center = Center(at);
            hit.Forward = (hit.Center - Center(from)).normalized;
            int blood = MeleeImpact.Blood(target.GetTag("BloodColor", "&r"));
            (hit.Dark, hit.Body, hit.Light) = MeleeImpact.Surface(target) switch
            {
                ThrustMaterial.Metal => (0x543242, 0xe67e29, 0xffec91),
                ThrustMaterial.Bone => (0x442b27, 0xc49a6c, 0xffefcc),
                ThrustMaterial.Other => (0x273143, 0x88969c, 0xe1f2e9),
                _ when blood == 0xaa1825 => (0x490c22, blood, 0xff4332),
                _ => ((blood & 0xfefefe) >> 1, blood, ((blood & 0xfefefe) >> 1) + 0x766555)
            };
            active.Add(hit);
            return hit.Take;
        }

        static Vector2 Center(Cell c) => new(c.X * 16 + 8, c.Y * 24 + 12 - ArchwayArt.FootHeight(c));
        static bool Seen(Cell c) => c is { IsVisible: true, Explored: true };

        internal void Advance(Zone current, float delta)
        {
            if (active.Count == 0) return;
            if (SpellFxSettings.Mode == SpellFxMode.Off || !FlatPixelFallbackCatalog.IsCurrentGraph(current))
            {
                Clear();
                return;
            }
            zone = current;
            reduced = SpellFxSettings.Mode == SpellFxMode.Reduced;
            pixels?.Begin();
            for (int i = active.Count - 1; i >= 0; --i)
            {
                var h = active[i];
                if (h.At.ParentZone != current || !Seen(h.From) || !Seen(h.At))
                {
                    Release(i);
                    continue;
                }
                if (h.Age < 0)
                {
                    if (actors.WaitingForMeleeContact(h.Target, h.At) || actors.WaitingForSkillStrike(h.Strike))
                        continue;
                    h.Entry = h.Center + actors.MeleeContactOffset(h.Target, h.At, h.Forward);
                    h.Age = 0;
                }
                else h.Age += delta * SpellFxSettings.AnimationSpeed;
                if (h.Age >= .6f)
                {
                    Release(i);
                    continue;
                }
                pixels ??= new WeatherPixels(actors.transform, "Melee critical", AnimatedEntityRenderer.BodySortingOrder + 3);
                Paint(h);
            }
            pixels?.Submit();
        }

        void Release(int i)
        {
            var h = active[i];
            active.RemoveAt(i);
            h.At = h.From = null;
            h.Target = null;
            h.Strike = null;
            if (spare.Count < 8) spare.Push(h);
        }

        internal void Clear()
        {
            while (active.Count > 0) Release(active.Count - 1);
            pixels?.Hide();
            zone = null;
        }

        public void Dispose()
        {
            Clear();
            pixels?.Dispose();
        }

        // An extra check at the shoulders only. The point of entry, hilt,
        // feet and return to guard all stay on the original weapon clock.
        internal static Vector2 Reaction(MeleeImpact hit)
        {
            if (hit.Critical == CriticalTake.None || SpellFxSettings.Mode == SpellFxMode.Off)
                return Vector2.zero;
            float t = InverseLerp(hit.Contact, hit.Guard, hit.Progress);
            float side = hit.Direction.x < 0 ? -1 : 1;
            float kick = SmoothStep(0, 1, t / .15f) * (1 - SmoothStep(0, 1, InverseLerp(.32f, .92f, t)));
            var pose = hit.Critical switch
            {
                CriticalTake.ThroughCut => new Vector2(2.4f, -.4f),
                CriticalTake.BellStroke => new Vector2(1.4f, 1.2f),
                CriticalTake.SplinterFan => new Vector2(.8f, 2),
                CriticalTake.Crosscut => new Vector2(2 - 3 * t, -1.4f),
                CriticalTake.GroundBreak => new Vector2(-.4f, -2.8f),
                CriticalTake.Heartwood => new Vector2(-1.4f, -1.6f),
                CriticalTake.ReapingHook => new Vector2(2.6f, 1 - 4 * t),
                CriticalTake.HighSpray => new Vector2(-.9f, 1.6f),
                CriticalTake.Shatter => new Vector2(2, -1.8f),
                CriticalTake.SnappedSinew => new Vector2(1 - 5 * t, -.7f),
                _ => Vector2.zero
            };
            pose.x *= side * (hit.North ? .5f : 1);
            return pose * kick;
        }
    }
}
