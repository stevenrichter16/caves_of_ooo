using System;
using CavesOfOoo.Core;
using UnityEngine;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class GroveImprint
    {
        // Real rows, never floor decals. A single turned cuff crosses three
        // cells in worked country. Out in the fallow ground only chitin and
        // the odd toe come through the turf. The cache retains its own art.
        byte[] courses;

        void ShapeField(GrovelandsCompositionPlan p)
        {
            if (p.Formation != Formation.CompostingField || p.Field == null || p.BedCount==0) return;
            bool worked = p.Site.Layout is GroveLayout.Corridor or GroveLayout.Procession
                or GroveLayout.Threshold;
            Clearing = new Vector4(p.FocalX*W+W/2, p.FocalY*H+H/2, 4, worked ? 1 : 2);
            courses ??= new byte[Zone.Width * Zone.Height];
            Array.Fill(courses,byte.MaxValue);
            var rows = p.Field.Rows;
            var first = p.GetBed(0);
            int best = int.MaxValue, cuff = -1, sole = -1, bestToe = int.MaxValue;
            int offset = first.Width/3 + p.Roll(3,1,721)%4;
            foreach (var (x,y) in rows)
            {
                int stage = first.Contains(x,y) ? 0 : p.GetBed(1).Contains(x,y) ? 1 : 2;
                int bed = y*Zone.Width+x;
                int coin = p.Roll(x,y,721), streak = p.Roll(x/4,y,725);
                int color = worked || stage==0 && p.Roll(y,4,722)<40
                    ? stage : Min(2,stage+1);
                courses[bed] = (byte)CourseMark(color,coin,streak,x,y);
                if (stage!=0) continue;
                int score = Abs(x - first.X - offset) + Abs(y - p.FocalY + 3)*4;
                if (worked && score<best && rows.Contains((x-1,y)) && rows.Contains((x+1,y)))
                {
                    cuff = bed;
                    best = score;
                }
                score = Abs(x-first.X-first.Width+4) + Abs(y-p.FocalY-3)*3 + coin%5;
                if(score<bestToe) { bestToe=score; sole=bed; }
            }
            if (sole>=0 && (worked || p.Roll(1,4,724)<55)) courses[sole]=1;
            if (cuff>=0)
                for (int i=-1;i<=1;i++) courses[cuff+i]=(byte)(9+i);
        }

        static int CourseMark(int stage,int coin,int streak,int x,int y)
        {
            if (stage==2) return coin<18 ? 11 : streak<48 ? coin<38 ? 5 : 12 : coin<75 ? 7 : 15;
            if (stage==1)
            {
                if (coin<9) return streak<60 ? 3 : 6;
                return streak<32 ? (x+y)%3==0 ? 4 : 14 : coin<53 ? 5 : 15;
            }
            if (streak>70) return coin<45 ? 4 : coin<71 ? 14 : 2;
            return ((x+y*3+streak/20)%4) switch { 0=>0, 1=>13, 2=>14, _=>2 };
        }

        internal int Tilth(int x, int y)
        {
            int v = courses[x+y*Zone.Width];
            if (v!=byte.MaxValue) return v;
            // Later plantings do not inherit the original garment.
            return (x+y)%2==0 ? 2 : 14;
        }
    }
}
