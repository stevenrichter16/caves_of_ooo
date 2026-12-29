using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        void Heat()
        {
            float reach=Bump(.91f,2.17f,3.91f);
            Stand(76+R(reach*4),44,.37f*reach);
            if(tool==Tool.FlintStriker)
            {
                back.Oval(105,44,15,4,Ink);
                back.Oval(105,44,12,3,Plum);
                back.Line(95,45,105,46,Purple);
                int d=R(6*Bump(1.31f,2.1f,2.57f));
                front.Line(84+d,57,90+d,51,Steel,4);
                front.Line(84+d,58,90+d,52,Silver);
                front.Ring(91,51,4,3,Iron);
                Hand(84+d,56);
                Burst(97,48,2.1f,Gold);
                FireAt(105,44,S(2.15f,2.96f));
                if(t>2.1f) front.Line(98,46,111,46,Gold);
                return;
            }
            if(tool==Tool.HearthNozzle)
            {
                Hearth(58,43);
                float thaw=S(2.34f,3.65f);
                WaterPatch(110,45,13,4,0x4a7aa7);
                if(thaw<1)
                {
                    back.Oval(110,46,R(13*(1-thaw)),4,Foam);
                    for(int i=0;i<4;i++) back.Line(101+i*5,46,106+i*5,47,White,1,R(255*(1-thaw)));
                }
                back.Line(61,55,75,49,Iron,4); back.Line(75,49,88,55,Steel,3);
                front.Line(83,55,93,53,Wood,5); front.Line(85,57,94,55,Straw,2);
                front.Line(94,50,94,57,Silver,2); Hand(86,55);
                if(t>=1.5f && t<3.43f)
                {
                    for(int i=0;i<17;i++)
                    {
                        float u=Mathf.Repeat(2.4f*t+i*.169f,1);
                        front.Line(95+R(15*u),53-R(6*u)+i%4,98+R(14*u),52-R(6*u)+i%4,i%3==0?Gold:Red);
                    }
                    back.Glow(106,51,21,Fire,106);
                }
                if(t>3.47f) Ripple(111,46,U(3.5f,4.6f),11);
                return;
            }
            Hearth(104,40);
            if(tool==Tool.CampHearth)
            {
                int x=L(88,104,reach),y=L(55,60,reach);
                front.Line(84,54,x+7,y,Wood,2);
                Fish(front,x,y,t>=3.17f);
                Hand(85,54);
                Burst(103,62,2.43f,Gold,6,9);
                Shine(90,58,4);
                return;
            }
            bool candle=tool==Tool.WickrushCandle;
            int tx=L(85,100,reach),ty=L(candle?62:70,57,reach);
            int hx=L(84,90,reach),hy=54;
            front.Line(hx,hy-3,tx,ty,Ink,candle?6:5);
            front.Line(hx,hy-3,tx,ty,candle?GoldLight:Tan,3);
            if(!candle) front.Line(tx,ty,tx,ty-4,Umber,6);
            else front.Line(tx,ty,tx,ty+2,Ink);
            Hand(hx,hy);
            FireAt(tx,ty+1,(candle?.43f:.82f)*S(1.9f,2.38f));
        }

        void Illuminate()
        {
            bool quartz=tool==Tool.GlowQuartz;
            float bend=Bump(1.16f,2.25f,3.13f),lit=S(1.91f,2.56f);
            Stand(78,44,bend);
            int x=87+R(lit*8),y=57-R(11*lit);
            int c=quartz?Foam:Leaf;
            if(t<2.55f) Hand(x-3,y);
            back.Glow(x,y,R(49*lit),c,145+Wave(19,4));
            if(quartz)
            {
                Crystal(x,y,Foam);
                if(lit>.4f)
                {
                    front.Line(x+2,y+3,x-1,y,Blue);
                    front.Line(x-1,y,x+1,y-2,Blue);
                }
                Burst(x,y,2.2f,Foam);
            }
            else
            {
                front.Line(x,y-3,x,y+2,Umber,5);
                front.Oval(x,y+4,7,4,Green);
                front.Oval(x,y+5,6,2,Leaf);
                front.Line(x-3,y+5,x+3,y+5,GoldLight);
            }
            Shine(x,y+4,2.47f,c);
        }

        void Shelter()
        {
            bool bed=tool==Tool.CampBedroll;
            float open=S(.68f,1.5f),step=S(1.7f,3.13f);
            float release = S(1.44f,1.93f);
            float bend = Bump(.36f,.79f,bed ? 1.92f : 1.41f);
            Stand(L(75,106,step),44,bend,step>0 && step<1);
            int x=L(88,106,open);
            if (release<1)
            {
                int rim = x-(bed ? R(6+12*open) : L(4,20,open));
                int high = bed ? 48 : L(48,60,open);
                Hand(L(rim,actorX+6,release),L(high,53,release));
            }
            if(bed)
            {
                int w=R(6+12*open);
                back.Oval(x,44,w+2,7,Ink,117);
                back.Box(x-w,39,2*w,11,Ink);
                back.Box(x-w+1,40,2*w-2,9,Tan);
                for(int i=0;i<2*w-3;i+=3) back.Line(x-w+1+i,40,x-w+2+i,48,Umber);
                back.Box(x-w+1,41,6,8,GoldLight);
                // The sleeping traveler rests across the mat.
                float lay=S(3.32f,3.92f);
                player.transform.localRotation=Quaternion.Euler(0,0,90*lay);
                actorX+=R(10*lay);
                if(t>3.94f)
                {
                    front.Text(88,61+Wave(1,4),"z",Silver);
                    front.Text(95,67+Wave(1,3),"Z",White);
                }
            }
            else
            {
                back.Oval(x,45,R(25*open),7,Night,164);
                int top=L(48,73,open),w=L(7,23,open);
                for(int j=-1;j<=1;j+=2)
                {
                    int a=x+j*(w-3);
                    back.Line(a,45,a,top,Ink,4); back.Line(a,45,a,top,Tan,2);
                }
                for(int i=-w;i<=w;i++)
                {
                    int y=top+6-Mathf.Abs(i)/3;
                    back.Box(x+i,y-4,1,6,i%8==0?Tan:i%8==1?Straw:Wood);
                    back.Dot(x+i,y+2,Gold);
                    back.Dot(x+i,y-5,Bark);
                }
                for(int i=0;i<4;i++) back.Line(89+i*11,90,82+i*11,78,Gold,2,129);
                if(t>3.14f) Shine(106,66,3.82f,Light);
            }
        }

        void Chest(int x,int y,bool big,float opening)
        {
            int w=big?14:11;
            back.Oval(x,y,w+3,4,Ink,137);
            Plank(back,x-w,y,2*w+1,12);
            back.Box(x-w+1,y+10,2*w-1,3,Ink);
            for(int i=-1;i<=1;i+=2) back.Box(x+i*(w-4),y+1,2,10,Iron);
            int lidY=y+11+R(opening*8);
            Plank(back,x-w-1,lidY,w*2+3,6);
            if(opening>.2f) back.Box(x-w,lidY-3,2*w+1,3,Bark);
            back.Box(x-2,y+8,5,5,Ink);
            back.Box(x-1,y+9,3,3,Gold);
            back.Dot(x,y+9,Bark);
        }
        void Shield(int x,int y,int color)
        {
            for(int j=0;j<9;j++)
            {
                int r=Mathf.Min(j+1,5);
                front.Box(x-r,y+j,2*r+1,1,Ink);
                front.Box(x-r+1,y+j,2*r-1,1,color);
                front.Dot(x-r+1,y+j,White);
                front.Dot(x+1,y+j,Iron);
            }
            front.Box(x-5,y+9,11,1,White);
        }
        void Storage()
        {
            bool big=tool==Tool.BaseChest,guard=tool==Tool.CampGuard;
            float open=Bump(.88f,1.62f,4.12f),reach=Bump(1.53f,2.41f,3.43f);
            Stand(78+R(4*reach),44,reach*.31f);
            Chest(104,43,big,guard?0:open);
            if(guard)
            {
                int y=L(40,53,S(.3f,1.43f));
                for(int i=0;i<2;i++) Plank(back,118+i*17,42,5,y-25);
                Plank(back,116,y,27,6);
                if(t>2.2f)
                {
                    front.Line(109,60,128,60,Light,1,171);
                    Shield(105,61,Light);
                    Shine(104,67);
                }
            }
            else
            {
                int x=L(86,104,S(1.51f,2.73f)),y=55+R(12*reach)-R(8*S(2.56f,3.24f));
                if(t<3.12f)
                {
                    if(big) Spike(front,x,y); else Coil(x,y);
                }
                Shine(104,59);
            }
            if(t<3.37f) Hand(85+R(8*reach),54+R(8*reach));
        }

        void Building()
        {
            bool wall=tool==Tool.TimberWallPanel,door=tool==Tool.HingedTimberDoor;
            float reach=Bump(1.13f,2.54f,3.85f);
            Stand(78+R(3*reach),44,.41f*reach);
            int h=wall?L(7,31,S(1.36f,3.32f)):31;
            int w=door?L(22,3,S(1.91f,3.25f)):22;
            back.Oval(105,43,19,5,Ink,133);
            if(!wall)
            {
                back.Box(92,43,26,31,Ink,210);
                Plank(back,90,43,5,33); Plank(back,115,43,5,33);
                Plank(back,89,72,32,6);
            }
            for(int i=0;i<w;i++)
            {
                int a=116-i;
                back.Box(a,43,1,h,i%5==0?Bark:i%5==1?Tan:Wood);
            }
            for(int j=0;j<2;j++) back.Box(117-w,45+j*(h-6),w,3,Umber);
            if(wall) Burst(100,43,3.34f,Tan);
            else back.Oval(119-w,57,1,1,Gold);
            if(door)
            {
                if(t>3.19f)
                {
                    float u=S(3.4f,4.94f);
                    actorX=L(78,103,u); moving=u>0 && u<1;
                }
            }
            else if(!wall)
            {
                int x=L(87,95,S(1.04f,2.57f));
                bool spike=tool==Tool.IronSpikeComponent;
                if(spike) Spike(front,x,53);
                else Plank(front,x-7,53,18,5);
                if(t>2.6f) { front.Box(91,52,3,8,Steel); Shield(105,61,Gold); }
            }
            if(t<3.17f) Hand(85+R(reach*9),55);
        }

        void Haul()
        {
            float fit=S(.83f,1.75f),haul=S(2.19f,4.85f);
            int x=L(61,114,haul),y=44+R(fit*4);
            Stand(x+28,44,Bump(.69f,1.31f,1.95f),haul>0 && haul<1);
            int a=x+R((1-fit)*16);
            for(int i=0;i<2;i++)
            {
                Plank(back,a-15,42+i*4,30,4);
                back.Line(a+14,42+i*4,a+19,46+i*4,Tan,2);
            }
            Plank(back,x-12,y,24,5);
            Timber(back,x,y+5); Timber(back,x,y+13);
            back.Line(x-6,y+2,x-6,y+22,Gold,2);
            back.Line(x+7,y+2,x+7,y+22,Gold,2);
            if(t>1.7f)
            {
                int grip = x+34-R(2*Bump(1.8f,2.2f,2.53f));
                back.Line(x+13,46,grip,53,Straw);
                Hand(grip,53);
            }
            if(haul>0) for(int j=0;j<2;j++) back.Line(48,42+4*j,x-14,42+4*j,Bark,1,145);
        }
    }
}
