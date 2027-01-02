using System;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        // The address selects a family of fabrics. Only a disclosed physical
        // cell selects a piece. Do not infer intact walls, occupants or a pan
        // from the composition plan.
        const int Plaza=0, MendedRoad=80, Warp=176, Swag=256, Stanchion=320, SeamWall=336,
            Unfurled=352, GuestChest=356, Balance=358, Fresh=362, SpringBox=364, UsedBox=369,
            SaltEdge=384, Seawater=400, SaltCake=404, DryPan=405, Flue=410,
            Lantern=414, BedRug=418, RushSeat=423, Provision=424, SaltTent=428, WaterCask=429, LampScuff=430;

        void SetWellmeet(int worldSeed)
        {
            var plan=WellmeetCompositionPlan.Create(WellmeetCompositionPlan.ZoneID,worldSeed);
            shelters=new Shelter[plan.Tents.Count];
            for(int i=0;i<shelters.Length;i++)
            {
                var t=plan.Tents[i];
                shelters[i]=new Shelter(t.X,t.Y,t.Width,t.Height,t.DoorX,t.DoorY,i);
            }
        }

        int WorkAt(int x,int y)
        {
            for(int i=0;i<shelters.Length;i++)
            {
                var t=shelters[i];
                if(x>=t.X && x<t.X+t.W && y>=t.Y && y<t.Y+t.H)return i;
            }
            return -1;
        }

        int ShelterGround(SeenTerrain kind,int x,int y,int mask)
        {
            if(counter)return kind switch
            {
                SeenTerrain.StoreFloor=>CounterPaving(x,y),
                SeenTerrain.FreightLane or SeenTerrain.FrontierDust=>WornTurn(x,y),
                _=>-1
            };
            if(vault)return kind==SeenTerrain.Sand?SaltYard(x,y):-1;
            if(firstTent)return OathGround(kind,x,y,mask);
            if(kind==SeenTerrain.GuestWall)return ClothForm(x,y,mask);
            if(kind==SeenTerrain.GuestRoom)
            {
                int site=WorkAt(x,y);
                if(site<0)return -1;
                // A rug has a woven border at its original extent. Seeing
                // less of it should never sew a new border around the view.
                var room=shelters[site];
                int cloth=(y>room.Y+1?1:0)|(x<room.X+room.W-2?2:0)
                    |(y<room.Y+room.H-2?4:0)|(x>room.X+1?8:0);
                return Warp+16*room.Job+cloth;
            }
            if(kind is not (SeenTerrain.Sand or SeenTerrain.GuestLane))return -1;
            if(x>=35 && x<=45 && y>=9 && y<=15)return Plaza+(y-9)*11+x-35;
            // Worn blue chips lead toward the guest court. Where a real road
            // crosses them, keep the underlying road material visible.
            int start=shelters[0].EntryX+6;
            if(x>=start && x<35 && y is 11 or 12)
                return MendedRoad+(kind==SeenTerrain.Sand?0:32)+(y-11)*16+34-x;
            return -1;
        }

        int ClothForm(int x,int y,int mask)
        {
            int i=WorkAt(x,y);
            if(i<0 || mask is not (5 or 10))return Stanchion+mask;
            var t=shelters[i];
            if(mask==5)
                return SeamWall+(x==t.X?0:4)+(y-t.Y)%4;
            int left=t.X,right=t.X+t.W-1;
            if(t.EntryY==y)
            {
                if(x<t.EntryX)right=t.EntryX-2;
                else left=t.EntryX+2;
            }
            int span=right-left;
            if(x<=left || x>=right || span<2)return Stanchion+mask;
            int pieces=Math.Max(1,(span+1)/3);
            for(int k=0;k<pieces;k++)
            {
                int a=left+k*span/pieces,b=left+(k+1)*span/pieces;
                if(x==a || x==b)return Stanchion+mask;
                if(x<a || x>b)continue;
                // Each section is two to four tiles from peg to peg. Vary
                // fabric at real seams instead of stretching a panel sprite.
                int style=t.Job switch
                {
                    0 when k==0=>1,
                    2 when k==pieces-1=>2,
                    3 when k==1=>3,
                    4 when k==0=>4,
                    _=>0
                };
                return Swag+style*10+(b-a-1)*(b-a-2)/2+x-a-1;
            }
            return Stanchion+mask;
        }

        int ShelterFrames(int index,out float rate)
        {
            if(counter){rate=0;return 1;}
            if(firstTent && index>=Pledge && index<=GuestPennon && (index-Pledge)%4==0)
            {
                rate=4.1f+(index-Pledge)*.046f;
                return 4;
            }
            rate=index==Seawater?2.5f:4f;
            return index is Unfurled or Seawater?4:1;
        }

        void DrawWellmeet()
        {
            for(int k=0;k<77;k++)
            {
                AtLoom(Plaza+k);
                FountainWalk(k%11-5,k/11-3);
            }
            for(int i=0;i<64;i++)
            {
                AtLoom(MendedRoad+i);
                Porcelain(34-i%16,11+i/16%2,i>=32);
            }
            for(int job=0;job<5;job++)
            for(int m=0;m<16;m++)
            {
                AtLoom(Warp+job*16+m);
                Matting(job,m);
            }
            for(int style=0;style<5;style++)
            for(int n=2;n<=5;n++)
            for(int offset=1;offset<n;offset++)
            {
                AtLoom(Swag+style*10+(n-1)*(n-2)/2+offset-1);
                Catenary(style,offset,n);
            }
            for(int m=0;m<16;m++)
            {
                AtLoom(Stanchion+m);EndCap(m);
                AtLoom(SaltEdge+m);PanRim(m);
            }
            for(int k=0;k<8;k++)
            {
                AtLoom(SeamWall+k);SideCloth(k>=4,k%4);
            }
            OutfitWellmeet();
        }
    }
}
