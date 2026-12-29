using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace CavesOfOoo.Rendering
{
    // A ward's four fans are the four live sections of the status. The combat
    // turn owns those bits. Presentation keeps the old fan until blade contact.
    internal sealed partial class SaintsLaceArt : System.IDisposable
    {
        sealed class Ward
        {
            internal Entity Owner;
            internal Cell FatalAt;
            internal int Mask;
            internal float CastAt = -10, Wilt = -1;
            internal readonly float[] Born = new float[4];
            internal readonly float[] Torn = new float[4];
            internal readonly bool[] Repair = new bool[4];
        }

        sealed class Cut
        {
            internal Ward Ward;
            internal Entity Source;
            internal Cell Cell;
            internal int Index;
            internal string Strike;
            internal bool Regrows;
        }

        readonly Transform grid;
        readonly AnimatedEntityRenderer actors;
        readonly List<Ward> wards = new();
        readonly List<Cut> cuts = new();
        readonly List<SaintsLaceEffect> found = new();
        WeatherPixels back, front;
        Zone zone;
        int membership, version, frame = -1;
        float now;

        internal SaintsLaceArt(Transform grid, AnimatedEntityRenderer actors)
        {
            this.grid = grid;
            this.actors = actors;
            SaintsLaceEffect.Cast += OnCast;
            SaintsLaceEffect.Broken += OnBreak;
            SaintsLaceEffect.Regrown += OnRegrow;
        }

        bool Visible(Entity owner, Zone where, out Cell at)
        {
            at = where?.GetEntityCell(owner);
            return where == zone && SpellFxSettings.Mode != SpellFxMode.Off &&
                at != null && at.ShowsOccupant(owner) && at.GetTopVisibleObject() == owner;
        }

        Ward Track(Entity owner, int mask, bool cast = false)
        {
            foreach (var ward in wards)
                if (ward.Owner == owner && ward.Wilt < 0 && !cast) return ward;
            var w = new Ward { Owner = owner, Mask = mask };
            if (cast) w.CastAt = now;
            for (int i=0; i<4; i++)
            {
                // Roots first, two side fans, then the crown over the hood.
                w.Born[i] = cast ? now + (i == 2 ? .06f : i == 0 ? .23f : .14f) : now-3;
                w.Torn[i] = -10;
            }
            wards.Add(w);
            return w;
        }

        void OnCast(Entity owner, Zone where)
        {
            if (where == null || where != zone) return;
            for (int i=wards.Count-1; i>=0; --i)
                if (wards[i].Owner == owner) Forget(i);
            Track(owner, SaintsLaceEffect.FullMask, Visible(owner,where,out _));
            frame = -1;
        }

        void OnBreak(Entity owner, Zone where, int index, int amount, Entity source)
        {
            if (where == null || where != zone) return;
            int mask = owner.GetEffect<SaintsLaceEffect>()?.Mask ?? 0;
            var w = Track(owner,mask | (1 << index));
            if (!Visible(owner,where,out var at)) { w.Mask &= ~(1 << index); return; }
            cuts.Add(new Cut { Ward=w, Index=index, Source=source, Cell=at,
                Strike=MeleeStrikeScope.Current.StrikeId });
            frame = -1;
        }

        void OnRegrow(Entity owner, Zone where, int index)
        {
            if (where == null || where != zone) return;
            var w = Track(owner,owner.GetEffect<SaintsLaceEffect>()?.Mask ?? 0);
            foreach (var cut in cuts)
                if (cut.Ward == w && cut.Index == index) { cut.Regrows=true; return; }
            Restore(w,index);
            frame = -1;
        }

        void Restore(Ward w, int i)
        {
            w.Mask |= 1 << i;
            w.Born[i] = Max(now,w.Torn[i]+.38f);
            w.Repair[i] = true;
        }

        internal bool HoldingBlock(Entity target, Cell cell)
        {
            if (!actors) return false;
            foreach (var cut in cuts)
                if (cut.Ward.Owner == target && cut.Cell == cell &&
                    actors.BeforeWardContact(cut.Source,target,cell)) return true;
            return false;
        }

        // Death removes the bearer before the next frame. Hold the visible
        // weave here, including a last frond already removed from the status.
        internal bool TornOnDeath(Entity victim, Cell cell)
        {
            if (cell == null || zone == null || cell.ParentZone != zone ||
                !Visible(victim,zone,out var at) || cell != at) return false;
            foreach (var w in wards)
            {
                if (w.Owner != victim || w.Wilt >= 0 || w.Mask == 0) continue;
                w.FatalAt=cell;
                frame=-1;
                return true;
            }
            return false;
        }

        static bool StillDisclosed(Ward w)
        {
            var cell=w.FatalAt;
            if (!cell.IsVisible || !cell.Explored) return false;
            var next=cell.GetTopVisibleObject();
            return next == null || next == w.Owner || !(next.HasTag("Creature") || next.HasTag("Player"));
        }

        void ResolveCuts()
        {
            for (int i=cuts.Count-1; i>=0; i--)
            {
                var c=cuts[i];
                var w=c.Ward;
                // A pulse from The Shared Wound can arrive well after the
                // initial strike. Keep the fan intact until that pulse lands.
                if (actors && (actors.WaitingForVisibleContact(w.Owner,c.Cell) ||
                    actors.WaitingForSkillStrike(c.Strike))) continue;
                w.Mask &= ~(1 << c.Index);
                w.Torn[c.Index] = now;
                if (c.Regrows && w.FatalAt == null) Restore(w,c.Index);
                cuts.RemoveAt(i);
                frame = -1;
            }
        }

        // The status index also covers restored saves and creatures entering
        // from another zone. A stride never requires rescanning all statuses.
        void Discover(Zone current)
        {
            if (current == zone && version == current.EntityVersion) return;
            version = current.EntityVersion;
            int next = current.GetPartMembershipVersion<StatusEffectsPart>();
            if (current == zone && membership == next) return;
            zone = current;
            membership = next;
            SaintsLaceEffect.Collect(zone,found);
            foreach (var ward in found) Track(ward.Owner,ward.Mask);
            found.Clear();
        }

        internal void Advance(Zone current, float elapsed)
        {
            if (SpellFxSettings.Mode == SpellFxMode.Off) current = null;
            if (zone != current) Clear();
            if (current == null) return;
            Discover(current);
            if (wards.Count == 0) return;
            now += elapsed*SpellFxSettings.AnimationSpeed;
            ResolveCuts();
            for (int i=wards.Count-1; i>=0; i--)
            {
                if (wards[i].FatalAt == null || StillDisclosed(wards[i])) continue;
                Forget(i);
                frame=-1;
            }
            int next = FloorToInt(now*30);
            if (next == frame) return;
            frame = next;
            back ??= new WeatherPixels(grid,"Saint's Lace • fans",2);
            front ??= new WeatherPixels(grid,"Saint's Lace • stitches",AnimatedEntityRenderer.BodySortingOrder+1);
            back.Begin();
            front.Begin();
            for (int i=wards.Count-1; i>=0; i--)
            {
                var w=wards[i];
                bool fatal=w.FatalAt != null;
                var at=w.FatalAt ?? zone.GetEntityCell(w.Owner);
                if (at == null) { Forget(i); continue; }
                if (w.Wilt < 0 && (fatal || !w.Owner.HasEffect<SaintsLaceEffect>()))
                {
                    bool pending=false;
                    foreach (var cut in cuts) if (cut.Ward == w) { pending=true; break; }
                    if (!pending && !(fatal && actors && actors.WaitingForVisibleContact(w.Owner,at))) w.Wilt=now;
                }
                if (w.Wilt >= 0 && now-w.Wilt > .74f) { Forget(i); continue; }
                if (!fatal && !Visible(w.Owner,zone,out _)) continue;
                var feet = new Vector2(at.X*16+8,at.Y*24+21-ArchwayArt.FootHeight(at));
                if (!fatal && actors && actors.TryGetWalkingAnchor(zone,w.Owner,out var world))
                {
                    var local=grid.InverseTransformPoint(world);
                    feet = new Vector2(Round(local.x*16),Zone.Height*24-Round(local.y*16)-3);
                    frame=-1;
                }
                Draw(w,feet);
            }
            back.Submit();
            front.Submit();
        }

        void Forget(int i)
        {
            for (int j=cuts.Count-1; j>=0; --j) if (cuts[j].Ward == wards[i]) cuts.RemoveAt(j);
            wards.RemoveAt(i);
        }

        internal void Clear()
        {
            back?.Hide();
            front?.Hide();
            cuts.Clear();
            wards.Clear();
            found.Clear();
            zone=null;
            frame=-1;
            now=0;
        }

        public void Dispose()
        {
            SaintsLaceEffect.Cast -= OnCast;
            SaintsLaceEffect.Broken -= OnBreak;
            SaintsLaceEffect.Regrown -= OnRegrow;
            Clear();
            back?.Dispose();
            front?.Dispose();
        }
    }
}
