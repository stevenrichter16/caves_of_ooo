using CavesOfOoo.Core;
using static System.Math;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingImprint
    {
        // The movement reservation stays three cells wide. People don't
        // scour the whole width equally. At the border the last grain is
        // registered to the same midpoint from either approach.
        void Traces(BeatingCompositionPlan p)
        {
            int fx=p.FocalX*16+8, fy=p.FocalY*24+12;
            int wy=p.WestY*24+12, ey=p.EastY*24+12;
            int nx=p.NorthX*16+8, sx=p.SouthX*16+8;
            int route=N(3);
            bool barren=p.Formation==Formation.WindBarrens;
            bool open=p.Formation is Formation.SaltPan or Formation.BrineLens;
            bool built=p.Formation is Formation.CaravanRoad or Formation.RuinField;
            int west=open?62:barren?135:route==0?292:200;
            int east=open?92:route==0?110:282;
            Trail(0,wy,west,wy,0,built?5:3);
            Trail(W-1,ey,W-1-east,ey,0,barren?2:4);
            if (!open && !barren)
            {
                if (route==0) Trail(297,wy,fx,fy,2,3);
                else if (route==1) Trail(W-289,ey,fx,fy,2,4);
                else if (built) Trail(fx-65,fy+2,fx+74,fy-8,3,6);
            }
            int north=open?3:route==1?10:5, south=open?3:route==2?9:6;
            Trail(nx,0,nx+(fx-nx)*north/10,fy*north/10,0,built?4:3);
            Trail(sx,H-1,sx+(fx-sx)*south/10,H-1+(fy-H+1)*south/10,0,3);
        }

        void Trail(int x,int y,int u,int v,int skip,int size)
        {
            int length=Max(Abs(u-x),Abs(v-y));
            if (length==0) return;
            bool across=Abs(u-x)>Abs(v-y);
            int phase=N(16);
            for (int i=0;i<=length;i++)
            {
                double t=(double)i/length;
                int weight=Min(18,(length-i)*36/length);
                if (skip>0) weight=Min(weight,i/skip);
                int s=size+Max(0,(int)(size*Sin(i*.061)));
                int bow=(int)Round(Min(1,i*.03)*(5*Sin(.028*i+phase)+1.5*Sin(.08*i)));
                int xx=x+(u-x)*i/length, yy=y+(v-y)*i/length;
                int faint=Min(10,(int)(10*(1-t)))+N(4);
                for (int j=-s;j<=s;j++)
                {
                    int d=j+bow;
                    int a=weight*(s-Abs(j)+1)/(s+1);
                    if (N(14)>faint && i>15) continue;
                    Dot(xx+(across?0:d),yy+(across?d:0),j<=-s+1?Red:Honey,a,Track);
                }
                if (N(5)==0)
                {
                    int offset=bow+s+1+N(4);
                    Dot(xx+(across?0:offset),yy+(across?offset:0),Wine,weight/2,Track);
                }
            }
        }

        // The roads are packed earth over stone. Follow the existing
        // three approaches, but vary how heavily each one has been used.
        // Only the courts should have dressed flooring throughout.
        void Street(BeatingCompositionPlan p)
        {
            var address=WorldMap.FromZoneID(p.ZoneID);
            int worn=DepositAt(address.x,address.y,p.Seed);
            LayCourses(p);
            for(int y=0;y<Zone.Height;y++)
            for(int x=0;x<Zone.Width;x++)road[y*Zone.Width+x]=p.IsRoad(x,y);
            for(int i=0;i<p.RuinCount;i++)
                EarthPath(p,i,(i+3-worn)%3);
        }

        void EarthPath(BeatingCompositionPlan p,int index,int use)
        {
            var room=p.GetRuin(index);
            int cx=p.FocalX*16+8,cy=p.FocalY*24+12;
            int dx=(room.X+room.Width/2)*16+8-cx,dy=(room.Y+room.Height/2)*24+12-cy;
            int length=Max(Abs(dx),Abs(dy));
            if(length==0)return;
            bool east=Abs(dx)>Abs(dy);
            int phase=N(41),width=use==0?15:use==1?10:6;
            for(int s=0;s<=length;s++)
            {
                int px=cx+dx*s/length,py=cy+dy*s/length;
                double bend=Sin(.026*s+phase)+.45*Sin(.065*s+phase);
                int axis=(int)(5*bend*Min(1,s*.023));
                int half=width+(int)(2*Sin(.062*s)+2*Sin(.018*s+phase));
                double pressure=(use==0?1:use==1?.89:.63)*(.88+.24*Sin(.025*s+phase));
                int rut=5+(int)(1.5*Sin(.043*s+phase));
                for(int v=-half-6;v<=half+6;v++)
                {
                    int x=px+(east?0:axis+v),y=py+(east?axis+v:0);
                    if((uint)x>=W || (uint)y>=H || !road[y/24*Zone.Width+x/16])continue;
                    int slot=(H-1-y)*W+x;
                    if(ink[slot].a/32==Flags)continue;
                    int edge=half-Abs(v)+N(4);
                    int density=Clamp((int)((edge+4)*2*pressure),0,25);
                    if(density==0)continue;
                    int hue=0x6d6668;
                    if(edge>4 && N(47)==0)hue=0x8c9192;
                    else if(edge>1 && (s+phase+wind*v*5)%79<55 &&
                        (use==0 ? Abs(Abs(v)-rut)<2 : Abs(v-3*wind)<2))
                    {
                        hue=0x5c5360;
                        density=Clamp(density+6-N(8),1,26);
                    }
                    // At the meeting of two traces keep the worn center.
                    if(ink[slot].a/32==Paving && (ink[slot].a&31)>density)continue;
                    ink[slot]=Pigment(hue,density,Paving);
                }
            }
        }

        BeatingForms court;
        void LayCourses(BeatingCompositionPlan p)
        {
            const int stride=15*16;
            court??=new BeatingForms(stride,8*24);
            // One elaborate floor per ruin field. Keep distant rooms
            // partially buried and let the better-preserved one move.
            int lead=N(3);
            int type=N(3)==0?0:1;
            for(int i=0;i<p.RuinCount;i++)
            {
                var room=p.GetRuin(i);
                int w=16*room.Width, h=24*room.Height;
                int ox=16*room.X, oy=24*room.Y;
                int motif=i==lead?type:(i+1)%3==lead?2:3;
                court.Court(w,h,motif,seed,N(2)==0,wind);
                for(int y=0;y<h;y++)
                {
                    int dest=(H-1-oy-y)*W+ox;
                    for(int x=0;x<w;x++)
                    {
                        int mark=court.Pixels[y*stride+x];
                        if(mark==0)continue;
                        var previous=ink[dest+x];
                        int a=mark>>24;
                        if(previous.a<32)a=Max(2,a-previous.a);
                        ink[dest+x]=Pigment(mark,a,Flags);
                    }
                }
            }
        }
    }
}
