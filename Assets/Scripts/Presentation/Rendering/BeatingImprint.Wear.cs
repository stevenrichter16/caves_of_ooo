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

        void Cartway(BeatingCompositionPlan p)
        {
            // Keep a wheel gauge measured normal to the road, including on
            // the steep north-south route. The passing loop is less abraded.
            bool east=p.RoadEastWest;
            int count=east?Zone.Width:Zone.Height, stride=east?16:24, cross=east?24:16;
            double prior=p.RoadCentre(0);
            int wander=N(94);
            for (int j=0;j<count;j++)
            {
                double here=p.RoadCentre(j), next=p.RoadCentre(Min(count-1,j+1));
                for (int k=0;k<stride;k++)
                {
                    double fraction=(k-stride*.5)/stride;
                    double center=here+fraction*(fraction<0?here-prior:next-here);
                    double slope=(next-prior)*.5*cross/stride;
                    int along=j*stride+k;
                    double shake=Sin(.029*along+wander)+.55*Sin(.075*along);
                    // Borrow a little slack from the middle of each bend.
                    double step=(center+.5)*cross+shake;
                    double gauge=11.5*Sqrt(1+slope*slope);
                    double bay=Abs((along-(count/2-.5)*stride)/(east?113.0:131.0));
                    for (int side=-1;side<=1;side+=2)
                    {
                        double rut=step+side*(gauge+.7*Sin(.05*along+side));
                        int wear=21+(int)(4*Sin(.08*along+side*6))+N(5);
                        Wheel(east,along,(int)Round(rut),wear,false);
                        if (bay<1)
                        {
                            double diversion=wind*(36+gauge)*(1+Cos(PI*bay))*.5;
                            Wheel(east,along,(int)Round(rut+diversion),11+N(6),true);
                        }
                    }
                }
                prior=here;
            }
        }

        void Wheel(bool across,int along,int at,int density,bool passing)
        {
            int width=passing?2:4;
            for (int i=-width-1;i<=width+1;i++)
            {
                int distance=Abs(i);
                if (passing && N(8)==0 || distance==width+1 && N(3)!=0) continue;
                int hue=i switch
                {
                    -2 => Wine, -1 => Red, 0 => Honey, 1 => Glaze, 2 => Honey,
                    _ => i<0 ? Red : Honey
                };
                int strength=distance>2 ? density/(distance-1) : density;
                Dot(across?along:at+i,across?at+i:along,hue,strength,Paving);
            }
            if (N(8)==0)
            {
                int d=at+N(19)-9;
                Stroke(across?along:d,across?d:along,1+N(3),N(3)==0?Glaze:Wine,7+N(9),Paving);
            }
        }

        // The old street has longer flags than the courtyards. Surviving
        // joints come in runs. A single large drift submerges the rest.
        void Street(BeatingCompositionPlan p)
        {
            int origin=16*p.FocalX, row=24*p.FocalY;
            bool axial=p.WestY<p.EastY;
            for (int y=10;y<H;y+=22)
            {
                for (int x=-N(47);x<W;x+=48)
                {
                    if (N(8)==0) continue;
                    int v=N(12)+10;
                    int gap=N(7);
                    Stroke(x,y,48-gap,Shadow,v,Paving);
                    Stroke(x+gap,y+1,47-gap,Glaze,v-2,Paving);
                    Line(x,y+1,x,y+21-gap,Shadow,11,Paving);
                    Line(x+1,y+1,x+1,y+21-gap,Glaze,9,Paving);
                    if (N(4)==0) Line(x+35,y,x+47,y+8,Shadow,9,Paving);
                }
            }
            // Keep the wall and flag geometry independent of lighting.
            // A broad wash crosses the street before stone emerges.
            Drift(origin-54,row+18,512,88,axial?-.33:.26,42,Red,Glaze,18);
            Drift(origin+110,row-68,374,32,axial?-.33:.26,67,Red,Honey,14);
            LayCourses(p);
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
