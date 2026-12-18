using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        const int IndigoDye=0x28314d, Madder=0x80363a, Linen=0xffdc94;

        void DrawEncampments()
        {
            for(int k=0;k<64;k++)
            {
                Start(Indigo+k); Tent(k%16,false);
                Start(Russet+k); Tent(k%16,true);
                Start(Lane+k); Path(k%16,false);
                Start(Mat+k); Path(k%16,true);
            }
            for(int k=0;k<77;k++){Start(Apron+k);Yard(k%11-5,k/11-3,false);}
            for(int k=0;k<99;k++){Start(Carpet+k);Yard(k%11-5,k/11-4,true);}
            for(int k=0;k<5;k++){Start(Basin+k);Ring(k);}
            for(int k=0;k<24;k++)
            {
                Start(Stains+k);
                int shadow=k<4?0x725737:k<12?0x526563:k<16?0x715346:k<20?Umber:0x884c33;
                int light=k<4?0xb1994b:k<8?0x83b4a0:k<12?0xe2c697:k<16?0xaa7f5d:k<20?0x8b715a:0xe5a960;
                for(int i=0;i<6;i++)
                {
                    int x=1+N(11),y=4+N(17),w=1+N(4);
                    Bar(x,y,w,shadow,190); Bar(x,y-1,w-1,light);
                }
            }
            GuestSigns();
        }

        // Stretched roof panels. Carry both warp stripes and valance all
        // the way through a join. A cut end gets its own upright and knot.
        void Tent(int m,bool red)
        {
            bool left=(m&8)!=0,right=(m&2)!=0,north=(m&1)!=0,south=(m&4)!=0;
            int dark=red?0x512e38:0x21263e,mid=red?Madder:IndigoDye;
            int face=red?0xb34f3c:0x354861,lit=red?0xd9764b:0x546881;
            int a=left?0:2,b=right?16:14;
            for(int y=0;y<H;y++)
            {
                int w=b-a;
                if(!north && y<2)continue;
                if(!south && y>20){Bar(a,y,w,Ink,95-(y-21)*28);continue;}
                for(int x=a;x<b;x++)
                {
                    int hang=!south && y>=14?1:0;
                    int stripe=x%8;
                    int c=hang>0?(stripe==0?Ink:stripe<3?mid:dark)
                        :stripe==0?dark:stripe==1?lit:stripe==6?mid:face;
                    if(!north && y<6)c=y==2?Ink:y==3?Honey:y==4?Umber:mid;
                    if(!south)
                    {
                        if(y==9)c=dark;
                        if(y==10)c=red?Linen:Honey;
                        if(y==11 || y==12)c=(x+y)%4==0?Linen:mid;
                        if(y==13)c=Ink;
                        if(y==14 && x%4==2)c=Honey;
                        if(y==20)c=Ink;
                    }
                    Dot(x,y,Tone(c,N(9)-4));
                }
            }
            void Post(int p)
            {
                int y=north?0:1,h=(south?24:22)-y;
                Box(p,y,3,h,Ink);Box(p+1,y,1,h-1,0x935d43);
                if(!north){Bar(p,2,3,Linen);Bar(p,3,3,Honey);}
                for(int i=8;i<13;i++)Bar(p,i,3,i%2==0?Honey:Umber);
                if(!south){Bar(p,18,3,Terra);Dot(p,18,Linen);}
            }
            if(!left)Post(1);
            if(!right)Post(12);
        }

        void Path(int mask,bool room)
        {
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int edge=Margin(mask,x,y);
                int c;
                if(room)
                    c=edge==0?0x62433d:edge==1?Honey:edge==2?Madder:
                        y%6==0?0xb76e4d:y%6==1?0xce8756:0xc07a53;
                else
                {
                    c=Tone(0xc49260,(y%4==3?0:3));
                    if(edge<4)c=Mix(c,0xa36a49,(4-edge)*19);
                    if(edge==1 && N(4)!=0)c=0xd5a56f;
                }
                Dot(x,y,Tone(c,N(13)-6));
            }
            if(room)return;
            for(int i=0;i<7;i++)
            {
                int x=N(13),y=1+N(22);
                if(Margin(mask,x,y)<3)continue;
                int w=1+N(4);
                Bar(x,y,w,0xb27c56);Bar(x,y-1,w-1,0xdca873);
            }
        }

        // One surface in court coordinates. The center stays open and the
        // bands stay flat. No shrine, actor proxy or object at the center.
        void Yard(int dx,int dy,bool oath)
        {
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int u=dx*W+x-8,v=dy*H+y-12;
                int a=Math.Abs(u),b=Math.Abs(v);
                int c=0xc79563;
                if(oath)
                {
                    b=b*5/6;
                    int d=Math.Max(a,b);
                    if(d>88)c=0xb87e50;
                    if(d<=86)
                    {
                        int edge=86-d;
                        int t=a>=b?v+86:u+86;
                        c=d>72?0xb96d47:0xd19b66;
                        if(edge is 0 or 3 or 11 or 13)c=0x8c4c39;
                        if(edge is 1 or 12)c=0xe5b175;
                        if(edge>=4 && edge<=10)
                        {
                            int diamond=Math.Abs(t%12-6)+Math.Abs(edge-7);
                            c=diamond==3?Linen:diamond<3?IndigoDye:0x9d503c;
                        }
                        if(d<70 && ((a+b)%48<2 || (a-b+192)%48==0))c=0xc78e5e;
                        if(v%4==0)c=Tone(c,-6);
                    }
                    if(d>86 && d<=91 && (a>=b?b:a)%4==1)c=0xdb9b63;
                }
                else
                {
                    int d=Math.Max(Math.Max(a,b),(a+b)*7/10);
                    // Let the four worn approaches interrupt the sand at
                    // the apron. Keep the whole octagon shallow and walkable.
                    int verge=Math.Min(d-66,Math.Min(a,b)-13);
                    if(verge>0)c=Mix(c,0xb47b4d,Math.Min(100,verge*7+N(19)));
                    if(d<66)
                    {
                        c=d<25?0x968266:0xc19a72;
                        if(d is 24 or 48 or 59 or 65)c=0x946445;
                        if(d is 25 or 49 or 60)c=0xeac288;
                        if(d>=50 && d<59)c=(u+v+144)%12<3?0xb49468:0x9f7654;
                        if(d<48 && (u+100+(v+96)/12%2*11)%23==0)c=0xa57e5e;
                        if(d<48 && (v+96)%12==0)c=0xa47d5c;
                    }
                }
                Dot(x,y,Tone(c,N(13)-6));
            }
        }

        void Ring(int stage)
        {
            Foot();
            bool cracked=stage==1 || stage==2;
            int water=stage==1?0x665027:0x215261;
            Box(1,9,14,10,Ink);Bar(3,19,10,Ink);
            Box(2,10,12,8,0x865748);Bar(3,18,10,Umber);
            for(int i=2;i<14;i++)
            {
                int y=i<4 || i>=12?14:15;
                Dot(i,y,0xba855a);Dot(i,y+1,Umber);
                if(i%4==0)Dot(i,y+2,Umber);
            }
            Bar(3,7,10,Ink);Bar(2,8,12,Ink);
            Bar(3,8,10,Linen);Box(2,9,12,4,0xd39e72);
            Bar(3,13,10,Linen);Bar(4,14,8,Honey);
            Box(3,10,10,2,water);Bar(4,9,8,IndigoDye);Bar(4,12,8,water);
            Bar(5,11,4,stage==1?0x898439:Aqua);
            Dot(10,10,stage==1?0xc1ab49:Chalk);
            if(cracked){Dot(5,13,Ink);Dot(6,14,Ink);Dot(5,15,Ink);Dot(5,16,Ink);}
            if(stage>=3)Bar(3,16,10,Deep);
            if(stage==4){Bar(3,17,10,Honey);Dot(8,16,Linen);}
            for(int i=1;i<=13;i+=12){Box(i,2,2,10,Ink);Box(i,3,1,7,Terra);Dot(i,2,Linen);}
            Bar(1,3,14,Ink);Bar(2,2,12,Honey);Box(7,3,2,7,Umber);
            Bar(6,3,4,Terra);Bar(8,4,1,Linen);
        }

        void ScaleBeam(int frame,int tilt)
        {
            Start(frame);Foot();
            Box(2,18,12,3,Ink);Bar(3,18,10,Terra);Box(7,3,2,15,Umber);
            for(int x=1;x<=14;x++)
            {
                int y=5+(7-x)*tilt/5;
                Dot(x,y+1,Ink);Dot(x,y,Honey);
                if(tilt==1 && x<=7)Dot(x,6+x,Red);
            }
            Dot(8,3,Linen);
            for(int i=0;i<2;i++)
            {
                int x=i*9,dy=i==0?tilt:-tilt;
                for(int j=7;j<=11;j++)
                {
                    Dot(x+2-(j-7)/2,j+dy,Umber);Dot(x+4+(j-7)/2,j+dy,Umber);
                }
                Bar(x,12+dy,7,Ink);Bar(x+1,13+dy,5,Umber);Bar(x+1,11+dy,5,Linen);
            }
        }

        void GuestSigns()
        {
            Start(Flag);Foot();
            Box(2,1,3,21,Ink);Box(3,2,1,19,Terra);Dot(3,1,Linen);
            Bar(1,4,14,Ink);Bar(2,3,12,Honey);
            for(int i=4;i<15;i++)
            {
                int end=14-Math.Abs(9-i);
                for(int j=5;j<=end;j++)
                    Dot(i,j,j==end?Honey:j==6?0x906243:i%5==0?0x38415a:0x1a2130);
            }
            Bar(2,7,3,Honey);Bar(2,14,3,Linen);Dot(9,15,Honey);
            Start(Shelf);Foot();
            Box(1,6,14,15,Ink);Box(3,7,10,13,Umber);
            for(int y=6;y<21;y+=7)
            {
                Bar(1,y,14,Terra);Bar(1,y-1,14,Honey);
                if(y==6)continue;
                for(int x=3;x<13;x+=4)
                {
                    int glass=(x+y)%3==1?Aqua:(x+y)%3==0?Linen:0xd87953;
                    Box(x,y-4,3,3,glass);Dot(x+1,y-5,glass);Dot(x,y-4,Chalk);Dot(x+2,y-2,Deep);
                }
            }
            ScaleBeam(Market,0);
            ScaleBeam(LowScales,2);
            ScaleBeam(ProppedScales,1);
            Start(Locker);Foot();
            Box(0,9,16,12,Ink);Box(1,10,14,10,Terra);
            for(int j=12;j<=18;j+=3)Bar(1,j,14,Umber);
            Box(4,10,8,10,IndigoDye);Bar(4,17,8,Honey);Box(7,13,2,3,Linen);
            for(int i=0;i<=1;i++)
            {
                Start(Host+i);Foot();
                int robe=i==0?IndigoDye:0xa3472e,fold=i==0?0x435873:0xcd6b36;
                Box(4,16,8,6,Ink);Bar(7,21,2,Umber);
                Box(3,10,10,10,Ink);Box(4,10,8,9,robe);Box(5,13,2,6,fold);
                Bar(4,14,8,Terra);Bar(4,18,8,Honey);Box(8,10,2,8,i==0?Honey:Linen);
                Box(3,4,10,8,Ink);Box(4,2,8,3,Ink);Bar(5,1,5,Ink);
                Bar(5,2,6,Linen);Bar(4,3,8,0xdbab78);Bar(4,4,8,Chalk);Bar(3,5,10,Honey);
                Box(5,6,7,4,0x854939);Bar(5,6,7,Ink);Dot(6,7,Linen);Dot(10,7,Linen);
                Bar(6,8,4,Umber);Dot(9,8,Terra);Bar(5,10,6,fold);Bar(6,11,5,Honey);
                Box(2,6,2,7,robe);Box(2,11,1,4,Ink);Bar(2,14,4,Umber);Bar(2,13,3,Terra);
                Box(12,11,2,4,Ink);Bar(10,14,4,Terra);
                if(i==0){Bar(9,12,6,Linen);Bar(10,13,4,Honey);}
                else {Box(12,4,2,17,Umber);Bar(11,4,4,Linen);Dot(13,5,Honey);}
            }
        }
    }
}
