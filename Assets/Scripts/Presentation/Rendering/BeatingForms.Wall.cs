namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingForms
    {
        const int Adobe=0xd7845c, Render=0xdd9565, Bleach=0xf9d39a, DryFace=0xb3614c,
            DustFace=0x934440, Pressed=0x753643, JointLight=0xf2b77d,
            CutFace=0xae6151, EdgeShade=0x5a2f41;

        internal enum WallWear { Plain, Salt, Scoured }

        // The dry line of old salt runs up the joints. Inland a drift
        // rests against the foot. Never change the silhouette of the wall.
        internal void ExposedWall(int mask,int v,WallWear wear)
        {
            Ashlar(mask,v&3,false);
            bool side=(mask&4)!=0;
            int start=(mask&8)!=0?0:2, end=(mask&2)!=0?16:14;
            if(wear==WallWear.Salt)
            {
                for(int i=0;i<Pixels.Length;i++)
                    Pixels[i]=Pixels[i] switch
                    {
                        Render=>0xe9c096, Adobe=>0xd6a483, JointLight=>0xf5d3a6,
                        Bleach=>0xffebc4, DryFace=>0xaf786a, DustFace=>0x955f58,
                        CutFace=>0xb18275, _=>Pixels[i]
                    };
                if(side)
                {
                    int seam=6+4*v;
                    Row(2,seam+1,11,0xffedc6);
                    if(v>=2)return;
                    Row(3,seam+2,6,0xf9dbb7);
                    Rect(2,seam-1,2,3,0xf9dbb7);
                    P(4,seam-2,0xffedc6);P(12,seam-1,0xe2bbb3);
                    return;
                }
                for(int x=start;x<end;x++)
                {
                    int u=v*16+x;
                    int height=u<29 ? (u+4)/9 : (67-u)/10;
                    if(height==0 || u is 38 or 39)continue;
                    Rect(x,20-height,1,height,0xc9917c);
                    P(x,20-height,u<17 || u>42 ? 0xd5aa91 : 0xf4dbb4);
                }
                if(v==1)
                {
                    Row(3,17,6,0xe9cfad);Rect(5,16,2,3,0xf7d7b2);
                    P(6,15,0xe2bbb3);P(8,19,0xd69982);
                }
            }
            else if(wear==WallWear.Scoured)
            {
                // A few undercut edges on the windward cap. Keep the
                // returns in large pieces and the mortar readable.
                if(side)
                {
                    int seam=6+4*(v&3);
                    Row(2,seam,4,0xb47355);
                    Row(3,seam+1,4,0xe2a16d);
                    if((v&3)==1)
                    {
                        Row(3,seam+2,3,JointLight);P(6,seam+2,Bleach);
                        P(2,seam+3,JointLight);P(10,seam-1,0xb47355);
                    }
                    return;
                }
                if((v&3)==1)
                {
                    Row(4,9,3,CutFace);P(5,8,Baked);
                    Row(6,8,2,JointLight);P(9,7,JointLight);
                }
                Row(start,21,end-start,0x823f3c);
                if((mask&10)==0)return; // Keep the full end of a door jamb.
                for(int x=0;x<16;x++)
                {
                    int u=v*16+x;
                    int h=DriftHeight(u,mask);
                    if(h==0)continue;
                    int top=24-h;
                    P(x,top-1,0x693b39);
                    for(int y=top;y<24;y++)P(x,y,DriftInk(u,y-top));
                    if(u is 6 or 12 or 25 or 26 or 48 or 59 or 85 or 96 or 111)
                        P(x,top-2,0xd89768);
                }
            }
        }

        // One irregular slip face, with a shorter pocket at the other end
        // of the course. The wind flattens the long tail. End the drawing
        // inside each disclosed return, even if a single block survives.
        internal static int DriftHeight(int u,int mask)
        {
            int h=u switch
            {
                <3=>0, <7=>1, <10=>2, <12=>3, <14=>4, <16=>6,
                <19=>8, <24=>9, <29=>8, <32=>7, <39=>6, <44=>5,
                <48=>4, <55=>3, <60=>2, <66=>1, <82=>0,
                <87=>1, <95=>2, <99=>3, <103=>4, <109=>3,
                <114=>2, <123=>1, _=>0
            };
            int x=u&15;
            if((mask&8)==0)h=System.Math.Min(h,Falloff(x));
            if((mask&2)==0)h=System.Math.Min(h,Falloff(15-x));
            return h;

            static int Falloff(int distance)=>distance switch
            {
                0=>0,<4=>1,<6=>2,<8=>3,8=>4,9=>5,<12=>6,12=>7,13=>8,_=>9
            };
        }

        // The light rolls off across the crest. A short, steeper slip
        // face turned away from the light meets the flatter blown tongue.
        internal static int DriftInk(int u,int depth)
        {
            if(depth==0 && (u is >=16 and <=23 or 26 or 32 or 33 or 99 or 100))
                return 0xffda9c;
            if(depth<=1 && u is >=13 and <=42 or >=95 and <=105)return 0xf5bd7f;
            if(u>=66)return depth>2 && u>100 ? 0xbe714f : u<89 ? 0xc97e52 : 0xdf985c;
            if(depth==0 && u is 10 or 11 or 12 or 46 or 47 or 48 or 49 or 55)return 0xefb372;
            if(u<20+depth && u<36)
            {
                if(u is >=14 and <=17 && depth==4)return 0xd08051;
                return u<13+depth ? 0xb2684c : 0xd78a55;
            }
            if(u+depth is >=37 and <=41 && depth is 3 or 4)return 0xf4b979;
            if(u>=48)return u+depth>56 ? 0xc57e58 : 0xdf995c;
            return depth<5 ? 0xe9a36a : 0xde9562;
        }

        // Original wall footprint, with the top running into the next
        // disclosed member. The broad return is an exposed bed of stone,
        // never a run of fronts (which reads as stairs from the south).
        internal void Ashlar(int mask,int v,bool grey)
        {
            Clear();
            bool north=(mask&1)!=0, east=(mask&2)!=0, south=(mask&4)!=0, west=(mask&8)!=0;
            int top=north?0:2,end=south?24:10;
            int l=west?0:1,r=east?16:15;
            Rect(0,top,16,end-top,Render);

            // A light coat remains on the sunward side. Pairs of scored
            // lines go across a full return, never following every tile.
            if(south || north)
            {
                Rect(1,top,2,end-top,JointLight);
                Rect(11,top,4,end-top,Adobe);
                if(south)
                {
                    int seam=6+v*4;
                    Row(l,seam,r-l,CutFace);
                    Row(l,seam+1,r-l-1,JointLight);
                    Row(l+1,seam+1,3,Bleach);
                    if(v==2)
                    {
                        Line(12,seam,8,seam-3,CutFace);
                        Line(12,seam-1,9,seam-3,JointLight);
                        Row(4,5,3,Adobe);Row(5,6,2,JointLight);
                        P(12,seam-2,CutFace);
                    }
                    if(v==0 || v==3)
                    {
                        int y=v==0?14:2;
                        Rect(4,y,1,6,Adobe);Rect(5,y+1,1,4,JointLight);
                        Row(8,y+1,3,JointLight);P(9,y+2,Adobe);
                    }
                }
                else
                {
                    Row(12,3,3,CutFace);
                    Row(11,4,3,JointLight);
                }
            }
            if(!north)
            {
                Row(0,2,16,Joint);
                Row(l,3,r-l,Bleach);
                if(v!=3)
                {
                    int a=4+v*3;
                    P(a,3,CutFace);P(a+1,3,Adobe);
                    Row(a,4,2,JointLight);
                }
            }

            if(!south)
            {
                // A rebate on the underside, the first large dressed
                // course, staggered smaller blocks below and a dark foot.
                Row(0,8,16,JointLight);Row(0,9,16,Adobe);
                Row(0,10,16,EdgeShade);Row(0,11,16,Pressed);
                Rect(0,12,16,4,DryFace);
                Row(0,16,16,EdgeShade);
                Row(0,17,16,Baked);Rect(0,18,16,3,DustFace);
                Row(0,21,16,Pressed);Row(0,22,16,Joint);
                Row(0,23,16,Joint);
                int joint=3+3*v;
                Row(joint-2,9,4,CutFace);
                if(!north || v==1)
                {
                    int j=joint+(v==3?-1:1);
                    Line(j,4,j,8,CutFace);
                    Line(j+1,5,j+1,8,JointLight);
                    P(j,9,Pressed);
                }
                Rect(joint,12,1,4,EdgeShade);
                Row(joint+1,12,3,Adobe);P(joint+1,13,Baked);
                if(v==1)
                {
                    Row(2,13,3,Adobe);Row(3,14,2,Baked);
                    Row(10,8,4,Bleach);P(10,9,JointLight);
                }
                if(v==2)
                {
                    // Save the last trace of glaze for a broken end.
                    // Isolated cistern posts keep the color of bare stone.
                    if(west!=east && !north)
                    {
                        int a=west ? 10:2;
                        Row(a,13,4,0x78464a);
                        Row(a+1,13,2,0x60716c);P(a,14,0xa88f6a);
                    }
                    else
                    {
                        Row(1,13,5,Baked);P(6,14,CutFace);
                    }
                    Row(4,7,3,Adobe);Row(6,6,2,CutFace);
                }
                int heel=v switch { 0=>12,1=>10,2=>5,_=>7 };
                Rect(heel,17,1,4,EdgeShade);P(heel+1,17,Render);
                if(v==3)
                {
                    P(13,15,EdgeShade);P(12,15,Baked);
                    Rect(heel+1,20,4,2,Pressed);Row(heel+2,18,2,DryFace);
                    Row(4,17,2,Render);
                }
                if(v!=0)Row(2+v*2,22,4,EdgeShade);
            }

            if(!west)
            {
                Rect(0,top,1,24-top,Joint);
                Rect(1,top+1,1,end-top-1,Bleach);
                if(!south)
                {
                    Rect(1,10,1,11,EdgeShade);Row(1,12,2,Baked);
                    Row(1,17,2,Adobe);
                }
            }
            if(!east)
            {
                Rect(15,top,1,24-top,Joint);
                Rect(14,top+1,1,end-top-1,Pressed);
                if(!south)Rect(14,10,1,12,EdgeShade);
                if(south && v!=0)Row(12,10+v*2,2,CutFace);
            }
            if(!north && !east && v==2) { P(13,3,CutFace);P(14,3,Joint); }
            if(!north && !west && v==3) { P(1,3,Joint);P(2,3,CutFace);P(3,4,Bleach); }

            if(!grey)return;
            for(int i=0;i<Pixels.Length;i++)
                Pixels[i]=Pixels[i] switch
                {
                    0 => 0, Joint=>0x2c2535, EdgeShade=>0x463643, Pressed=>0x554250,
                    DustFace=>0x625357, DryFace=>0x7b6761, CutFace=>0x766269,
                    Baked=>0x93796d, Adobe=>0x9b8677, Render=>0xada18a,
                    JointLight=>0xc7b89c, Bleach=>0xe9d3ae,
                    0xa88f6a=>0xbbad8c, _=>0x635361
                };
        }
    }
}
