using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    // One colony per disclosed wound, even when the combat action has
    // several targets. Keep the cell through a killing blow, never the corpse.
    internal sealed partial class MyceliumStrikeArt : System.IDisposable
    {
        readonly AnimatedEntityRenderer actors;
        readonly List<Colony> active = new();
        readonly Stack<Colony> spare = new();
        WeatherPixels roots, spores;
        Zone zone;
        bool reduced;
        uint sequence;

        internal MyceliumStrikeArt(AnimatedEntityRenderer actors) => this.actors=actors;

        internal void Queue(Entity target, Cell from, Cell to, MyceliumKind kind, MeleeStrikeProvenance stroke)
        {
            // A skill rider on the same wound is still one cut.
            if (stroke.ParentStrikeId != null)
                foreach (var earlier in active)
                    if (earlier.Target == target && earlier.Strike == stroke.ParentStrikeId &&
                        earlier.Kind == kind && earlier.Age < 0) return;

            zone = to.ParentZone;
            var c = spare.Count>0 ? spare.Pop() : new Colony();
            c.Target=target;
            c.At=to;
            c.From=from;
            c.Kind=kind;
            c.Strike=stroke.StrikeId;
            c.Age=-1;
            c.Seed=WeatherPixels.Mix(++sequence + (uint)(to.X*431 + to.Y*293));
            c.Center=Center(to);
            c.Forward=(c.Center-Center(from)).normalized;
            c.Edge=Vector2.zero;
            active.Add(c);
        }

        static Vector2 Center(Cell c) => new(c.X*16+8,c.Y*24+12-ArchwayArt.FootHeight(c));
        static bool Seen(Cell c) => c is { IsVisible:true, Explored:true };

        internal void Advance(float delta)
        {
            if (active.Count==0) return;
            if (SpellFxSettings.Mode==SpellFxMode.Off) { Clear(); return; }
            reduced=SpellFxSettings.Mode==SpellFxMode.Reduced;
            bool redraw=false;
            for (int i=active.Count-1; i>=0; --i)
            {
                var c=active[i];
                if (!Seen(c.At) || !Seen(c.From))
                {
                    Release(i);
                    redraw=true;
                    continue;
                }
                if (c.Age < 0)
                {
                    if (actors.WaitingForMeleeContact(c.Target,c.At) || actors.WaitingForSkillStrike(c.Strike)) continue;
                    c.Edge=actors.MeleeContactOffset(c.Target,c.At,c.Forward);
                    c.Build();
                    c.Age=0;
                    redraw=true;
                    continue;
                }
                int frame=FloorToInt(c.Age*30);
                c.Age+=delta*SpellFxSettings.AnimationSpeed;
                redraw |= FloorToInt(c.Age*30)!=frame;
                if (c.Age>c.Lifetime) { Release(i); redraw=true; }
            }
            if (!redraw) return;
            if (active.Count==0) { Clear(); return; }
            roots ??= new WeatherPixels(actors.transform,"Mycelium • growth",2);
            spores ??= new WeatherPixels(actors.transform,"Mycelium • spores",AnimatedEntityRenderer.BodySortingOrder+1);
            roots.Begin();
            spores.Begin();
            foreach (var c in active) if (c.Age>=0) Paint(c);
            roots.Submit();
            spores.Submit();
        }

        void Release(int i)
        {
            var c=active[i];
            active.RemoveAt(i);
            c.At=c.From=null;
            c.Target=null;
            c.Strike=null;
            c.Threads.Clear();
            c.Tips.Clear();
            if (spare.Count<8) spare.Push(c);
        }

        internal void Clear()
        {
            while (active.Count>0) Release(active.Count-1);
            roots?.Hide();
            spores?.Hide();
            zone=null;
        }

        public void Dispose()
        {
            Clear();
            roots?.Dispose();
            spores?.Dispose();
        }
    }
}
