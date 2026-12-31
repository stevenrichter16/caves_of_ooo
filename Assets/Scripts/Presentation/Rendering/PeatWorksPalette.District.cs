using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksPalette
    {
        private const int Heath = Strainer+1, Tracks = Heath+MeadowCount, TrackVariants=6;
        private const int Ribbon = Tracks+16*TrackVariants, Spine = Ribbon+16, Jambs=Spine+8;
        internal const int Notice=Jambs+4, NoticeTop=Notice+1, Post=NoticeTop+1,
            Pennant=Post+1, Dressing=Pennant+2;
        internal const int Cot = Dressing+2, Seat = Cot+1;
        private const int Steps = Seat+1, Inlay = Steps+TrackVariants, Weave = Inlay+5*4;
        internal const int Residents = Weave+5*3;
        private const int Crosscut = LedgerEnd, DistrictEnd = Crosscut + WalkPatterns*3;

        // Three possible horizontal ends at a sight boundary. They keep
        // the wider deck's grain but still cap every undisclosed side.
        private static int EdgeStrip(int row,int mask)
            => Crosscut + (row%WalkPatterns)*3 + (mask==2 ? 0 : mask==8 ? 1 : 2);

        internal static int Turf(string id,int x,int y)
            => id==SoddenDistrictPlan.WorksZoneID || PeatWorksRelief.IsCopse(id) ? GrassFrame(x,y)
                : Heath + (x+y*South+(id==SoddenDistrictPlan.StopZoneID?83:0))%MeadowCount;

        internal static int TrackFrame(string id,int x,int y,int mask)
        {
            int key = PeatWorksRelief.Pattern(x,y);
            if (id==SoddenDistrictPlan.StopZoneID && y>=10 && y<=11 && x>=46 && x<=51)
                return Steps+key%TrackVariants;
            int run = mask==10 ? x : mask==5 ? y : key;
            return Tracks+run%TrackVariants*16+mask;
        }

        // The designs belong to the flagstones, independent of who or what
        // is in the room. They can safely survive in terrain memory.
        internal static int PavingFrame(string id,int x,int y)
        {
            if (id==SoddenDistrictPlan.StopZoneID)
            {
                if (x>=32 && x<=36 && y>=5 && y<=8) return Inlay+(y-5)*5+x-32;
                if (x>=48 && x<=52 && y>=18 && y<=20) return Weave+(y-18)*5+x-48;
            }
            if (id==SumpholdCompositionPlan.ZoneID)
            {
                // These rectangles lie within the shared interior across all
                // three possible room offsets in SumpholdCompositionPlan.
                if (x>=37 && x<42 && y>=3 && y<6) return Marquetry+5*(y-3)+x-37;
                if (y>=4 && y<4+MatHeight)
                {
                    int row=(y-4)*MatWidth;
                    if (x>=14 && x<14+MatWidth) return RushMat+row+x-14;
                    if (x>=66 && x<66+MatWidth) return LedgerMat+row+x-66;
                }
            }
            return FloorFrame(x,y);
        }

        // Permanent paint on the watched stretch. This says nothing about
        // whether the watcher is present or the traveler has paid.
        internal static int BoardFrame(string id,int x,int y,int mask,bool keepGrain=false)
        {
            // Cached crossings retain their straight span. Both visible boards
            // and remembered ones follow their own joins, even after a break.
            if (id==SoddenDistrictPlan.CrossingZoneID &&
                (y==3 && x>=35 && x<=45 || y==6 && x>=39 && x<=41 ||
                 (y==7 || y==8) && (x==39 || x==41))) return Ribbon+mask;
            if (id==PeatWorksRelief.Spivenor ||
                SoddenCompositionPlan.IsWildernessZone(id) && FormationSelector.For(BiomeType.Sodden,id)==Formation.Causeway)
                return Deck+16*(x%DeckVariants)+mask;
            if ((mask&10)==0 && NarrowWalk(id)) return Stringer(id,x,y,mask,0,false);
            // A detached board has no run direction. Use its original
            // single cap on either side of a break, also under a traveler.
            if(mask==0) return Planks;
            if(keepGrain) return EdgeStrip(y,mask);
            int strip=(mask&5)==0?x:y;
            return Planks+(strip%WalkPatterns)*16+mask;
        }
        internal static int BankFrame(string id,int x,int y)
            => id==SoddenDistrictPlan.CrossingZoneID ? Spine+(y&7) :
                PeatWorksRelief.IsMarsh(id) ? Slices+(x+13*y)%SoddenPeat.Runs : Bank+x%BankPatterns;

        internal static int WallFace(string id,int x,int y,int mask)
        {
            if (id==SoddenDistrictPlan.StopZoneID)
            {
                // End stones facing an existing doorway wear a linen wrap.
                int door=y==10?34:y==16?50:-2;
                if ((x==door-1 && mask==8) || (x==door+1 && mask==2))
                    return Jambs+(y==16?2:0)+(x>door?1:0);
            }
            return WallFrame(x,y,mask);
        }

        private sealed partial class Painter
        {
            private readonly int[] clayDay={0x4e482f,0x685637,0x826340,0x986e42,0xa77d4e,0xbc965f,0xdcb981};
            private readonly int[] clayNight={0x202936,0x343038,0x48383a,0x624940,0x765744,0x95785a,0xbba77b};
            private int[] Clay => dusk ? clayNight : clayDay;
            private int Rust => dusk?0xc45436:0xe55d30;
            private int Linen => dusk?0xb7c4aa:0xffebba;
            private int Teal => dusk?0x238374:0x249984;
            private int Gold => dusk?0xe59a4c:0xffbe52;

            private void District()
            {
                for(int i=0;i<MeadowCount;i++)
                {
                    Start(Heath+i,i);
                    Grass(i);
                    HeathFlowers(i);
                }
                for(int mask=0;mask<16;mask++)
                {
                    for(int v=0;v<TrackVariants;v++)
                    {
                        Start(Tracks+v*16+mask,v);
                        Grass(v+117);
                        Tread(mask,v);
                    }
                    Start(Ribbon+mask,mask);
                    Walk(mask);
                    TollRibbon(mask);
                }
                for(int i=0;i<8;i++) { Start(Spine+i,i); Cut(i); }
                for(int i=0;i<4;i++)
                {
                    Start(Jambs+i,i);
                    Masonry(i%2==0?8:2,i);
                    Drapery(i%2==0?8:1,i<2);
                }
                Start(NoticeTop,0); Roof();
                Start(Notice,0); Sign(false);
                Start(Post,1); Sign(true);
                Start(Pennant,2,2,1); Flag();
                Start(Dressing,3); Table(false);
                Start(Dressing+1,3); Table(true);
                Start(Cot,4); Furniture(true);
                Start(Seat,5); Furniture(false);
                for(int i=0;i<TrackVariants;i++)
                {
                    Start(Steps+i,i+53);
                    Grass(i+53);
                    GardenStone(2+N(4),5+N(4),6+N(3));
                    GardenStone(6+N(3),14+N(3),5+N(3));
                }
                Start(Inlay,4,5,4); Inset(true);
                Start(Weave,5,5,3); Inset(false);
                DrawQuay();
                DrawEast();
                DrawBank();
                DrawCopse();
                DrawVines();
                DrawDeck();
                DrawSpire();
                DrawLedger();
                for (int i=0;i<PeatWorksFigures.ResidentCount;i++)
                    PeatWorksFigures.Draw(pixels,Width,page+Residents+i,PeatWorksFigures.Watch+i,0);
            }

            // Low, wind-combed swathes. Broad hollows carry more vegetation.
            // Fine blades and white cotton tips stay shorter than usable reeds.
            private void HeathFlowers(int key)
            {
                int wet=Patch(key,8,12,1);
                int clumps=wet<-18?3+N(3):wet<15?N(3):N(5)==0?1:0;
                for (int k=0;k<clumps;k++)
                {
                    int x=2+N(12),y=6+N(17),h=3+N(5);
                    Span(x-4,y,7,0x102928,108);
                    Span(x-1,y+1,4,0x112926,68);
                    for(int i=0;i<6;i++)
                    {
                        int a=x+N(6)-3,b=y+N(3)-1;
                        int tx=a+N(6)-4,ty=b-1-N(h);
                        Stroke(a,b,tx,ty,g[1],2);
                        Stroke(a,b-1,tx,ty,i%2==0?g[4]:Lichen[4]);
                        if (N(3)==0) Dot(tx,ty,g[5+N(2)]);
                    }
                    if (N(8)==0)
                    {
                        for(int j=0;j<3;j++)
                        {
                            int a=x+j*3-3,b=y-6-N(5);
                            Stroke(a,y,a-2,b,g[2]);
                            Stroke(a+1,y-2,a-1,b,g[5]);
                            Rect(a-3,b,3,3,dusk?0x944955:0xb64e4e);
                            Span(a-2,b,2,dusk?0xb46b76:0xee9274);
                            Dot(a-2,b-1,Clay[6]);
                        }
                        continue;
                    }
                    if (N(5)!=0) continue;
                    int tip=y-h-2;
                    Stroke(x,y-1,x-2,tip,Lichen[2],2);
                    Stroke(x+1,y-2,x-1,tip,g[5]);
                    Span(x-3,tip,3,Clay[4]);
                    Span(x-3,tip-1,3,Linen); Dot(x-1,tip-2,Linen);
                }
            }

            private static readonly int[] Drift = {0,1,2,1,-1,-2};
            private void Tread(int mask,int variant)
            {
                int a=Drift[variant], b=Drift[(variant+1)%TrackVariants];
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    int dx=x-8,dy=y-12;
                    int d;
                    // Vary the centre line over several cells. A few clods
                    // break up the edge while the compressed centre stays quiet.
                    if (mask==10) d=Math.Abs(dy-a-(b-a)*x/W);
                    else if (mask==5) d=Math.Abs(dx-a-(b-a)*y/H);
                    else
                    {
                        d=(int)Math.Sqrt(dx*dx+dy*dy);
                        if ((mask & (dy<0?1:4))!=0) d=Math.Min(d,Math.Abs(dx));
                        if ((mask & (dx<0?8:2))!=0) d=Math.Min(d,Math.Abs(dy));
                    }
                    int edge=d+(N(4)==0?1:0)-(N(6)==0?1:0);
                    if(edge>=8 || (edge>=6 && N(3)<edge-5)) continue;
                    int shade=edge<4?4:edge<5?3:edge<6?2:1;
                    Dot(x,y,Clay[shade]);
                }
                for(int i=0;i<4;i++)
                {
                    int x=(mask&10)!=0?N(W):6+N(5), y=(mask&5)!=0?N(H):9+N(7);
                    Span(x,y,2+N(4),Clay[3]); Span(x+1,y-1,1+N(3),Clay[5]);
                }
                int px=4+N(9),py=12+(N(2)==0?-5:5);
                Span(px,py,4,Clay[1]); Span(px,py-1,3,Clay[5]); Dot(px,py-1,Clay[6]);
                if (N(3)==0) Stroke(px+4,py,px+3,py-3,g[4]);
            }

            private void GardenStone(int x,int y,int width)
            {
                var flags=dusk?flagsNight:flagsDay;
                Span(x-1,y+1,width+2,g[1]);
                Rect(x,y-3,width,5,flags[0]);
                Rect(x-1,y-3,width+1,3,flags[2]);
                Rect(x,y-4,width-1,4,flags[4]);
                Span(x+1,y-4,width-3,flags[6]);
                Span(x+N(3),y-2,3,flags[3]);
            }

            private void Inset(bool clinic)
            {
                int width=5*W, height=(clinic?4:3)*H;
                int low=clinic?(dusk?0x203444:0x37524e):Clay[1];
                int mid=clinic?(dusk?0x2e4553:0x48635c):Clay[2];
                int high=clinic?(dusk?0x3a5661:0x58766a):Clay[3];
                var flags=dusk?flagsNight:flagsDay;
                for(int y=0;y<height;y++)
                for(int x=0;x<width;x++)
                {
                    int inset=Math.Min(Math.Min(x,width-1-x),Math.Min(y,height-1-y));
                    int u=Math.Abs(x%16-8),v=Math.Abs(y%16-8);
                    int tone;
                    if (inset==0) tone=flags[0];
                    else if (inset==1 || inset==5) tone=Clay[5];
                    else if (inset<5) tone=(x+y)%4==0?Clay[4]:low;
                    else if (inset==6) tone=low;
                    else if (clinic)
                    {
                        tone=(x%8==0 || y%8==0)?low:(u+v==7 || u+v==8)?high:mid;
                        if (u+v<=1) tone=Clay[4];
                    }
                    else
                    {
                        int stripe=(x+Math.Abs(y%12-6))%12;
                        tone=stripe==0?low:stripe<3?high:mid;
                        if (inset==9 || inset==10) tone=low;
                    }
                    Dot(x,y,N(62)==0?mid:tone);
                }
            }

            private void Furniture(bool bed)
            {
                Shadow();
                if (bed)
                {
                    Rect(1,1,14,21,Ink); Rect(2,2,12,18,wood[3]);
                    Rect(3,4,10,14,Clay[5]); Rect(4,4,8,4,Linen);
                    Rect(3,9,10,9,Teal); Span(3,10,10,Linen); Span(3,15,10,Gold);
                    Rect(1,18,14,3,wood[2]); Span(2,18,12,wood[5]);
                    Span(1,2,14,wood[6]); Dot(2,21,wood[4]); Dot(13,21,wood[4]);
                }
                else
                {
                    for(int x=3;x<=11;x+=8)
                    {
                        Rect(x-1,4,3,17,Ink); Rect(x,5,1,15,wood[5]);
                    }
                    Rect(2,4,11,5,wood[2]); Span(2,4,11,wood[6]); Span(3,6,9,wood[4]);
                    Rect(1,11,13,6,Ink); Rect(2,12,11,3,wood[4]); Span(2,12,11,wood[6]);
                }
            }

            // The two cutbank ridges run north/south. Show their exposed
            // vertical face on the east and a stripe of broken turf on top.
            private void Cut(int variant)
            {
                for(int y=0;y<H;y++)
                {
                    float t=(variant*(H-1)+y)*(UnityEngine.Mathf.PI/92f);
                    int rim=8+UnityEngine.Mathf.RoundToInt(1.5f*UnityEngine.Mathf.Sin(t*3)+UnityEngine.Mathf.Cos(t*7));
                    Span(0,y,W,soil[0]); Span(1,y,13,soil[2]);
                    Span(2,y,rim-2,g[3]);
                    Span(rim,y,3,soil[4]); Dot(rim+3,y,soil[1]);
                    Dot(1,y,g[6]); Dot(15,y,water[2]);
                    if (y>0 && y<H-1 && N(3)==0) Span(rim,y,5,soil[1]);
                }
                for (int i=0;i<7;i++)
                {
                    int x=3+N(5),y=4+N(H-5);
                    Span(x,y,3,g[1]); Stroke(x,y-1,x-2,y-3,g[5]);
                }
                if (variant%3==0) { Span(5,8,4,stone[1]); Span(6,7,3,stone[4]); }
            }

            private void TollRibbon(int mask)
            {
                if (mask is 6 or 12)
                {
                    // Two stitched edges turn south. Keep the inner one short.
                    bool east=mask==6;
                    Across(east?4:0,6,12);
                    Across(east?12:0,15,4);
                    Down(east?4:11,8,H);
                    Down(east?11:4,16,H);
                }
                else if ((mask&10)!=0)
                {
                    Across(0,6,W);
                    Across(0,15,W);
                }
                else
                {
                    int top=(mask&1)!=0?0:8, end=(mask&4)!=0?H:19;
                    Down(4,top,end);
                    Down(11,top,end);
                }

                void Across(int start,int y,int length)
                {
                    for(int x=start;x<start+length;x+=4)
                    {
                        Span(x,y,3,Rust); Span(x,y+1,3,wood[2]); Dot(x+1,y,Gold);
                    }
                }
                void Down(int x,int start,int end)
                {
                    for(int y=start;y<end;y+=4)
                    {
                        Rect(x,y,1,3,Rust); Rect(x+1,y,1,3,wood[2]); Dot(x,y+1,Gold);
                    }
                }
            }

            private void Drapery(int x,bool clinic)
            {
                Rect(x,3,7,16,Ink);
                Rect(x+1,4,5,14,clinic?Teal:wood[4]);
                Span(x,3,7,wood[6]); Span(x+1,6,5,Gold);
                Span(x+1,15,5,Linen);
                if (clinic) { Rect(x+3,8,1,5,Linen); Span(x+1,10,5,Linen); }
                else { Span(x+1,9,5,Linen); Span(x+1,11,5,Linen); }
                Dot(x+2,18,Gold);Dot(x+4,18,Gold);
            }

            private void Roof()
            {
                Rect(6,16,4,8,wood[0]); Rect(7,16,2,8,wood[4]);
                for (int i=0;i<4;i++)
                {
                    Span(6-i*2,18+i,4+4*i,wood[1]);
                    Span(6-i*2,17+i,4+4*i,i%2==0?Teal:water[4]);
                }
                Span(1,21,14,wood[6]);
            }

            private void Sign(bool toll)
            {
                Shadow();
                Rect(2,0,3,21,wood[0]); Rect(11,0,3,21,wood[0]);
                Rect(3,1,1,19,wood[4]);Rect(12,1,1,19,wood[4]);
                Rect(0,1,16,14,Ink);Rect(1,2,14,11,wood[3]);
                Span(1,2,14,wood[6]);Span(2,12,12,wood[1]);
                Rect(3,4,10,7,Linen);
                if (toll)
                {
                    Rect(6,4,4,7,wood[2]);Rect(5,5,6,5,wood[2]);
                    Rect(6,5,4,5,Gold);Rect(7,6,2,3,wood[2]);
                }
                else
                {
                    Span(4,7,8,wood[1]);Span(5,6,4,wood[1]);Span(8,8,3,wood[1]);
                    Dot(6,5,wood[1]); Dot(9,9,wood[1]);
                }
                Span(1,14,14,toll?Rust:Teal);
            }

            private void Flag()
            {
                Rect(3,2,4,22,Ink); Rect(4,2,2,22,wood[4]);
                Rect(4,2,1,21,wood[6]); Rect(2,3,6,2,wood[2]);
                Span(3,2,4,Gold);
                for (int x=6;x<30;x++)
                {
                    int y=x<13?5:x<20?4:x<26?6:5;
                    int length=x<21?10:Math.Max(2,10-(x-20));
                    Rect(x,y,1,length+1,wood[0]);
                    Rect(x,y,1,length,x<16?Rust:0xa63827);
                    Dot(x,y,Gold);
                    if (x==9 || x==10 || x==16) Rect(x,y+1,1,length-1,Linen);
                }
                Span(2,16,6,Gold);Span(3,18,5,wood[2]);
            }

            private void Table(bool repaired)
            {
                Shadow();
                Rect(1,10,3,11,wood[1]); Rect(2,11,1,9,wood[5]);
                Rect(12,10,3,repaired?11:6,wood[1]);
                if (repaired) Stroke(3,17,13,12,wood[4],2);
                else { Stroke(11,21,15,16,wood[0],2);Stroke(11,20,15,16,wood[5]); }
                Rect(0,7,16,8,Ink); Rect(1,8,14,5,wood[4]); Span(1,12,14,wood[2]);
                Rect(2,5,4,5,water[1]); Rect(3,4,2,3,Teal); Span(2,6,4,Gold);
                Rect(7,7,6,10,Linen); Span(7,14,6,Teal); Span(7,16,6,Clay[5]);
                Rect(8,5,6,4,Clay[6]); Rect(9,5,5,2,Linen);
                Rect(12,6,2,2,Clay[2]); Dot(12,6,Linen);
            }
        }
    }
}
