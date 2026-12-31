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
            if(plan.Formation==Formation.RuinField)
            {
                int street=ExposedStreet(x,y);
                if(street>=0)BuriedStreet(plan,street);
            }
            bool pan=plan.Formation==Formation.SaltPan;
            Edge(x-1,y,x,y,false,false);
            Edge(x+1,y,x+1,y,false,true);
            Edge(x,y-1,x,y,true,false);
            Edge(x,y+1,x,y+1,true,true);
            // Pack the dry color only after the incoming salt from all
            // four boundaries. Otherwise a stain would erase that wash
            // at the edge of its bounds, even on plain sand.
            if(plan.Formation==Formation.BrineLens)
                for(int i=0;i<3;i++) BankStain(plan,i,(i-layout+3)%3);
            if(plan.Formation==Formation.WindBarrens && (x,y)==(3,17))
                LostCourt();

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

        // The dry iron stain comes down over the two backwaters in
        // different directions. On the deep side the bleached lip
        // opens into a low fan of windblown gypsum.
        void BankStain(BeatingCompositionPlan plan,int index,int rank)
        {
            var pool=plan.Basin(index);
            int cx=pool.x*16+8,cy=pool.y*24+12;
            int rx=(int)pool.rx*16+58,ry=(int)pool.ry*24+51;
            int side=rank==1 ? -wind:wind;
            int down=pool.y<12 ? -1:1;
            int phase=N(113),cut=0;
            for(int d=-rx;d<=rx;d++)
            {
                int x=cx+d*side;
                if((uint)x>=W) continue;
                if(d%5==0) cut=Clamp(cut+N(5)-2,-5,5);
                // Long angular breaks, changing course twice over a pool.
                int facet=Abs((d+rx+phase)%197-98)/4;
                int edge=rank==0 ? ry-49-Abs(d-rx/5)/3 : rank==1 ? -d/2-49 : d/2+11;
                edge+=cut+facet;
                int width=Min(29,(rx-Abs(d))/2);
                int top=Max(0,cy-ry),end=Min(H,cy+ry);
                for(int y=top;y<end;y++)
                {
                    int j=(y-cy)*down;
                    int k=(H-1-y)*W+x;
                    int u=j-edge;
                    var prior=ink[k];
                    if(prior.a>=32 && prior.a/32!=Salt)continue;
                    int amount=Min(width,ry-Abs(j));
                    if(rank==0)
                    {
                        // Preserve a wide, quiet bank on the inward side.
                        // A chipped shelf recedes in three unequal planes.
                        int toe=u+Abs((d+rx+phase)%71-35)/4;
                        if(toe<0 || d<-rx*2/3)continue;
                        amount=Min(amount,Min(d+rx*2/3,ry-j));
                        int hue=toe<4 ? 0x7b7476 : toe<14 ? 0x9ea9b4 :
                            toe<36 ? 0x99a1a6 : toe<40 ? 0x868389 : 0x93a1ac;
                        Sediment(k,hue,Min(amount,Max(0,32-(toe-28)/3)));
                    }
                    else
                    {
                        // Oxide interrupts the brilliant ring only on real
                        // mineral. Dry sand and exposed liquid keep their art.
                        int fill=rank==1 ? 20+u/4 : 13+u/3;
                        amount=Min(amount,Max(rank==1?13:4,fill));
                        if(prior.a/32==Salt) amount+=prior.g>128 ? -3 : 2;
                        if(amount<=0)continue;
                        if(u is >=0 and <6)amount/=2;
                        // The same flake can span crust and chalk. Let the
                        // submitted tile decide. Save the underlying wind
                        // strokes in RGB and the iron density in the low
                        // alpha bits, so dry sand retains its own drawing.
                        int a=prior.a<32?prior.a:0;
                        int r=128+(prior.r-128)*a/31,g=128+(prior.g-128)*a/31,b=128+(prior.b-128)*a/31;
                        ink[k]=Pigment(r<<16|g<<8|b,Max(1,amount),Oxide);
                    }
                }
            }
        }

        // Two distant places where the older work has come through. Keep
        // the address stable while the actual room and the road follow the
        // world seed. A broken run fits entirely under the packed road.
        internal static int ExposedStreet(int x,int y) => (x,y) switch
        {
            (19,12)=>0,(6,18)=>2,_=>-1
        };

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
                int offset=i-length*3/5;
                int lift=Clamp((93-Abs(offset))/2,0,27);
                if(lift<=0)continue;
                int ripple=(int)(4*Sin(i*.038)+3*Sin(i*.093));
                for(int j=-28;j<=28;j++)
                {
                    int u=east?x:x+j,v=east?y+j:y;
                    int worn=Abs(j);
                    int k=(H-1-v)*W+u;
                    if((uint)u>=W || (uint)v>=H || !plan.IsRoad(u/16,v/24) || ink[k].a/32==Flags)continue;
                    // A handful of long, chipped stone inserts, aligned
                    // with the street. Sand obscures each shoulder separately.
                    // Broken edges cluster in chips, where the fitted
                    // material gives way to the rutted earth over it.
                    uint chip=WeatherPixels.Mix((uint)(i/3+991*((j+28)/3)));
                    int cover=Min(26-worn+ripple,81-Abs(offset+j*wind+ripple));
                    int tongue=offset-j/2+23;
                    cover=Min(cover,Abs(tongue)+ripple-5);
                    if(index==2)cover=Min(cover,Abs(offset+2*j/3-36)-4);
                    else if(j>0)cover=Min(cover,Abs(offset+j-62)+11-j);
                    int a=Min(lift,3*(cover+(int)(chip%5)-2)+N(6)-3);
                    if(a<=0)continue;
                    int course=(i+(j>0?19:0)+(index==2 && j<0 && offset>0?3:0))%43;
                    int notch=Abs(course-23)<4?3:0;
                    int joint=worn+notch;
                    int crack=offset-17+j*2/3-(worn/4%2)*2;
                    if(Abs(crack)<=1 && j<9){course=crack==0 ? 0:1;a/=2;}
                    int color=worn==0 || joint==18 || course==0 ? 0x57525a :
                        worn==1 || joint==19 || course==1 ? 0x89867e :
                        joint>18 ? 0x616172 : course>33 && j>0 ? 0x776e70 : 0x706974;
                    if((chip>>24)<17 || (course==1 || joint==19) && (chip&4)==0)a/=3;
                    if(a<1)continue;
                    ink[k]=Pigment(color,a,Paving);
                }
            }
        }
    }
}
