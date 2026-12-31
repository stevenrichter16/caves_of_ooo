namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        internal const int Salt=EastEnd, Bog=Salt+64, Elbow=Bog+64;
        private const int BankEnd=Elbow+16;

        private sealed partial class Painter
        {
            void DrawBank()
            {
                for (int mask=0;mask<16;mask++)
                {
                    for (int band=0;band<4;band++)
                    {
                        Start(Salt+16*band+mask,mask);
                        Basin(mask,band,true);
                        int floor=MineralBed+16*band+mask;
                        int turf=mask%MeadowCount;
                        Start(floor,turf);
                        Grass(turf);
                        Start(floor,mask);
                        if (band==2) Basin(mask,band,true);
                        else
                        {
                            groundMask=1;
                            FenSaltHollow(mask,band);
                            groundMask=0;
                            int exposed=band==0 ? DrySalt : band==1 ? LastBrine : DampSalt;
                            Start(exposed+mask,mask);
                            FenSaltHollow(mask,band);
                        }
                        Start(Bog+16*band+mask,mask);
                        Basin(mask,band,false);
                    }
                    Start(Elbow+mask,mask);
                    Copper(mask);
                }
            }

            // A cracked clay patch, open to the turf on two sides. A last
            // flask settles in the hollow. Surface film alone leaves just
            // a few damp grains. Both layers use the exact same contour.
            void FenSaltHollow(int mask,int band)
            {
                bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
                int mud=dusk ? 0x302e41 : 0x503f43;
                int clay=dusk ? 0x464157 : 0x695556;
                int damp=dusk ? 0x1f2e38 : 0x2a3734;
                int gray=dusk ? 0x60647a : 0x85836b;
                int flake=dusk ? 0x9398aa : 0xd9ce9f;
                int crack=dusk ? 0x181a29 : 0x2b2229;
                for(int y=0;y<H;y++)
                {
                    int end=System.Math.Min(n?24:y-2,s?24:21-y);
                    if (end<0) continue;
                    int hollow=end==0?4:end==1?2:end==2?1:0;
                    int left=2+hollow+(y>=5 && y<=8 ? -1 : y>=13 && y<=16 ? 1 : 0);
                    int right=13-hollow-(y>=7 && y<=11 ? 2 : y>=14 && y<=18 ? -1 : 0);
                    for(int x=0;x<W;x++)
                    {
                        int depth=System.Math.Min(end,System.Math.Min(x-left,right-x));
                        int mouth=System.Math.Min(y-7,16-y);
                        if (w) depth=System.Math.Max(depth,System.Math.Min(8-x,mouth));
                        if (e) depth=System.Math.Max(depth,System.Math.Min(x-8,mouth));
                        if (depth<0) continue;
                        Dot(x,y,depth==0 ? damp : depth==1 || N(7)==0 ? clay : mud);
                    }
                }

                // Fan a few angular scales out from the old high line.
                if (!w)
                {
                    Span(2,5,3,gray); Span(2,6,2,flake); Dot(1,8,gray);
                    Span(3,14,2,gray); Dot(2,15,flake); Dot(4,18,gray);
                }
                if (!e)
                {
                    Span(11,9,2,gray); Dot(11,10,flake);
                    Span(12,16,3,gray); Span(11,17,3,flake); Dot(13,18,gray);
                }
                Stroke(6,5,8,8,crack); Stroke(8,8,6,13,crack);
                Stroke(8,8,10,7,crack); Stroke(6,13,4,12,crack);
                Stroke(6,13,9,16,crack); Stroke(9,16,7,19,crack);
                Dot(7,10,clay); Span(9,15,2,clay);

                if (band==3)
                {
                    int film=dusk ? 0x406289 : 0x4c7a8a;
                    Span(4,8,2,film); Dot(7,15,film); Span(9,11,2,film);
                    Dot(10,11,dusk?0x7598ad:0x8eb9bc);
                }
                if (band!=1) return;
                int deep=dusk ? 0x132d47 : 0x233f59;
                int pool=dusk ? 0x316d91 : 0x437e9c;
                int sky=dusk ? 0x8fc9dc : 0xb7dedd;
                // The last water settles into an oblique fissure. Leave a
                // broken horizontal glint by either boot and a pixel of
                // grass between unconnected beds.
                Span(8,9,4,deep);
                Span(7,10,6,pool);
                Span(5,11,9,pool);
                Span(4,12,11,deep);
                Span(3,13,10,pool);
                Span(2,14,8,pool);
                Span(1,15,8,deep);
                Span(1,16,6,pool);
                Span(2,17,3,deep);
                Span(11,11,4,sky);
                Span(8,12,3,pool);
                Span(5,13,4,sky);
                Dot(9,13,deep);
                Span(3,15,3,pool);
                Span(1,16,4,sky);
                // The sleeves can hide both glints. Carry the fissure
                // into a shallow lip below the coat on the same bed.
                Span(2,17,5,pool);
                Span(3,18,4,deep);
                Span(3,19,3,pool);
                Span(1,20,6,deep);
                Span(1,21,7,pool);
                Span(2,22,5,deep);
                Span(1,21,4,sky);
                Span(5,20,2,pool);
                Dot(3,22,pool);
                // The dipping flask covers that lip. Let a narrower
                // run of the same crack catch light by the other heel.
                Span(7,20,3,deep);
                Span(9,19,4,deep);
                Span(10,20,4,pool);
                Span(11,21,3,deep);
                Span(12,20,3,sky);
                Dot(13,19,pool);
            }

            // Mineral traces distinguish the brine and peat. Keep the same
            // shallow margin on every side, even on a single-cell pool.
            void Basin(int mask,int band,bool salt)
            {
                bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
                bool damp=band==3;
                if (damp) band=0;
                int wall=salt ? (dusk?0x544461:0x70586c) : (dusk?0x452634:0x553127);
                int mud=salt ? (dusk?0x302c49:0x49405a) : (dusk?0x291c2b:0x362326);
                int crust=salt ? (dusk?0x928ab2:0xb4a4bd) : (dusk?0x784138:0x955330);
                int lip=salt ? (dusk?0xc5c4d1:0xffefcf) : (dusk?0xb07548:0xd28a4b);
                int shallow=salt ? (dusk?0x415d8b:0x587fa3) : (dusk?0x25404a:0x375556);
                int deep=salt ? (dusk?0x273961:0x334c7b) : (dusk?0x141f2c:0x16292e);
                int light=salt ? (dusk?0x76a2c8:0x92c7d0) : (dusk?0x567f75:0x74a38d);
                int top=n?0:1,bottom=s?23:22;
                for (int y=top;y<=bottom;y++)
                {
                    int corner=(!n && y==top || !s && y==bottom) ? 3
                        : (!n && y==top+1 || !s && y==bottom-1) ? 1 : 0;
                    int left=w?0:corner+(y%9<3?1:0), right=e?15:15-corner-(y%11>7?1:0);
                    for (int x=left;x<=right;x++)
                    {
                        int dx=System.Math.Min(w?20:x-left,e?20:right-x);
                        int dy=System.Math.Min(n?20:y-top,s?20:bottom-y);
                        int d=System.Math.Min(dx,dy);
                        int color=d==0 ? Ink : d==1 ? (N(3)==0?lip:crust) : d==2 ? wall : mud;
                        if (band==2 && d>=2)
                            color=d==2 ? (N(3)==0?light:shallow) : y%8<3 ? shallow : deep;
                        else if (band!=2 && d>=3 && N(12)==0) color=wall;
                        Dot(x,y,color);
                    }
                }
                if (!s)
                {
                    Span(5,21,4,lip);Span(10,21,2,crust);
                }
                if (!n) Span(5,2,4,lip);
                if (band<2)
                {
                    Stroke(4,6,8,10,Ink);Stroke(8,10,7,15,Ink);
                    Stroke(8,10,11,8,Ink);Stroke(7,15,11,17,Ink);
                    Span(5,9,2,wall);Span(8,16,2,wall);
                }
                if (damp)
                {
                    // Narrow beads catch on the rim. The cracks run through
                    // the centre, even with a film left on the ground.
                    Span(5,6,3,shallow);Span(6,6,2,light);Dot(5,7,light);
                    Span(9,15,3,shallow);Dot(10,15,light);Dot(11,14,light);
                    Dot(5,14,light);
                }
                if (band==1)
                {
                    Span(6,12,4,deep);Span(4,13,8,shallow);Span(5,14,6,deep);
                    Span(8,13,3,light);Span(6,15,3,shallow);
                }
                if (band==2)
                {
                    int shift=(mask&1)==0?0:3;
                    Span(3+shift,8,5,light);Span(5+shift,7,2,salt?lip:light);
                    Span(7-shift,15,6,shallow);Span(9-shift,15,3,light);
                    Dot(4,16,light);Span(4,11,3,deep);Span(9,12,3,shallow);
                    if (n) Span(6,2,5,light);
                    if (s) Span(8,20,4,shallow);
                }
                if (salt)
                {
                    // A flecked crust gathers on the *outside* of a pool.
                    if (!w) {Span(1,8,2,lip);Dot(1,7,crust);Dot(2,9,crust);Dot(1,17,lip);}
                    if (!e) {Span(12,16,3,crust);Span(13,15,2,lip);Dot(13,14,crust);Dot(14,10,lip);}
                    if (!n) {Span(9,2,4,crust);Span(10,1,2,lip);Dot(11,2,lip);}
                }
                else
                {
                    if (!n) {SedgeLip(5,4);Span(8,3,3,crust);Dot(9,3,lip);}
                    if (!e) {SedgeLip(13,15);Span(12,9,3,wall);Span(13,8,2,crust);}
                    if (!w) {Span(1,12,3,crust);Dot(3,11,lip);Dot(2,15,crust);}
                    if (!s) {Span(4,21,8,wall);Span(4,20,3,crust);SedgeLip(3,20);}
                }
            }

            void SedgeLip(int x,int y)
            {
                int leaf=dusk?0x6d783c:0x889037,tip=dusk?0xb0a355:0xdab855;
                Span(x-2,y,5,Ink);
                Stroke(x,y-1,x-2,y-3,leaf);Stroke(x,y-1,x+2,y-2,leaf);
                Stroke(x,y,x,y-4,leaf);Dot(x,y-4,tip);Dot(x-2,y-3,tip);Dot(x+1,y-1,tip);
            }

            void Copper(int mask)
            {
                int red=dusk?0x763a30:0x8f4131,side=dusk?0xae5538:0xbc5936;
                int shine=dusk?0xe98a4c:0xff9949,hot=dusk?0xffcd78:0xffde87;
                int green=dusk?0x338275:0x409783;
                bool alone=mask==0;
                bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
                int x=alone?5:8;
                int l=w?0:x-3,r=e?15:alone?13:x+2;
                int a=n?0:9,b=s?23:alone?19:14;
                Span(2,17,12,Ink,118);Span(3,18,9,Ink,94);
                Rect(l,9,r-l+1,7,Ink);Rect(x-3,a,7,b-a+1,Ink);
                Rect(x-2,a+1,5,b-a-1,red);
                if (n||s||alone)
                {
                    int start=n?0:a+1, end=s?24:b;
                    Rect(x-2,start,5,end-start,red);Rect(x-2,start,3,end-start,side);
                    Rect(x-1,start,1,end-start,shine);
                }
                if (e||w||alone)
                {
                    int start=w?0:l+1,end=e?16:r;
                    Rect(start,10,end-start,5,red);Rect(start,10,end-start,3,side);
                    Span(start,11,end-start,shine);
                    Dot(x-1,11,hot);Dot(x+1,14,green);
                }
                if (n) {Rect(x-4,4,9,4,Ink);Span(x-3,5,7,shine);Span(x-3,6,7,red);Dot(x-2,5,hot);}
                if (s||alone)
                {
                    Rect(x-4,16,9,4,Ink);Span(x-3,17,7,shine);Span(x-3,18,7,side);
                    Dot(x-2,17,hot);Span(x+1,18,2,green);
                    if (alone) {Span(x-3,20,7,Ink);Span(x-2,20,5,red);Span(x-1,20,3,Ink);}
                }
                if (e||alone) {Rect(11,8,4,9,Ink);Rect(12,9,2,7,side);Span(12,10,2,hot);Dot(13,14,green);}
                if (w) {Rect(1,8,4,9,Ink);Rect(2,9,2,7,side);Span(2,10,2,hot);Dot(2,14,green);}
            }
        }
    }
}
