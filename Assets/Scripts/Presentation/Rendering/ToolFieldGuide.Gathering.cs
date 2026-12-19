using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        void DrawLesson()
        {
            switch(tool)
            {
                case Tool.Hatchet: case Tool.WoodenHoe: SwingWork(); break;
                case Tool.Dagger: case Tool.ShortSword: Leather(); break;
                case Tool.HandSieve: case Tool.SeedFrame: Separate(); break;
                case Tool.Scraper: case Tool.CampSettlingTray: Collect(); break;
                case Tool.CampFishTrap: case Tool.WovenFishTrap: case Tool.KnotflaxCastNet: Fishing(); break;
                case Tool.Waterskin: case Tool.DrawgourdShell: case Tool.RaingourdCup:
                case Tool.LiquidFlask: case Tool.ClayFlask: case Tool.TonicFlask:
                case Tool.GreybladderCup: case Tool.SunbladderShell: Vessels(); break;
                case Tool.HandPump: case Tool.CampPumpIntake: Pump(); break;
                case Tool.SteamCondenser: Condense(); break;
                case Tool.SmithAnvil: case Tool.Warhammer: case Tool.PeatMallet:
                case Tool.CampBench: case Tool.TinkersForge: Smith(); break;
                case Tool.AbandonedFieldWorkRig: Patch(); break;
                case Tool.AlchemyStill: case Tool.CampStill: Distill(); break;
                case Tool.CampTrough: Proof(); break;
                case Tool.InkVial: case Tool.WritingInkVial: Write(); break;
                case Tool.FlintStriker: case Tool.WickrushCandle: case Tool.Torch:
                case Tool.CampHearth: case Tool.HearthNozzle: Heat(); break;
                case Tool.PeatlanternCup: case Tool.GlowQuartz: Illuminate(); break;
                case Tool.CampBedroll: case Tool.CampAwning: Shelter(); break;
                case Tool.CampBox: case Tool.BaseChest: case Tool.CampGuard: Storage(); break;
                case Tool.TimberWallPanel: case Tool.HingedTimberDoor:
                case Tool.IronSpikeComponent: case Tool.FieldHaftComponent: Building(); break;
                case Tool.CargoSled: Haul(); break;
                case Tool.SoundingRod: case Tool.SilverSand: Survey(); break;
                case Tool.LampveinFan: case Tool.HandBellows: Airflow(); break;
                case Tool.DischargeRod: case Tool.GroundwireScreen: Shock(); break;
                case Tool.GripfrondWrap: case Tool.IronshodBoots: Brace(); break;
                case Tool.SpringTrap: case Tool.HushStrip: Lay(); break;
            }
        }

        // The upper hand drives a rotating haft. Draw the cutting edge on its
        // own perpendicular axis so the edge reaches the work on the downstroke.
        void Swing(int x,int y,float degrees,bool hammer=false) => work.Swing(x,y,degrees,hammer);

        void SwingWork() => work.SwingWork();

        void Leather()
        {
            bool sword=tool==Tool.ShortSword;
            float cut=work.Cutting;
            Stand(77+R(3*cut),44,.55f*cut,false,cut>.72f);
            Bench(108,41);
            if(t<3.27f)
            {
                back.Box(94,55,23,6,Ink);
                back.Box(95,56,21,4,Wood);
                back.Line(96,60,114,60,Tan);
                if(sword)
                {
                    back.Box(99,57,12,10,Umber);
                    back.Box(98,64,15,4,Wood);
                    back.Oval(105,67,3,2,Ink);
                    back.Line(100,61,110,61,Straw);
                    back.Dot(109,62,Gold);
                }
                if(t>2.11f) back.Line(101,55,101,60,Ink);
            }
            else
            {
                if(sword) { Plank(back,97,56,15,6); back.Line(103,58,107,61,Straw); }
                else for(int i=0;i<3;i++) back.Oval(103+i*4,58,2,3,i==1?Tan:Wood);
                Shine(105,61);
            }
            int x=actorX+7+R(cut*4),y=actorY+14+R((1-cut)*3);
            int end=x+(sword?17:10),top=y+R(9-cut*11);
            front.Line(x,y,end,top,Ink,5);
            front.Line(x,y,end,top,Steel,3);
            front.Line(x,y+1,end,top+1,White);
            front.Line(x+2,y-3,x+3,y+4,Gold,2);
            Hand(x,y);
            Burst(101,57,2.11f,Tan,4,8);
            Burst(104,57,3.27f,Tan,5,9);
        }

        void Separate()
        {
            bool frame=tool==Tool.SeedFrame;
            float shake=work.Shaking;
            int dx=R(shake*Wave(4,22)),x=98+dx,y=60+R(shake*Wave(1,14));
            Stand(79,44,.36f*shake);
            if(frame)
            {
                Plank(back,88,42,5,29);
                Plank(back,118,42,5,29);
                Plank(back,86,68,39,5);
                back.Line(90,62,92,71,Straw); back.Line(112,61,119,71,Straw);
                x+=5;
            }
            back.Oval(102,43,16,4,Ink,140);
            Plank(back,88,44,28,5);
            int n=R(16*(1-S(1.5f,3.4f)));
            for(int i=0;i<n;i++) front.Line(x-7+i,y,x-6+i,y+1+i%3,frame?Straw:Steel);
            for(int i=-8;i<=8;i+=2) front.Line(x+i,y,x+i+2,y-4,Steel);
            front.Line(x-10,y+1,x+10,y+1,Tan,2);
            front.Line(x-8,y-3,x+8,y-3,Silver);
            front.Line(x-12,y,x-9,y-3,Wood,3);
            front.Line(x+10,y,x+8,y-3,Wood,3);
            Hand(x-10,y-1);
            for(int i=0;i<28;i++)
            {
                float d=t-1.45f-i*.06f;
                if(d<0) continue;
                float u=Mathf.Clamp01(d*2.4f);
                int dest=101+(i%2==0?7:-6)+i%5-2;
                int color=frame?(i%2==0?Straw:Leaf):(i%2==0?Silver:White);
                front.Box(L(x+i%12-6,dest,u),L(y-4,49+i%3,u*u),2,1,color);
            }
            Shine(102,51);
        }

        void Collect()
        {
            bool tray=tool==Tool.CampSettlingTray;
            float reach=work.Collecting;
            Stand(76,44,reach);
            if(tray)
            {
                WaterPatch(136,53,17,9,0x4d99a8);
                Ripple(133,54,Mathf.Repeat(.67f*t,1));
                int y=49+R(6*(1-S(.6f,1.7f)));
                for(int i=-1;i<=1;i++) back.Line(100+i*8,y-5,100+i*7,y,Ink,3);
                back.Oval(100,y,12,4,Bark); back.Oval(100,y+1,12,3,Tan); back.Oval(100,y+2,10,2,Umber);
                for(int i=0;i<R(12*S(1.6f,3.65f));i++) back.Box(94+i,y+2+i%2,2,1,Foam);
                if(t<3.7f) Hand(87,y);
                if(t>1.6f && t<3.78f) Clock(101,68,U(1.6f,3.78f));
                if(t>=3.7f) { front.Oval(100,52+R(7*S(3.7f,4.24f)),4,2,Foam); Shine(100,59); }
            }
            else
            {
                Vent(109,47,true);
                work.Scrape(100,50,reach);
            }
        }

        void Clock(int x,int y,float u)
        {
            front.Oval(x,y,6,6,Night);
            front.Ring(x,y,6,6,Gold);
            int a=x+R(4*Mathf.Sin(u*Mathf.PI*2)),b=y+R(4*Mathf.Cos(u*Mathf.PI*2));
            front.Line(x,y,a,b,White);
            front.Line(x,y,x+R(3*Mathf.Sin(u*Mathf.PI)),y+R(3*Mathf.Cos(u*Mathf.PI)),Tan);
        }
        void Crystal(int x,int y,int color) => work.Crystal(x,y,color);
    }
}
