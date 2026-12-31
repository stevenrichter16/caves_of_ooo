using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingImprint
    {
        // These deposits belong to the bed, not today's water. Use only the immutable
        // plan. A hidden, emptied or displaced owner never affects another cell.
        // Bake into the existing plate at entry. No new sampler or animation pass.
        void RegionalPrint(BeatingCompositionPlan plan,int x,int y)
        {
            if(!BeatingCompositionPlan.IsWildernessZone(plan.ZoneID))return;
            int layout=DepositAt(x,y,plan.Seed);
            if(plan.Formation==Formation.BrineLens) OldShore(plan,layout);
            if(plan.Formation==Formation.RuinField) BuriedStreet(plan,layout);
            bool pan=plan.Formation==Formation.SaltPan;
            Edge(x-1,y,x,y,false,false);
            Edge(x+1,y,x+1,y,false,true);
            Edge(x,y-1,x,y,true,false);
            Edge(x,y+1,x,y+1,true,true);

            void Edge(int nx,int ny,int edgeX,int edgeY,bool across,bool far)
            {
                if(!WorldMapAuthoring.InBounds(nx,ny))return;
                string id=WorldMap.ToZoneID(nx,ny);
                if(!BeatingCompositionPlan.IsWildernessZone(id) ||
                    (FormationSelector.For(BiomeType.Beating,id)==Formation.SaltPan)==pan)return;
                var key=WeatherPixels.Mix(Address(edgeX,edgeY,plan.Seed)^(across?0x9584u:0x7583u));
                WindblownSalt(key,across,far,pan);
            }
        }

        // Adjacent addresses never use the same bank as their visual center.
        internal static int DepositAt(int x,int y,int seed) => (x+2*y+(seed%3+3)%3)%3;

        // Preserve the channel, type and opacity of existing specialized marks.
        // The quiet strata may interrupt general wind grain, never a track or joint.
        void Sediment(int index,int hue,int opacity)
        {
            if(ink[index].a<32 && opacity>0) ink[index]=Pigment(hue,opacity,Any);
        }

        // Both sides of a crossing sample the same long scallop and angled
        // break. A broad finger of rust enters the pan as its loose gypsum
        // dwindles into the neighboring sand. Never extend real salt material.
        void WindblownSalt(uint key,bool across,bool far,bool pan)
        {
            int length=across?W:H;
            int heading=key%2==0?1:-1;
            int offset=(int)(key>>8)%600;
            for(int i=0;i<length;i++)
            {
                int u=i+offset;
                int serration=Abs(u%71-35)/4+Abs(u%19-9)/3;
                int wing=(int)(35*Sin(u*.018)+19*Sin(u*.044));
                int span=Max(26,94+(pan?wing:-wing)*heading+serration);
                int fade=Min(Min(i,length-i-1),36);
                int k=across ? (far?0:H-1)*W+i : (H-1-i)*W+(far?W-1:0);
                int step=across?(far?W:-W):(far?-1:1);
                for(int j=0;j<span;j++,k+=step)
                {
                    int a=(span-j)*fade*25/(span*36);
                    if(a==0) break;
                    int hue=pan?0x7b6057:0x92a2b4;
                    if(j+serration>span*3/5 && (j+serration)%17<3)
                        hue=pan?0x715652:0x9caec0;
                    Sediment(k,hue,a);
                }
            }
        }

        // A broad former strand binds two of the three separate pools. The
        // remaining one sits in dry red silt. No blue pigment, bright live
        // lip, or false water in the neck. The production water shader retains
        // sole authority over actual liquid, glints and the current shoreline.
        internal UnityEngine.Vector4 Reflection { get; private set; }

        void OldShore(BeatingCompositionPlan p,int lone)
        {
            var a=p.Basin((lone+1)%3);
            var b=p.Basin((lone+2)%3);
            if(a.x>b.x)(a,b)=(b,a);
            int x0=a.x*16+8, y0=a.y*24+12;
            int x1=b.x*16+8, y1=b.y*24+12;
            // Sky reflection spans a pair of basins, leaving the lone
            // depression in dark ink. The live brine mask clips it in play.
            Reflection=new UnityEngine.Vector4(x0,y0,1f/(x1-x0),y1-y0);
            int span=x1-x0, phase=N(400);
            // A receded tide leaves one broken shelf, never a loop around
            // each pool. The long edge runs obliquely across the neck and
            // the far end disappears beneath a broad tongue of blown sand.
            int fracture=0,side=lone==1?1:wind;
            for(int x=0;x<W;x++)
            {
                if((x&3)==0) fracture=Clamp(fracture+N(5)-2,-6,6);
                int t=x-x0;
                int axis=y0+(y1-y0)*t/span;
                int tooth=Abs((x+phase)%211-105)/7+fracture;
                int ledge=axis+side*(126+tooth-107*t/span);
                int mass=Clamp(wind==1?t:span-t,0,span);
                int width=126+136*mass/span+Abs((x+phase)%379-189)/4;
                int strength=Min(27,Min(t+172,span-t+166)/6);
                if(strength<=0)continue;
                int gap=Abs((x+phase)%317-158);
                for(int j=0;j<width;j++)
                {
                    int y=ledge-side*j;
                    if((uint)y>=H)continue;
                    int k=(H-1-y)*W+x;
                    int depth=j+Abs((x+phase)%77-38)/4;
                    int tone=0x93a1ac;
                    int density=Min(strength,(width-j)*24/105);
                    if(depth<39 && gap>13+depth)
                    {
                        tone=depth<10?0x847779:depth<16?0x97a6af:
                             depth<31?0x939aa5:0x89878c;
                        density=Min(density,(gap-13-depth)/2);
                    }
                    else density=Min(density,j/2);
                    Sediment(k,tone,density);
                }
                // Oxidized clay over part of the other bank. Only actual
                // crystals take this stain. Spare the tips of the flakes.
                int crest=axis-side*(68+tooth);
                for(int j=0;j<104;j++)
                {
                    int y=crest-side*j;
                    if((uint)y>=H)continue;
                    int k=(H-1-y)*W+x;
                    int strengthHere=Min(strength,Min(j,104-j));
                    if(strengthHere>0 && ink[k].a<32)
                        ink[k]=Pigment(0x775959,strengthHere,Salt);
                }
            }
        }

        // Lead into a different surviving court. Expose one broken run of
        // flat two-color inlay, then let the paving disappear into drift.
        void BuriedStreet(BeatingCompositionPlan plan,int index)
        {
            var room=plan.GetRuin(index);
            int x0=(room.X+room.Width/2)*16+8, y0=(room.Y+room.Height/2)*24+12;
            int dx=plan.FocalX*16+8-x0,dy=plan.FocalY*24+12-y0;
            int length=Max(Abs(dx),Abs(dy));
            if(length<60)return;
            bool east=Abs(dx)>Abs(dy);
            for(int i=18;i<length;i++)
            {
                int x=x0+dx*i/length, y=y0+dy*i/length;
                int lift=Min(28,Min((i-18)/2,(length-i)/3));
                if(lift<=0)continue;
                for(int j=-37;j<=37;j++)
                {
                    int u=east?x:x+j,v=east?y+j:y;
                    int worn=Abs(j);
                    int k=(H-1-v)*W+u;
                    if((uint)u>=W || (uint)v>=H || ink[k].a/32==Flags)continue;
                    // A handful of long, chipped stone inserts, aligned
                    // with the street. Sand obscures each shoulder separately.
                    int course=i+(j>0?67:0);
                    int gap=Abs(course%137-69)+N(7);
                    if(gap<14+worn/3 || N(19)==0)continue;
                    bool joint=(course/2)%13==0;
                    int color=worn>31?0x816e6c:worn>28?0xa39e95:
                        worn==27 || worn==18 || (worn>18 && joint)?0x605866:
                        worn>18?0x777384:worn==16?Bone:0x8b8081;
                    ink[k]=Pigment(color,worn>=16?lift*3/4:lift/3,Paving);
                }
            }
        }
    }
}
