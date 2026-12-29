using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class RegionalAtmosphere
    {
        readonly List<(Cell cell, bool hive, int side, double start)> picks = new(4);

        void OnPicked(Cell cell, Entity actor, string product)
        {
            if (!active || !outside || cell.ParentZone != current || !cell.IsVisible || !cell.Explored) return;
            var at = current.GetEntityCell(actor);
            if (at == null || !at.ShowsOccupant(actor)) return;
            if (picks.Count == 8) picks.RemoveAt(0);
            picks.Add((cell, product == "Honeycomb", at.X < cell.X ? -1 : 1, -1));
        }

        void DrawPicks()
        {
            for (int i = picks.Count - 1; i >= 0; --i)
            {
                var (cell, hive, side, start) = picks[i];
                if (start < 0) picks[i] = (cell, hive, side, start = seconds);
                float t = (float)(seconds - start);
                int slot = (Zone.Height - 1 - cell.Y) * Zone.Width + cell.X;
                if (t >= (hive ? .9f : .55f) || !cell.IsVisible || !cell.Explored || exposure[slot].a == 0
                    || (current.GetCell(cell.X,cell.Y,WalkLevel.Upper) ?? current.GetCell(cell.X,cell.Y)) != cell)
                {
                    picks.RemoveAt(i);
                    continue;
                }
                int x = cell.X * W + 8;
                int y = cell.Y * H + 15 - (cell.Level == WalkLevel.Upper ? ArchwayArt.Lift : 0);
                if (hive) LiftComb(x,y,side,t);
                else TugSprig(x,y,side,t);
            }
        }

        void LiftComb(int x, int y, int side, float t)
        {
            float lift = Mathf.SmoothStep(0,1,t/.45f);
            int drop = y - R(11 * lift);
            int a = R(255 * Mathf.Clamp01((.66f-t)*6));
            // The thread narrows, breaks, then beads fall back toward the hive.
            if (t < .34f) Ink(x,drop,1,y-drop+1,0xf49521,218);
            else if (t < .56f) Dot(x,drop+R(250*(t-.34f)*(t-.34f)),0xffc033,a);
            int hand = x + side * R(7*Mathf.SmoothStep(0,1,(t-.32f)/.34f));
            Ink(hand-2,drop-4,5,5,0x873716,a);
            Ink(hand-3,drop-3,7,3,0xc36415,a);
            Ink(hand-2,drop-3,5,3,0xffbc21,a);
            Ink(hand-1,drop-4,3,1,0xffed97,a);
            Dot(hand-1,drop-2,0xc05918,a);
            Dot(hand+1,drop-3,0xd17113,a);
            Dot(hand,drop+1,0xffdb65,a);
            if (raining || band is DayBand.Dusk or DayBand.Dark) return;
            for (int j=0; j<4; j++)
            {
                float u = (t-.04f*j)/.78f;
                if (u <= 0 || u >= 1) continue;
                int d = (j & 1) == 0 ? -1 : 1;
                DrawBee(x + d * R((j < 2 ? 24 : 14)*u + 2*Mathf.Sin(10*u)),
                    y - R((j < 2 ? 10 : 22)*u + 3*Mathf.Sin(15*u+j)), d,
                    Mathf.Sin(41*u+j), R(255*FlightFade(u)));
            }
        }

        void TugSprig(int x, int y, int side, float t)
        {
            float pull = Mathf.SmoothStep(0,1,t/.2f);
            float release = Mathf.Clamp01((t-.2f)/.35f);
            int tip = side * R(4 * pull * (1-release) * Mathf.Cos(release*8));
            int a = R(255 * Mathf.Clamp01(2-2*release));
            for (int j=0; j<6; j++) Dot(x+R(j*tip/5f),y-j,0x5c461e,a);
            Ink(x+tip-3,y-6,3,2,0x416919,a);
            Ink(x+tip+1,y-5,3,2,0x88bb2d,a);
            Dot(x+tip-2,y-6,0xb0d74a,a);
            int fruit = x + side * R(4*pull + 5*release);
            int top = y - 6 - R(6*Mathf.Sin(release*2.6f));
            Ink(fruit-1,top,3,2,0x85222b,a);
            Ink(fruit-1,top-1,3,2,0xdf3130,a);
            Dot(fruit-1,top-1,0xffab68,a);
        }
    }
}
