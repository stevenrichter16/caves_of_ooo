using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class ArchwayArt
    {
        // A gust crossing a short, double-fastened work sail. The wind
        // lifts the first span, runs through the loose center and leaves
        // the last tassel pulling after the cloth has fallen quiet.
        internal static class TradeWind
        {
            const int Sweep=8;
            internal const int Count=2*Sweep+1;
            static readonly byte[] Frames=
                { 0,0,0,0,0,0,0,1,1,0,2,2,3,3,4,4,5,5,6,6,7,7,8,8,0,0,8,0,0,0,0,0 };

            internal static int Pose(int phase,float strength,float windX)
            {
                if(strength<.14f)return 0;
                int frame=Frames[phase&31];
                if(strength<.41f)
                    frame=frame switch { 2 or 3=>2, 4 or 5=>5, 6=>7, 7 or 8=>8, _=>0 };
                return frame>0 && windX<0 ? frame+Sweep : frame;
            }

            // Pass the bend between the woven diamonds. One pixel on
            // the stitching, three on the last free knot. Pin both ties.
            internal static int LiftAt(int x,int pose)
            {
                if(pose>Sweep){x=47-x;pose-=Sweep;}
                return pose switch
                {
                    1 when x>=17 && x<=22 => -1,
                    2 when x>=14 && x<=16 => 1,
                    3 when x>=14 && x<=22 => 1,
                    4 when x>=14 && x<=30 => 1,
                    5 when x>=17 && x<=30 => 1,
                    6 when x>=24 && x<=33 => 1,
                    7 when x>=31 && x<=33 => 1,
                    _=>0
                };
            }

            internal static int Swing(int x,int pose)
            {
                if(pose>Sweep)return -Swing(47-x,pose-Sweep);
                return pose switch
                {
                    2=>x<19 ? -1 : 0,
                    3=>x<19 ? 1 : 0,
                    4=>x<20 ? 2 : x<26 ? 1 : 0,
                    5=>x<22 ? 2 : x<30 ? 3 : 1,
                    6=>x<22 ? 0 : x<30 ? 2 : 3,
                    7=>x>=30 ? 2 : 0,
                    8=>x>=30 ? -1 : 0,
                    _=>0
                };
            }
        }

        void StationSail(Color32[] data,bool water)
        {
            if(peg==null)return;
            firstCloth=tiles.Count;
            clothTiles=new Tile[27];
            for(int j=0;j<9;j++)
            {
                int col=j%3,row=j/3;
                if(!Floor.TryGetValue((peg.X+col-1,peg.Y+1-row),out var deck))continue;
                var rect=deck.sprite.rect;
                var bank=new Painter(data,(int)rect.x/W+Columns*((int)rect.y/frameHeight),frameHeight);
                // The extra nine shaded floors are only revealed around
                // the passing traveler's feet. No live occupants are copied.
                var below=new Painter(data,firstCloth+27*TradeWind.Count+j,frameHeight);
                below.CopyFace(bank);
                below.CaravanSail(col,row,0,water,0,true);
                for(int pose=0;pose<TradeWind.Count;pose++)
                for(int damage=0;damage<3;damage++)
                {
                    var brush=new Painter(data,firstCloth+27*pose+9*damage+j,frameHeight);
                    brush.CopyFace(bank);
                    brush.CaravanSail(col,row,damage,water,pose);
                }
            }
            for(int k=0;k<clothTiles.Length;k++)clothTiles[k]=Frame();
        }
    }
}
