using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        void Survey()
        {
            bool sand=tool==Tool.SilverSand;
            float reach=Bump(.96f,2.16f,3.53f);
            if(sand)
            {
                float step=S(3.02f,4.02f);
                // Walk alongside the mark instead of reaching across the body.
                Stand(76+R(19*S(1.24f,2.92f))-R(step*20),44,reach,step>0 && step<1);
                int x=85+R(20*S(1.24f,2.92f)),y=44;
                if(t>1.15f)
                {
                    back.Line(85,y,x,y,White,2);
                    if(t>2.38f) for(int d=-1;d<=1;d+=2) back.Line(98,y+d*4,x,y,Silver,2);
                    for(int j=0;j<15;j++) if(85+j<x) back.Dot(85+j,y-2+j%4,Silver);
                }
                if(t<3)
                {
                    front.Oval(x,53,4,3,Tan);
                    Hand(x-2,54);
                    if(t>1.23f) for(int i=0;i<9;i++) front.Dot(x+i%3-1,44+i,White);
                }
                Shine(95,46,4.04f,Foam);
                return;
            }
            float hit=Bump(1.64f,2.12f,2.97f);
            Stand(78,44,hit*.9f);
            int dy=R(10*(1-hit));
            front.Line(88,44+dy,85,66+dy,Ink,4);
            front.Line(88,44+dy,85,66+dy,Tan,2);
            front.Line(88,44+dy,88,49+dy,Silver,3);
            Hand(87,54+dy);
            for(int j=0;j<3;j++)
            {
                float u=U(2.12f+j*.23f,3.65f+j*.23f);
                back.Ring(88,44,R(56*u),R(14*u),Foam,R(204*(1-u)));
            }
            if(t>3.6f)
            {
                front.Box(99,57,71,15,Night);
                front.Text(102,61,"east / far",Foam);
            }
        }

        void Airflow()
        {
            bool fan=tool==Tool.LampveinFan;
            float push=S(1.7f,3.14f);
            int count=fan?14-R(9*push):14;
            int a=109+(fan?0:R(17*push));
            for(int i=0;i<count;i++)
            {
                int x=a+i*7%17-8+Wave(2,3,i),y=49+i*11%18+Wave(2,3,i*.3f);
                back.Oval(x,y,6,5,0x82af59,134);
                back.Oval(x-1,y+2,4,2,Leaf,79);
            }
            Stand(76,44,.56f*Bump(1.5f,2.39f,3.54f));
            float drive=Bump(1.35f,2.01f,2.58f)+Bump(2.58f,3.16f,3.63f);
            if(fan)
            {
                for(int i=0;i<9;i++)
                {
                    float z=.1f*i+.94f-drive;
                    int x=85+R(14*Mathf.Cos(z)),y=54+R(14*Mathf.Sin(z));
                    front.Line(85,54,x,y,i%2==0?Green:Leaf,2);
                    front.Dot(x,y,Light);
                }
                Hand(85,54);
            }
            else
            {
                int gap=7-R(drive*5);
                for(int j=-gap;j<=gap;j++) front.Line(83,55+j,96,55,Bark);
                for(int d=-1;d<=1;d+=2)
                    front.Line(82,55+gap*d,96,55+d,Tan,2);
                front.Line(95,55,100,55,Silver,3);
                Hand(84,55-gap);
            }
            if(push>0 && push<1)
                for(int i=0;i<6;i++)
                {
                    int x=97+R(Mathf.Repeat(1.72f*t+.37f*i,1)*19);
                    front.Line(x,50+i*2,x+6,50+i*2,Foam,1,172);
                }
        }

        void Arc(int x,int y,int u,int v)
        {
            int a=x,b=y;
            for(int i=1;i<=7;i++)
            {
                int c=L(x,u,i/7f)+(i<7?Wave(2,49,i):0),d=L(y,v,i/7f)+(i<7?Wave(4,41,i*4):0);
                front.Line(a,b,c,d,Water,3);
                front.Line(a,b,c,d,White);
                a=c;b=d;
            }
        }
        void Shock()
        {
            bool rod=tool==Tool.DischargeRod;
            float fire=Bump(1.7f,2.66f,3.51f);
            Stand(75,44,.33f*fire,false,fire>.74f);
            if(rod)
            {
                WaterPatch(117,47,12,6);
                int x=90+R(9*fire),y=68-R(15*fire);
                front.Line(82,52,x,y,Ink,5); front.Line(82,52,x,y,Steel,3);
                front.Ring(x,y,3,3,Gold);
                if(t<2.68f)
                {
                    Crystal(L(107,x,S(.52f,1.25f)),L(55,y,S(.52f,1.25f)),Leaf);
                    back.Glow(x,y,16,Foam,144);
                }
                if(t>=2.68f && t<3.43f) Arc(x,y,117,47);
                if(t>=2.7f && t<4.25f)
                {
                    Arc(109,44,126,50);
                    back.Glow(117,47,28,Foam,133);
                }
            }
            else
            {
                if(t<2.68f) { back.Glow(75,55,25,Foam,154); Arc(70,66,80,45); }
                for(int i=0;i<5;i++)
                {
                    front.Line(85+i*2,49,85+i*2,63,Steel);
                    front.Line(84,50+i*3,94,50+i*3,Gold);
                }
                if(t>=2.68f && t<3.5f) Arc(93,55,104,44);
                Burst(104,44,2.77f,Foam);
            }
            Hand(84,53);
        }
        void Brace()
        {
            bool wall=tool==Tool.GripfrondWrap;
            float brace=S(1.43f,2.17f);
            Stand(81+R(brace*3),44,.7f*brace);
            if(wall)
            {
                for(int i=0;i<5;i++)
                {
                    int x=95+i%2*2;
                    back.Box(x,41+i*7,27,7,Ink); back.Box(x+1,42+i*7,25,6,Iron);
                    back.Box(x+1,47+i*7,23,1,Steel);
                    back.Box(x+12+i%3*3,42+i*7,1,6,Deep);
                }
                int a=87+R(8*brace);
                Hand(a,56); front.Line(a-4,52,a-3,57,Green,3); front.Line(a-3,54,a-1,56,Leaf);
            }
            else
            {
                int gap=3+R(2*brace);
                Hand(actorX+6+R(2*brace),52+R(3*brace));
                for(int j=-1;j<=1;j+=2)
                {
                    int x=actorX+gap*j;
                    front.Box(x-3,45,7,5,Ink);
                    front.Box(x-2,46,5,2,Iron);
                    front.Box(x-2,48,5,1,Silver);
                    Burst(x,46,2.17f,Steel,5,9);
                }
            }
            if(t>2.19f) { Shield(83,69,Foam); Shine(83,72,2.2f,Foam); }
        }
        void Lay()
        {
            bool trap=tool==Tool.SpringTrap;
            float step=S(2.23f,3.77f);
            float lower=S(.85f,1.86f), withdraw=S(1.86f,2.4f);
            int stance=78+R(11*lower*(1-withdraw));
            Stand(trap?stance:L(stance,101,step),44,Bump(.8f,1.75f,2.38f),!trap && step>0 && step<1);
            int x=L(87,101,lower),y=L(54,44,lower);
            if(trap)
            {
                WaterPatch(101,44,12,4);
                if(t<3.61f)
                {
                    Plank(front,x-7,y,15,6);
                    front.Line(x-6,y+6,x-3,y+3,Silver,2);
                    front.Line(x+6,y+6,x+3,y+3,Silver,2);
                    Crystal(x,y+5+R(9*(1-S(.31f,.86f))),Foam);
                }
                else
                {
                    back.Oval(101,44,13,5,Foam);
                    back.Line(94,42,100,45,White,2);
                    back.Line(105,43,110,45,White);
                    Burst(101,46,3.61f,Foam,17);
                }
                int frog=L(137,102,step),fy=45+R(9*Mathf.Sin(step*Mathf.PI));
                back.Oval(frog,fy,7,5,Ink);
                back.Oval(frog,fy+1,6,4,Green);
                back.Oval(frog-3,fy+4,2,2,Leaf);
                back.Dot(frog-4,fy+4,Ink);
                back.Line(frog+1,fy-2,frog+7,fy-2,Leaf,2);
            }
            else
            {
                back.Box(x-10,y-2,22,7,Ink);
                back.Box(x-9,y-1,20,5,Plum);
                for(int i=0;i<6;i++) back.Line(x-8+i*3,y,x-6+i*3,y+2,Purple);
                if(step>0 && step<.54f) back.Ring(actorX,44,R(step*17),3,Steel);
                if(step>.8f) { front.Text(113,51,"...",Silver); Shine(113,54,3.83f,Silver); }
            }
            if (withdraw<1) Hand(L(x-4,actorX+6,withdraw),L(y+2,53,withdraw));
        }
    }
}
