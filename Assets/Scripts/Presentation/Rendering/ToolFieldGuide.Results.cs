using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        void Tag(int x,int y,string label,int color)
        {
            int w=label.Length*6;
            y=Mathf.Clamp(y,20,81);
            front.Box(x-w/2-2,y-1,w+3,9,Night,228);
            front.Text(x-w/2,y,label,color);
        }
        void Steam(int x,int y)
        {
            for(int i=0;i<12;i++)
            {
                float u=Mathf.Repeat(t*.8f+i*.193f,1);
                front.Oval(x+Wave(7,3,i*.64f),y+R(24*u),3+R(u*3),3,Silver,R(112*(1-u)));
            }
        }
        void Mark(int x,int y,Effect state)
        {
            int top=y+24;
            switch(state)
            {
                case Effect.Burn: case Effect.PushFire:
                    FireAt(x,y+1,.77f);
                    break;
                case Effect.Triple:
                    Mark(x,y,Effect.Wet); Mark(x,y,Effect.Spark); Mark(x,y,Effect.Acid);
                    break;
                case Effect.Steam:
                    if(!landing) { Mark(x,y,Effect.Wet); FireAt(x,y+1,.8f); }
                    else { Steam(x,y); Tag(x,top,"?",Gold); }
                    break;
                case Effect.Pull: case Effect.PushWet: case Effect.Wet:
                    back.Oval(x,y+1,9,3,Water,170);
                    for(int i=0;i<7;i++)
                    {
                        int dy=R(17*Mathf.Repeat(t*1.2f+i*.3f,1));
                        front.Box(x+i*2-6,y+18-dy,1,3,i%2==0?Foam:Water);
                    }
                    break;
                case Effect.Ice:
                    for(int i=-2;i<=2;i++)
                    {
                        int h=17-i*i+3*(i&1);
                        front.Line(x+i*3,y+2,x+i*4,y+h,Foam,3,99);
                        front.Line(x+i*3+1,y+h-3,x+i*4,y+h+1,White);
                    }
                    front.Line(x-8,y+1,x+8,y+1,Foam,3);
                    break;
                case Effect.Last: case Effect.Spark:
                    Arc(x-6,y+16,x+6,y+4); back.Glow(x,y+10,17,Foam,92); break;
                case Effect.Acid: case Effect.Bloom:
                    for(int i=0;i<6;i++)
                    {
                        float u=Mathf.Repeat(t*.67f+.217f*i,1);
                        front.Oval(x+Wave(7,3,i*2),y+R(20*u),1,1,Leaf,R(247*(1-u)));
                    }
                    back.Oval(x,y+1,9,3,Green,190);
                    if(state==Effect.Bloom) Tag(x,top,"-AV",Leaf);
                    break;
                case Effect.Char:
                    front.Oval(x,y+9,6,8,Ink,139);
                    for(int i=0;i<8;i++) front.Dot(x+i-4,y+6+i%3,Red);
                    break;
                case Effect.Peace:
                    front.Ring(x,top+3,5,3,Light);
                    front.Line(x-2,top+2,x+2,top+2,White);
                    Shine(x,top,3.5f,Light); break;
                case Effect.Root:
                    for(int i=-1;i<=1;i++) front.Line(x-7,y+3+i*2,x+7,y+5+i*2,Foam);
                    Tag(x,top,"ROOT",Foam); break;
                case Effect.Nap: case Effect.Sleep: Tag(x,top+Wave(1,4),"Zz",Silver); break;
                case Effect.Hobble: Tag(x,top,"-3 DV",Foam); break;
                case Effect.Pin: case Effect.Stun:
                    for(int i=0;i<3;i++) front.Box(x+Wave(6,5,i*2),top+3+Wave(2,5,i*2+1),2,2,Gold);
                    if(state==Effect.Pin) Arc(x,top+15,x,top+6);
                    break;
                case Effect.Broken: case Effect.Sunder: case Effect.Break:
                    Shield(x,top,Steel);
                    front.Line(x+1,top+9,x-2,top+5,Night,2); front.Line(x-2,top+5,x+1,top,Night,2);
                    if(state==Effect.Sunder) Tag(x,top,"WEAK",Red);
                    break;
                case Effect.Bleed:
                    if(x==actorX) { Tag(x,top,"+4",Light); break; }
                    for(int i=0;i<3;i++)
                        front.Box(x+i*3-4,y+14-R(12*Mathf.Repeat(t+i*.3f,1)),2,3,Red);
                    break;
                case Effect.Ground: Arc(x-12,y,x+12,y+2); break;
                case Effect.Flare: case Effect.Cool: case Effect.Volt: case Effect.Drain:
                case Effect.Beam: case Effect.Blast: case Effect.Boost:
                    string message=shape switch
                    {
                        Pattern.Miss=>"-3", Pattern.Melee=>"+50%", _=>power.Id=="Pyromancy_Cinder"?"+33%":
                            outcome==Effect.Boost?"+2":"HIT"
                    };
                    Tag(x,top,message,tint);
                    break;
            }
        }

        void Crop(int x,int y)
        {
            back.Oval(x,y,11,4,landing?Bark:Wood);
            back.Line(x,y+1,x,y+12,Green,2);
            for(int i=0;i<3;i++)
            {
                int d=i%2==0?1:-1;
                back.Line(x,y+5+3*i,x+5*d,y+(landing?10:4)+3*i,landing?Leaf:Tan,3);
            }
            if(!landing) return;
            for(int i=0;i<8;i++)
            {
                int j=x+i*3-10,k=y+2+R((1-Mathf.Repeat(t*1.9f+.37f*i,1))*23);
                front.Line(j,k,j-1,k+3,Foam,1,171);
            }
            Ripple(x,y,Mathf.Repeat(t,1),7);
        }

        void Meter(int x,int y,float amount,int color)
        {
            front.Box(x-13,y-1,27,5,Ink);
            front.Box(x-12,y,25,3,Iron);
            front.Box(x-12,y,R(25*amount),3,color);
        }

        // A fixed four-point hit shows how a single frond tears and grows back.
        void LaceLesson(int x,int y)
        {
            const float hit=3.56f, mend=4.48f;
            float grow=S(contact,contact+.65f);
            for(int side=-1;side<=1;side+=2)
            {
                bool torn=side==1 && t>=hit;
                float fan=torn?S(mend,mend+.83f):grow;
                int tip=torn && fan<1?Light:Gold;
                for(int i=1;i<=R(grow*17);i++)
                {
                    int root=x+i*side, foot=y-3+R(2*Mathf.Cos(.32f*i));
                    front.Dot(root,foot,White);
                    if(i%4==1)
                    {
                        front.Line(root,foot,root+side*3,foot-3,Purple);
                        front.Dot(root+side*3,foot-3,Gold);
                    }
                    if(i>10) continue;
                    int top=y+25+R(4*Mathf.Sin(.31f*i));
                    back.Line(root-side,top-1,root,top,White);
                    if(i%3==1)
                    {
                        back.Line(root,top,root+side,top+3,Purple);
                        back.Dot(root+side,top+3,Gold);
                    }
                }
                for(int i=0;i<R(24*fan);i++)
                {
                    int a=x+side*(7+R(6*Mathf.Sin(i*.12f))), b=y+1+i;
                    back.Dot(a+side,b,Purple);
                    back.Dot(a,b,torn && fan<1?Light:White);
                    if(i%4!=1) continue;
                    back.Line(a,b,a+5*side,b+3,White);
                    back.Line(a+3*side,b+2,a+3*side,b+5,Purple);
                    back.Dot(a+5*side,b+3,tip);
                    back.Dot(a+3*side,b+5,tip);
                }
            }
            if(t>hit-.34f && t<hit)
            {
                int head=L(x+76,x+15,U(hit-.34f,hit));
                front.Line(head,y+14,head+11,y+14,Straw);
                front.Line(head,y+14,head+3,y+16,White);
                front.Line(head,y+14,head+3,y+12,White);
            }
            Burst(x+15,y+14,hit,Purple,13,16);
            if(t>=hit && t<mend) Tag(x+43,y+11,"BLOCK 4",GoldLight);
        }

        void EnvironmentSpell(int x,int y)
        {
            float u=S(contact,contact+.51f);
            int tx=x+16;
            if(shape==Pattern.Self)
            {
                if(!landing) Mark(x,y,power.Before);
                if(outcome==Effect.Dry && !landing) WaterPatch(x,y,15,5);
                if(outcome==Effect.Sleep)
                {
                    if(landing) { Mark(x,y,Effect.Ice); Mark(x,y,Effect.Sleep); }
                    Meter(x,y-6,.36f+Mathf.Floor(U(contact,5.8f)*10)*.05f,Light);
                }
                else if(outcome==Effect.Tap || outcome==Effect.Heart)
                {
                    int charges=outcome==Effect.Tap?1:3;
                    Meter(x,y-6,.88f*(1-u*(charges==1?.15f:.5f)),Red);
                    for(int i=0;i<charges;i++)
                        front.Oval(x+10*i-(charges-1)*5,y+28,3,3,landing?tint:Iron);
                }
                else if(outcome==Effect.Reset)
                {
                    for(int i=0;i<3;i++)
                    {
                        int a=x+23+i*13;
                        front.Ring(a,y+13,5,5,landing?Light:Steel);
                        if(landing) front.Line(a-2,y+13,a+2,y+13,Light,2);
                        else front.Line(a,y+13,a+Wave(3,3,i),y+16,White);
                    }
                }
                else if(outcome==Effect.SaintsLace && landing) LaceLesson(x,y);
                else if(outcome==Effect.Veil && landing) { Steam(x,y); front.Ring(x,y+12,12,15,White,146); }
                else if(outcome==Effect.Dry && landing) Shine(x,y+15,contact,Light);
            }
            if(shape==Pattern.Gear)
            {
                Shield(x+8,y+7,landing?Silver:Green);
                if(!landing) Mark(x+6,y,Effect.Acid);
                else Shine(x+8,y+13,contact,White);
            }
            if(shape==Pattern.Trail)
            {
                for(int i=0;i<sequence.Path.Count;i++)
                {
                    var cell=sequence.Path[i];
                    int a=X(cell);
                    float spread=S(Release+.08f*i,Release+.08f*i+.28f);
                    if(spread==0) continue;
                    back.Oval(a,y,R(9*spread),4,Ink);
                    back.Oval(a,y+1,R(8*spread),3,outcome==Effect.Oil?Plum:Green);
                    back.Line(a-3,y+1,a+2,y+2,outcome==Effect.Oil?Purple:Leaf);
                }
            }
            if(shape==Pattern.Wall)
            {
                for(int i=-1;i<=1;i++)
                {
                    int h=R(22*u);
                    if(h==0) continue;
                    back.Box(x+25,y+24*i,15,h,Blue);
                    back.Box(x+26,y+24*i+1,13,h-2,Water);
                    back.Line(x+27,y+24*i+h-2,x+36,y+24*i+h-1,Foam,3);
                    back.Line(x+27,y+24*i+1,x+37,y+24*i+h-2,Foam);
                }
            }
            if(shape==Pattern.Water && landing)
            {
                WaterPatch(x+32,y,2+R(10*u),1+R(5*u));
                Ripple(x+32,y,U(contact,contact+.79f));
            }
            if(shape==Pattern.Oil)
            {
                back.Oval(tx,y,11,4,Plum);
                if(landing) FireAt(tx,y,u);
            }
            if(shape==Pattern.Wood || shape==Pattern.Heat)
            {
                Timber(back,tx+3,y);
                if(shape==Pattern.Wood) FireAt(tx+3,y+5,u);
                else FireAt(tx+3,y+6,.55f*(1-u));
            }
            if(shape==Pattern.Warm)
            {
                back.Oval(tx+4,y,11,4,Foam);
                if(landing)
                {
                    float pulse=Mathf.Repeat(t-contact,1);
                    back.Glow(tx,y,24,Fire,R(121+72*pulse));
                    front.Ring(tx,y,R(20*pulse),R(9*pulse),Gold,R(210*(1-pulse)));
                }
            }
            if(shape==Pattern.Cone && (outcome==Effect.Burn || outcome==Effect.PushFire) && landing)
                foreach(var cell in sequence.AffectedCells) FireAt(X(cell),Y(cell),.38f);
        }
    }
}
