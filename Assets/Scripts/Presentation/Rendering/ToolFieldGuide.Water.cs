using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        void Vent(int x,int y,bool frost)
        {
            back.Oval(x,y,16,7,Ink);
            for(int i=0;i<8;i++)
            {
                int dx=R(Mathf.Cos(i*.7854f)*11),dy=R(Mathf.Sin(i*.7854f)*4);
                back.Oval(x+dx,y+dy,5,4,Iron);
                back.Oval(x+dx,y+dy+1,4,2,frost?Foam:Steel);
                back.Dot(x+dx-2,y+dy+2,White);
            }
            back.Oval(x,y+2,8,3,Deep);
            back.Glow(x,y+3,16,frost?Foam:Silver,75);
            for(int i=0;i<14;i++)
            {
                float u=Mathf.Repeat(t*(frost?.38f:.64f)+.139f*i,1);
                int a=x+i%9-4+Wave(3,3,i),b=y+3+R(u*24);
                if(frost) back.Box(a,b,2,1,White,R(220*(1-u)));
                else back.Oval(a,b,2+R(5*u),3+R(3*u),Silver,R(86*(1-u)));
            }
        }

        void Bank(int tint)
        {
            WaterPatch(146,48,48,23,tint);
            for(int i=0;i<10;i++)
            {
                int x=119+(i*19)%59,y=30+(i*31)%36;
                back.Line(x,y,x+2+Wave(2,2,i),y,Foam,1,105);
                int r=104+i*4;
                back.Line(r,63+i%5,r+Wave(2,2,i),71+i%6,Green,2);
                back.Dot(r,71+i%6,Straw);
            }
            Ripple(163,42,Mathf.Repeat(.56f*t,1));
        }
        void Fishing()
        {
            Bank(0x268a9c);
            if(tool==Tool.KnotflaxCastNet) { work.CastNet(122,47,false); return; }
            bool small=tool==Tool.WovenFishTrap;
            float reach=Bump(1,1.83f,2.51f);
            Stand(76+R(3*reach),44,reach,t<.42f);
            if(t<3.1f)
            {
                int fishX=122+Wave(5,3);
                Fish(back,fishX,47+Wave(1,5));
                Ripple(fishX,46,Mathf.Repeat(.92f*t,1),10);
            }
            {
                float set=S(.7f,1.64f);
                int x=L(86,94,set),y=L(57,48,set),w=small?8:11;
                back.Oval(94,43,w,3,Ink,135);
                front.Oval(x,y,w,6,Ink);
                front.Oval(x,y,w-1,5,small?Umber:Wood);
                for(int j=-4;j<=4;j+=2)
                    front.Line(x-w+3,y+j,x+w-3,y+j,small?Tan:Straw);
                for(int j=-w+3;j<w-2;j+=4) front.Line(x+j,y-4,x+j+1,y+4,Bark,2);
                front.Oval(x+w-2,y,3,4,Tan); front.Oval(x+w-2,y,2,3,Ink);
                if(t<1.91f) Hand(x-w+2,y+1);
                if(t>=1.85f && t<3.66f) Clock(96,66,U(1.85f,3.66f));
                if(t>=3.1f)
                {
                    float take=S(3.1f,3.76f);
                    Fish(front,L(122,94,take),L(47,50,take)+R(4*Mathf.Sin(take*Mathf.PI)));
                    Ripple(111,48,(t-3.2f)*2);
                    Shine(94,53);
                }
            }
        }

        void Vessels()
        {
            bool drink=tool==Tool.SunbladderShell, pour=tool==Tool.GreybladderCup;
            int liquid=tool==Tool.LiquidFlask?0x76c2c7:tool==Tool.ClayFlask?0x829041:Water;
            int capacity=tool switch
            {
                Tool.Waterskin or Tool.DrawgourdShell=>3, Tool.SunbladderShell=>2,
                Tool.TonicFlask or Tool.RaingourdCup=>4, Tool.GreybladderCup=>6, _=>12
            };
            float dip=Bump(.83f,1.88f,3.94f),fill=S(1.88f,3.04f);
            if(!drink && !pour) Bank(liquid);
            float level=drink?(1-fill)/2:pour?1-fill/6:fill;
            int x=L(88,drink?87:pour?93:101,dip),y=L(51,drink?56:pour?50:41,dip);
            Stand(77+R((drink?0:pour?5:11)*dip),44,drink?0:dip);
            if(tool==Tool.Waterskin)
            {
                work.Skin(x,y);
            }
            else if(pour || tool==Tool.RaingourdCup)
            {
                front.Oval(x,y+4,6,5,Ink); front.Oval(x,y+4,5,4,pour?Steel:Tan);
                front.Box(x-6,y+6,13,3,pour?Silver:Gold);
                front.Oval(x,y+8,5,1,level>.3f?Water:Umber);
                if(pour)
                {
                    WaterPatch(99,42,R(10*fill),R(3*fill));
                    if(t>1.88f && t<3.05f)
                    {
                        front.Line(x+4,y+8,99,54,Foam,2);
                        front.Line(99,54,99,43,Water,2);
                        Ripple(99,42,Mathf.Repeat(t*3,1),7);
                    }
                }
            }
            else if(drink || tool==Tool.DrawgourdShell)
            {
                front.Oval(x,y+4,6,5,Ink); front.Oval(x,y+4,5,4,drink?Fire:Green);
                front.Line(x,y+6,x-(drink?3:0),y+11,Ink,6);
                front.Line(x,y+5,x-(drink?3:0),y+11,drink?Gold:Leaf,4);
                front.Line(x+3,y+5,x+3,y+3,GoldLight);
            }
            else Bottle(front,x,y,liquid,level,tool==Tool.ClayFlask?Tan:tool==Tool.TonicFlask?Purple:Silver);
            Hand(x-4,y+4);
            if(!drink && !pour)
            {
                Ripple(103,45,(t-1.85f)*1.3f,11);
                Burst(104,46,2.85f,Foam,8,11);
            }
            int count=R(level*capacity);
            for(int i=0;i<capacity;i++)
            {
                int a=96-capacity*2+4*i;
                front.Box(a,29,4,7,Ink); front.Box(a+1,30,2,5,i<count?liquid:Iron);
                if(i<count) front.Box(a+1,34,2,1,White);
            }
            Shine(drink?77:pour?100:88,drink?66:pour?45:60,3.81f,Foam);
        }

        void Pump()
        {
            bool intake=tool==Tool.CampPumpIntake;
            int c=intake?0x98ab4f:Water;
            float flow=S(1.5f,3.75f);
            int stroke=t>1.4f && t<3.78f?R(5-5*Mathf.Cos((t-1.4f)*7.9f)):0;
            WaterPatch(50,44,26-R(8*flow),12-R(3*flow),c);
            if(flow>0) WaterPatch(125,43,2+R(18*flow),1+R(7*flow),c);
            if(intake)
            {
                Plank(back,64,42,5,13); Plank(back,73,42,5,13);
                Plank(back,62,51,18,5);
            }
            Stand(81,48,stroke*.08f);
            back.Line(63,43,74,49,Ink,5);
            back.Line(63,43,74,49,Steel,3);
            back.Line(74,49,93,44,Ink,5);
            back.Line(74,49,93,44,Steel,3);
            front.Box(91,42,12,19,Ink); front.Box(92,43,10,17,Wood);
            for(int i=0;i<3;i++) front.Box(92,44+i*7,10,2,Tan);
            front.Box(94,46,2,12,Straw);
            front.Line(97,59,97,70-stroke,Steel,3);
            front.Line(88,70-stroke,102,70-stroke,Ink,5);
            front.Line(88,70-stroke,102,70-stroke,Tan,3);
            front.Line(102,53,117,53,Ink,5); front.Line(102,53,117,53,Steel,3);
            front.Line(117,54,117,50,Silver,3);
            if(flow>0 && flow<1)
            {
                front.Line(117,50,118,43,c,3);
                Ripple(119,43,Mathf.Repeat(t*2,1),9);
            }
            Hand(89,70-stroke);
            Shine(121,45,3.8f,Foam);
        }

        void Condense()
        {
            Vent(105,46,false);
            float reach=Bump(.51f,1.48f,4.5f),full=S(2.36f,3.36f);
            int x=L(96,105,reach),y=L(69,61,reach);
            Stand(78,44);
            front.Oval(x,y,10,4,Ink);
            front.Oval(x,y+1,9,3,Tan);
            front.Line(x-8,y,x+8,y,Steel,2);
            front.Line(x-9,y,87,61,Silver,3);
            front.Line(x+8,y+1,119,y+1,Iron,4);
            front.Line(119,y+1,119,59,Silver,3);
            Hand(86,61);
            Bottle(front,119,42,Water,full);
            if(t>=2 && t<3.5f) front.Oval(119,58-R(Mathf.Repeat(t*3,1)*5),1,1,Foam);
            Shine(119,51,3.76f,Foam);
        }
    }
}
