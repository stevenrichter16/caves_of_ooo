using System;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        void DrawFrontier()
        {
            int rows=(Count+Columns-1)/Columns-Frontier/Columns;
            frontierPixels=new UnityEngine.Color32[Width*H*rows];
            for(int k=0;k<64;k++)
            {
                Start(PostWall+k);Bond(k%16,k/16,false);
                Start(PaleWall+k);Bond(k%16,k/16,true);
                Start(Haul+k);Ruts(k%16);
                Start(Depot+k);Setts(k%16,false);
                Start(Archive+k);Setts(k%16,true);
            }
            for(int k=0;k<48;k++)
            {
                Start(Dust+k);
                int fx=k%8*W,fy=k/8*H;
                for(int y=0;y<H;y++)
                for(int x=0;x<W;x++)
                {
                    // Broad iron-red washes in the dust. Both axes wrap.
                    double u=(x+fx)*Math.PI/64,v=(y+fy)*Math.PI/72;
                    double s=Math.Sin(v*2+Math.Sin(u))+.6*Math.Cos(u*3+v)+.35*Math.Sin(v*5-u*2);
                    Dot(x,y,Tone(0xc18a59,(int)(s*2)*3+N(5)-2));
                }
                for(int j=0;j<9;j++)
                {
                    int x=N(14),y=2+N(21);
                    Bar(x,y,1+N(3),0xac714d);
                    if(N(3)==0)Bar(x,y-1,1+N(2),0xdeaa6c);
                }
                if(k is 8 or 22 or 36)for(int j=0;j<4;j++)
                {
                    int x=3+N(9),y=9+N(6);
                    Bar(x,y,3,0x86523f);Bar(x,y-1,2,0xe3ae72);Dot(x+2,y-1,0xad6346);
                }
            }
            for(int k=0;k<5;k++){Start(BankWell+k);Ring(k);}
            for(int k=0;k<4;k++)
            {
                Start(Chips+k);Foot();
                for(int j=0;j<6;j++)
                {
                    int x=1+N(11),y=11+N(10),w=2+N(3);
                    Box(x,y,w,3,0x744036);Bar(x,y,w,Honey);
                    Bar(x,y+1,w-1,j==2?0xac3b2b:Terra);Dot(x+1,y-1,Straw);
                }
                Start(Scorch+k);
                for(int j=0;j<10;j++)Bar(1+N(12),6+N(12),1+N(4),j%3==0?0x5f4241:0x813c2b,170);
            }
            for(int k=0;k<21;k++){Start(Landing+k);WellApron(k%7,k/7);}
            for(int k=0;k<4;k++){Start(DoorFrame+k);FileDoor(k>=2,(k&1)!=0);}
            FrontierObjects();
        }

        void Ruts(int mask)
        {
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int d=Margin(mask,x,y);
                int c=Mix(0xc18a59,0xe0b579,Math.Max(0,Math.Min(100,12+d*19+N(30))));
                Dot(x,y,Tone(c,N(7)-3));
            }
            if((mask&10)!=0)
                for(int y=6;y<20;y+=11)
                {
                    int a=(mask&8)!=0?0:4,b=(mask&2)!=0?16:12;
                    for(int x=a;x<b;x++)
                    {
                        if(N(10)<2)continue;
                        Dot(x,y,N(7)==0?0xd1995a:0xc48752);
                        if(N(3)>0)Dot(x,y+1,0xf1c586);
                    }
                }
            for(int j=0;j<9;j++)Bar(N(14),N(24),1+N(3),0xbd8555);
        }

        // Paired wheel marks break up on the trampled, salted landing.
        // The pattern belongs to the floor and survives removal of the well.
        void WellApron(int column,int row)
        {
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int u=column*W+x-56,v=row*H+y-36;
                int d=Math.Abs(u)+2*Math.Abs(v);
                int rise=Math.Max(Math.Abs(u)*2,Math.Max(3*Math.Abs(v),d+12));
                int dirt=Math.Min(100,Math.Max(0,Math.Max(78-rise,24-2*Math.Abs(v))*5+N(15)));
                int c=Mix(0xc18a59,0xe0b579,dirt);
                if(Math.Abs(u)>=24 && Math.Abs(v) is 5 or 6 && N(4)>0)
                    c=Math.Abs(v)==6?0xca915f:0xf3c784;
                if(rise<=56)
                {
                    c=rise<37?0xc4976e:rise<=40?0xb97148:0xe7b678;
                    if(rise is 55 or 56)c=0xb37b4e;
                    if(rise is 52 or 53)c=0xffd591;
                    if(rise>38 && (u==0 || v==0 || Math.Abs(u)==16 && Math.Abs(v)>10))
                        c=0xad6a47;
                }
                Dot(x,y,Tone(c,N(10)-5));
            }
            for(int i=0;i<5;i++)Bar(N(14),N(24),1+N(3),0xba8251);
        }

        // A pale jamb frames an open, transparent gap. When closed the
        // same iron straps extend across the entire wooden leaf.
        void FileDoor(bool reverse,bool shut)
        {
            int hinge=reverse?12:1,other=reverse?1:12;
            Bar(0,20,W,0x73513e);Bar(0,21,W,0xd2b17c);
            if(shut)
            {
                Box(1,3,14,18,Ink);Box(2,4,12,16,0x794333);
                for(int j=2;j<14;j+=3)Box(j,5,1,13,0xa8653f);
                for(int j=6;j<19;j+=9){Bar(1,j,14,Ink);Bar(2,j,12,0x678782);}
                Box(other,10,2,3,Honey);
            }
            else
            {
                Box(hinge,3,3,17,Ink);Box(hinge+1,4,1,15,0xbc7544);
                Bar(hinge,6,3,Chalk);Bar(hinge,15,3,0x879890);
                Box(other,5,2,14,0x41545a);Box(other,5,1,13,0xd5d4b9);
            }
            Bar(0,2,W,0x3a474c);Bar(0,3,W,0x65958c);Bar(1,4,14,Chalk);
        }

        void Setts(int mask,bool pale)
        {
            int mid=pale?0xc7bb98:0xaa6750;
            int low=pale?0xa09583:0x8d5143;
            int high=pale?0xe1d2a8:0xc78159;
            Box(0,0,W,H,mid);
            for(int y=0;y<H;y+=8)
            {
                int crack=(y==8?10:2)+N(3);
                Bar(0,y,W,low);Bar(0,y+1,W,high);
                Box(crack,y+1,1,7,low);
                Bar(N(11),y+2+N(5),N(4)+1,high);
            }
            for(int y=0;y<H;y++)for(int x=0;x<W;x++)
            {
                int d=Margin(mask,x,y);
                if(d<=0)Dot(x,y,low);
                if(d==1)Dot(x,y,high);
                if(d==2)Dot(x,y,pale?0x6c8583:0x8c4431);
            }
        }

        // Expose a face only at the south end of a continuous parapet.
        // Use the same course heights on both sides of every cell joint.
        void Bond(int mask,int v,bool pale)
        {
            bool n=(mask&1)!=0,e=(mask&2)!=0,s=(mask&4)!=0,w=(mask&8)!=0;
            int dark=pale?0x2e3942:0x512b2b,shadow=pale?0x485663:0x713637;
            int mid=pale?0x83969c:0xb25937,cap=pale?0xd5d4b9:0xd89a57;
            int band=pale?0x42737a:0xaa3624,shine=pale?0xfff9dc:0xffdb90;
            int face=s?24:10;
            for(int y=0;y<H;y++)
            {
                int i=y-face;
                int c=i<0?cap:i<2||i>=13?dark:i==2?band:i==3?shine:i==4||i==9?shadow:i>=10?Mix(mid,shadow,50):mid;
                Bar(0,y,W,c);
                if(i<0)
                {
                    if(N(2)==0)Bar(2+N(11),y,1+N(3),Tone(cap,-10));
                    if(!w){Dot(2,y,shine);Dot(3,y,band);}
                    if(!e){Dot(12,y,band);Dot(13,y,mid);}
                }
                else if(i>=5 && i<13 && i!=9)
                {
                    int split=(i<9?4:11)+(v%3)-1;
                    Dot(split,y,shadow);
                    if(i==5 || i==10)Bar(split+1,y,3,Mix(mid,cap,56));
                }
                if(!w){Dot(0,y,dark);Dot(1,y,i<0?mid:shadow);}
                if(!e){Dot(15,y,dark);Dot(14,y,shadow);}
            }
            int a=w?0:1,b=(e?16:15)-a;
            if(!n){Bar(0,0,W,dark);Bar(a,1,b,shine);Bar(a,2,b,band);}
            if(!s){Bar(a,7,b,band);Bar(a,8,b,shine);Bar(a,9,b,mid);}
            if(!w || !e)
            {
                int px=!w?2:10;
                if(!s)
                {
                    Box(px,10,4,13,dark);Box(px+1,10,2,11,band);
                    Bar(px,11,4,cap);Bar(px,19,4,cap);Dot(px+1,16,shine);
                }
            }
            if(pale)for(int j=0;j<3;j++)
            {
                int x=4+N(7),y=3+N(4);Dot(x,y,shine);Dot(x+1,y,shine);
            }
        }

        void FrontierObjects()
        {
            Start(Seal);Foot();
            Box(3,2,3,20,Ink);Box(10,2,3,20,Ink);
            Box(4,2,1,18,Terra);Box(11,2,1,18,Terra);
            Box(0,3,16,13,Ink);Box(1,4,14,11,0xb93223);
            Bar(1,3,14,Honey);Bar(2,2,12,Ink);
            Box(2,5,12,9,0xddaa58);Box(3,5,10,8,Chalk);
            Bar(4,6,7,Umber);Bar(4,8,8,Umber);Bar(4,10,4,Umber);
            Box(9,11,4,4,0x8a2322);Box(10,10,2,7,0xc3331f);Dot(10,11,0xff8540);
            Bar(2,17,5,Ink);Bar(3,18,3,0xf1ab45);

            Start(Freight);Foot();
            Box(0,6,16,15,Ink);Box(1,7,14,12,0x874229);
            for(int y=8;y<=18;y+=3)Bar(1,y,14,Terra);
            Box(1,5,14,5,Ink);Box(2,6,12,3,Honey);
            Box(3,6,2,14,0x512a2b);Box(11,6,2,14,0x512a2b);
            Bar(1,10,14,Straw);Box(6,12,4,4,Chalk);Box(7,14,2,3,0xc92f16);

            Start(Files);Foot();
            Box(1,2,14,20,Ink);Box(2,3,12,17,0x547276);
            Bar(1,2,14,Chalk);Bar(3,3,10,0xd6d1ad);
            for(int y=5;y<=17;y+=4)
            {
                Bar(2,y,12,0x364349);Bar(3,y+1,10,0x9a9885);
                Bar(5,y+1,6,Chalk);Bar(6,y+2,4,0x3c565d);
            }

            for(int i=0;i<2;i++)
            {
                bool pale=i==0;
                Start(pale?Indexer:Consul);
                int fold=pale?0x35515c:0x882d2a,robe=pale?0x8a9d96:0xc94622;
                Foot();Box(4,18,3,4,Ink);Box(9,18,3,4,Ink);
                Box(3,9,10,11,Ink);Box(4,10,8,9,fold);Box(5,11,5,7,robe);
                Box(5,9,2,10,pale?Chalk:Honey);Bar(4,14,8,Ink);Bar(5,14,4,Straw);
                Box(3,2,10,8,Ink);Box(4,4,8,5,Umber);Bar(5,8,5,Terra);
                Dot(6,6,Straw);Dot(9,6,Straw);
                Box(4,1,8,3,Ink);Box(5,1,6,3,pale?Chalk:Honey);
                Bar(2,4,12,Ink);Bar(3,3,10,pale?0xb6c6bf:0xee8739);
                Box(9,11,5,6,Ink);Box(10,11,3,5,Chalk);Bar(10,13,3,fold);
                Bar(2,14,2,Terra);
            }
        }
    }
}
