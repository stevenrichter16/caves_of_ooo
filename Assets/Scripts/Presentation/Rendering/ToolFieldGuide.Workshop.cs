using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        void Anvil(int x,int y)
        {
            back.Oval(x,y,15,4,Ink,140);
            Plank(back,x-10,y,20,8);
            back.Box(x-8,y+7,16,3,Ink);
            back.Box(x-4,y+9,8,6,Iron);
            for(int j=0;j<5;j++)
            {
                int w=8+j*2;
                back.Box(x-w,y+11+j,w+9,1,Iron);
                back.Dot(x-w,y+11+j,Steel);
            }
            back.Box(x-15,y+15,25,2,Steel);
            back.Box(x-15,y+16,25,1,Silver);
            back.Line(x+4,y+13,x+7,y+13,Deep);
        }
        void Coil(int x,int y,int color=Straw)
        {
            for(int i=-2;i<=2;i+=2)
            {
                front.Ring(x+i,y,4,4,Ink);
                front.Ring(x+i,y,4,3,color);
            }
        }
        void Smith()
        {
            bool bench=tool==Tool.CampBench,nozzle=tool==Tool.TinkersForge;
            if(bench) Bench(106,40);
            else Anvil(103,38);
            if(nozzle) Hearth(133,50,.9f);
            float wind=Bump(.91f,1.54f,1.98f)+Bump(2.21f,2.88f,3.29f);
            float hit=Bump(1.73f,1.98f,2.39f)+Bump(3.04f,3.29f,3.83f);
            Stand(76+R(hit*3),44,.42f*hit,false,hit>.61f);
            if(t<3.29f)
            {
                if(bench || nozzle)
                {
                    Spike(back,100,57);
                    if(bench) Coil(114-R(S(1.92f,3.22f)*10),58);
                    else for(int i=0;i<2;i++)
                        Plank(back,L(110+i*7,99+i*3,S(1.64f,3.12f)),55,7,6);
                }
                else
                {
                    back.Box(94,55,14,5,Ink);
                    back.Box(95,56,12,3,Steel);
                    back.Box(95,58,12,1,Silver);
                    if(t>1.98f) back.Line(93,55,99,57,White,2);
                }
            }
            else
            {
                if(bench)
                {
                    front.Line(94,56,114,62,Ink,5);
                    front.Line(94,56,114,62,Steel,3);
                    front.Line(94,56,103,59,Tan,3);
                    front.Ring(114,62,3,3,Gold);
                }
                else if(nozzle)
                {
                    for(int i=0;i<13;i++) front.Box(95+i,55,1,4+i/2,i%3==0?Tan:Wood);
                    front.Oval(108,60,2,5,Steel);
                    front.Oval(108,60,1,3,Ink);
                }
                else Spike(back,102,56);
                Shine(104,61,3.75f,Foam);
            }
            Swing(actorX+8-R(6*wind),actorY+14+R(6*wind+hit),67+66*wind-72*hit,true);
            Burst(100,59,1.98f,Gold);
            Burst(100,59,3.29f,Gold,12,21);
        }
        void Patch()
        {
            float reach=Bump(.97f,1.71f,2.4f)+Bump(2.43f,3.09f,3.72f);
            Stand(78+R(reach*4),44,.57f*reach);
            Bench(105,41);
            back.Box(88,55,35,4,Bark);
            back.Box(89,56,33,3,Tan);
            back.Line(90,58,120,58,Straw);
            if(t<3.15f)
            {
                back.Line(94,58,98,54,Ink,2);
                if(t<1.78f) back.Line(98,54,103,58,Ink,2);
                Plank(front,82+R(reach*10),55,8,6);
            }
            Hand(84+R(10*reach),56);
            Burst(96,58,1.78f,Tan,6,9); Burst(96,58,3.13f,Straw,7,9);
            if(t>=3.15f)
            {
                back.Box(94,56,10,3,Wood);
                back.Box(93,58,11,1,Gold);
                Shine(99,58);
            }
        }
        void Distill()
        {
            bool mire=tool==Tool.CampStill;
            Stand(71,44,.6f*Bump(.96f,1.71f,2.48f));
            if(mire) Hearth(96,37,.76f);
            else Plank(back,82,42,32,6);
            back.Oval(96,55,12,10,Ink);
            back.Oval(96,55,11,9,Wood);
            back.Oval(94,57,8,6,Tan);
            back.Line(88,57,91,61,Gold,2);
            back.Box(83,59,26,3,Umber);
            back.Box(84,61,23,1,Gold);
            back.Box(92,62,8,6,Tan);
            back.Line(97,66,120,66,Ink,5);
            back.Line(97,66,120,66,Tan,3);
            back.Line(120,66,120,58,Silver,3);
            for(int i=0;i<5;i++) back.Line(106+i*2,64,108+i*2,69,Straw);
            float fill=S(2.4f,3.82f);
            if(t<2.33f)
            {
                float tilt=S(.62f,1.66f);
                int x=81+R(7*tilt),y=49+R(10*tilt);
                Bottle(front,x,y,mire?Green:Gold,1-S(1.33f,2.27f));
                Hand(x-4,y+4);
                if(tilt>.8f) front.Line(x+1,y+10,95,65,mire?Green:Gold,2);
                if(!mire)
                {
                    Crystal(L(109,96,S(.86f,1.87f)),L(74,64,tilt),White);
                    Crystal(L(100,95,S(.8f,1.75f)),L(77,63,tilt),Red);
                }
            }
            else
            {
                for(int i=0;i<6;i++)
                {
                    float u=Mathf.Repeat(t+i*.19f,1);
                    back.Oval(96+Wave(4,4,i),67+R(u*13),3,2,White,R(90*(1-u)));
                }
            }
            if(fill>0 && fill<1) front.Oval(120,58-R(Mathf.Repeat(t*3,1)*6),1,1,mire?Foam:Gold);
            Bottle(front,120,41,mire?Water:Gold,fill);
            Shine(120,53,3.86f,mire?Foam:Gold);
        }
        void Proof()
        {
            float soak=Bump(1,2.2f,3.93f);
            Stand(76,44,soak);
            for(int i=0;i<2;i++)
            {
                Plank(back,89+i*25,40,5,11);
                if(t<1.8f) Plank(back,123+i*8,44,8,7);
            }
            if(t<1.8f) Bottle(back,128,53,Fire,1);
            back.Oval(104,53,18,6,Bark);
            back.Oval(104,54,17,4,Red);
            back.Glow(104,55,25,Fire,79);
            int y=63-R(12*soak);
            int color=t<3?Steel:Red;
            back.Box(93,y-8,14,15,Ink);
            back.Box(94,y-7,12,13,color);
            back.Line(93,y+5,89,y+1,color,5);
            back.Line(106,y+5,111,y+1,color,5);
            back.Oval(100,y+6,3,2,Night);
            back.Box(94,y-6,12,2,Gold);
            Hand(87,y+2);
            Plank(front,86,44,36,10);
            for(int i=-1;i<=1;i+=2) front.Box(103+12*i,45,2,9,Iron);
            Burst(99,55,1.81f,Gold);
            if(t>3.7f) { Shine(102,y+2); front.Text(116,65,"+25",GoldLight); }
        }
        void Write()
        {
            bool book=tool==Tool.WritingInkVial;
            float use=Bump(1,2.3f,3.79f);
            Stand(76+R(4*use),44,use*.4f);
            Bench(105,40);
            int x=86+R(6*use),y=54+R(use*5);
            if(book)
            {
                back.Box(94,54,25,12,Umber);
                back.Box(95,56,23,10,GoldLight);
                back.Line(106,56,106,65,Tan);
                for(int i=0;i<4;i++) back.Line(97,64-i*2,103,64-i*2,Umber);
                for(int i=0;i<R(S(1.79f,3.49f)*4);i++) back.Line(109,64-i*2,115,64-i*2,Plum);
                Bottle(back,121,55,Plum,1-.2f*S(1.5f,3.52f));
                front.Line(x-2,y+8,x+17,y+Wave(2,9),Ink,3);
                front.Line(x-2,y+8,x+17,y+Wave(2,9),Tan);
                front.Line(x-2,y+8,x+2,y+6,White,3);
                Hand(x+1,y+6);
                Shine(111,64,3.81f,Purple);
            }
            else
            {
                if(t<3.1f)
                {
                    Bottle(front,x,y,Plum,1-S(1.57f,3.11f),Gold);
                    Hand(x-4,y+3);
                    if(t>1.58f) front.Line(x+2,y+11,104,65,Purple,2);
                }
                Bottle(front,104,54,Plum,S(1.57f,3.11f));
                Shine(104,64);
            }
        }
    }
}
