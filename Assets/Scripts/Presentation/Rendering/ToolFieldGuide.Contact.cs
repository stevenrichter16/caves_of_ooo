using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        internal sealed partial class WorkArt
        {
            internal float lean;
            internal string source;
            internal int waterEdge;
            private Vector2 shoulder;
            private static readonly Vector2 Feet = new(76,44);

            // The game already draws the destination, actor and shadow. Only
            // articulate the held implement and material leaving the contact.
            internal void WorldFrame(int x,int y)
            {
                back.Clear();
                front.Clear();
                lean=0;
                armDrawn=false;
                supportHand=null;
                Vector2 point=new(x,y);
                if (gesture >= Core.ToolGesture.SetCampFixture) FieldAction(point);
                else
                switch(tool)
                {
                    case Tool.KnotflaxCastNet: CastNet(x,y,true); break;
                    case Tool.Hatchet: case Tool.WoodenHoe: StrikeAt(point); break;
                    case Tool.Scraper: ScrapeAt(point); break;
                    case Tool.LiquidFlask: case Tool.ClayFlask: case Tool.TonicFlask:
                    case Tool.Waterskin: DipAt(point); break;
                    case Tool.GreybladderCup: PourAt(point); break;
                    case Tool.CampBench or Tool.CampStill or Tool.CampTrough when placingFixture:
                    case Tool.CampPumpIntake when placingFixture: FixtureAt(point); break;
                    case Tool.CampBench: WindRod(point); break;
                    case Tool.AbandonedFieldWorkRig: PatchAt(point); break;
                    case Tool.AlchemyStill: case Tool.CampStill: DistillAt(point); break;
                    case Tool.CampTrough: SteepAt(point); break;
                    case Tool.InkVial: BottleInk(); break;
                    case Tool.WritingInkVial: ReinkGrimoire(); break;
                    case Tool.FlintStriker: case Tool.Torch: case Tool.WickrushCandle: FireWorkAt(point); break;
                    case Tool.HandPump: case Tool.CampPumpIntake: PumpAt(point); break;
                    case Tool.SteamCondenser: CondenseAt(point); break;
                    case Tool.Warhammer: case Tool.PeatMallet: DressPoint(point); break;
                    case Tool.TinkersForge: ShapeNozzle(point); break;
                    case Tool.DrawgourdShell: case Tool.RaingourdCup: case Tool.SunbladderShell:
                        if(drinking) DrinkGourd(); else DipAt(point);
                        break;
                    case Tool.Dagger: case Tool.ShortSword: CutLeather(); break;
                    case Tool.HandSieve: case Tool.SeedFrame: SeparateAt(point); break;
                    case Tool.CampFishTrap: case Tool.WovenFishTrap:
                    case Tool.CampSettlingTray: FixtureAt(point); break;
                }
                back.Flush();
                front.Flush();
            }

            private static Vector2 Rotate(Vector2 v,float degrees)
            {
                float a=degrees*Mathf.Deg2Rad, c=Mathf.Cos(a),s=Mathf.Sin(a);
                return new Vector2(c*v.x-s*v.y,s*v.x+c*v.y);
            }

            private void Stroke(Vector2 a,Vector2 b,int color,int width=1)
                => front.Line(R(a.x),R(a.y),R(b.x),R(b.y),color,width);

            // Lean from the soles and follow that same transform with the
            // shoulder. Rows are taller than columns, so a north/south reach
            // needs a half step. The logical cell and camera never move.
            private void Reach(Vector2 spot,float u,float wind=0)
            {
                var toward=spot-(Feet+Vector2.up*11);
                float advance=Mathf.Clamp(toward.magnitude-14,1,11)*u;
                var feet=Feet+toward.normalized*advance;
                actorX=R(feet.x); actorY=R(feet.y);
                crouch=Mathf.Clamp01(u*Mathf.InverseLerp(22,4,toward.y));
                lean=5*wind-8*u*Mathf.Clamp01(toward.x/12);
                strike=u>.69f;
                shoulder=new Vector2(actorX,actorY)+Rotate(new Vector2(2,12-2*crouch),lean);
            }

            private void Grip(Vector2 hand)
            {
                WorkGrip(hand);
            }

            private void ArmTo(Vector2 elbow,Vector2 hand)
            {
                Stroke(shoulder,elbow,Ink,4);
                Stroke(elbow,hand,Ink,3);
                Stroke(shoulder,elbow,Wood,2);
                Stroke(elbow,hand,Tan);
                front.Oval(R(hand.x),R(hand.y),2,2,Ink);
                front.Box(R(hand.x)-1,R(hand.y)-1,3,2,Tan);
                front.Box(R(hand.x)-1,R(hand.y)+1,2,1,GoldLight);
            }

            private void StrikeAt(Vector2 spot)
            {
                bool hoe=tool==Tool.WoodenHoe;
                float wind=WindUp, hit=DownStroke;
                float ready=S(.7f,1.12f)*S(4.46f,3.61f);
                bool second=t>2.65f;
                float impact=second?3.28f:2.08f;
                // A hoe enters the far edge and pulls a row back to the
                // player's feet. An axe strikes the same cut a second time.
                var through=(spot-Feet).normalized;
                if(hoe) spot+=through*(2-6*S(impact,impact+.31f))+Vector2.up*(second?2:-2);
                float load=hoe ? Mathf.Max(hit,S(impact,impact+.04f)*S(impact+.5f,impact+.26f)) : hit;
                Reach(spot,load,wind);
                var toCut=spot-shoulder;
                float length=Mathf.Clamp(toCut.magnitude-5,7,11);
                Vector2 edge=hoe ? new Vector2(length-1, -5) : new Vector2(length,-3);
                float aim=Vector2.SignedAngle(edge,toCut);
                float drawn=Mathf.Lerp(-68,54,ready)+77*wind;
                float angle=Mathf.Lerp(drawn,aim,load);
                var raised=shoulder+new Vector2(3*ready-4*wind,5*wind-3*(1-ready));
                var grip=Vector2.Lerp(raised,spot-Rotate(edge,aim),load);
                Vector2 P(float x,float y=0) => grip+Rotate(new Vector2(x,y),angle);
                Stroke(P(-3),P(length),Ink,3);
                Stroke(P(-3),P(length),Tan);
                Stroke(P(-3),P(-2),Red);
                if(hoe)
                {
                    Stroke(P(length,1),P(length-1,-5),Ink,4);
                    Stroke(P(length,1),P(length-1,-5),Wood,2);
                    Stroke(P(length,1),P(length-1,-4),Straw);
                }
                else
                {
                    for(int i=-3;i<=2;i++)
                    {
                        float w=i<0?2.5f:1;
                        Stroke(P(length-w,i),P(length+w,i),Ink,3);
                    }
                    for(int i=-3;i<=2;i++)
                    {
                        float w=i<0?2.5f:1;
                        Stroke(P(length-w,i),P(length+w,i),i==-3?White:i<0?Silver:Steel);
                    }
                    front.Dot(R(P(length).x),R(P(length).y),Gold);
                }
                Grip(grip);
                if(t>=impact)
                {
                    int x=R(spot.x),y=R(spot.y);
                    Burst(x,y,impact,hoe?Wood:Straw,second?9:6,hoe?8:12);
                    if(hoe) Burst(x,y,impact+.11f,Umber,6,6);
                }
            }

            private void ScrapeAt(Vector2 spot)
            {
                float reach=.78f*Bump(1.04f,2.41f,3.85f);
                Reach(spot,reach);
                float cut=S(1.35f,2.06f)*S(3.24f,2.41f);
                Vector2 axis=(spot-shoulder).normalized;
                Vector2 rim=spot+new Vector2(0,1)-axis*Mathf.Lerp(-2,2,S(2.06f,2.41f));
                var start=shoulder+new Vector2(3,-2);
                float angle=-75+66*Bump(.73f,1.95f,4.35f);
                var free=Rotate(new Vector2(7,0),angle);
                var tip=Vector2.Lerp(start+free,rim,cut);
                var grip=Vector2.Lerp(start,rim-axis*8,cut);
                var dir=(tip-grip).normalized;
                Stroke(grip-dir*2,tip,Ink,3);
                Stroke(grip-dir*2,tip,Tan);
                Stroke(tip-dir*3,tip,Steel,3);
                Stroke(tip-dir*3+Vector2.up,tip+Vector2.up,White);
                Grip(grip);
                int fleck=source switch
                {
                    "SteamVent" or "AshBed"=>Tan,
                    "AcidPool" or "MirePool"=>Leaf,
                    "BrinePool"=>White,
                    _=>Foam
                };
                Burst(R(spot.x),R(spot.y),2.41f,fleck,7,9);
                if(t<2.41f || t>=4.13f)return;
                float pull=S(2.41f,4.13f);
                var flake=Vector2.Lerp(rim,shoulder+Vector2.down*4,pull);
                flake.y+=5*Mathf.Sin(pull*Mathf.PI);
                int size=R(2*S(4.13f,3.68f));
                front.Oval(R(flake.x),R(flake.y),size+1,size,Ink);
                front.Oval(R(flake.x),R(flake.y),size,size,fleck);
                front.Dot(R(flake.x),R(flake.y)+size,White);
            }

            private void DipAt(Vector2 spot)
            {
                // Locate the mouth at the near edge of the selected pool. The
                // neck rotates down first. The bag swells and comes up dripping.
                Vector2 axis=(spot-(Feet+Vector2.up*10)).normalized;
                spot+=axis;
                float dip=S(.89f,1.88f)*S(3.96f,2.76f);
                float fill=S(1.88f,2.87f);
                Reach(spot,dip);
                var carry=shoulder+new Vector2(6,-4+S(.7f,1.3f)*4-5*S(3.93f,4.52f));
                var mouth=Vector2.Lerp(carry+new Vector2(2,4),spot,dip);
                var neck=Rotate(Vector2.up,Mathf.Lerp(-18,-121,dip));
                if(tool==Tool.RaingourdCup)
                {
                    // Scoop with the far lip first, then level the bowl while
                    // still submerged so it comes up carrying water.
                    float scoop=S(.95f,1.86f)*S(2.96f,2.18f);
                    neck=Rotate(Vector2.up,-68*scoop);
                    mouth+=new Vector2(1,-1)*scoop;
                }
                if(tool==Tool.Waterskin) DrawSkin(mouth,neck,fill);
                else if(tool is Tool.LiquidFlask or Tool.ClayFlask or Tool.TonicFlask) Flask(mouth,neck,fill);
                else Gourd(mouth,neck,fill);
                DipWater(spot,mouth,dip);
            }

            void DrawSkin(Vector2 mouth,Vector2 neck,float fill)
            {
                var bag=mouth-neck*5;
                var grip=bag+new Vector2(-3,1);
                int x=R(bag.x),y=R(bag.y);
                int radius=2+R(fill);
                front.Ring(x-2,y+1,3,4,Tan);
                front.Oval(x,y,radius+1,4,Ink);
                front.Oval(x,y,radius,3,Wood);
                front.Line(x-radius,y-1,x+radius,y-1,Bark);
                front.Line(x-1,y+2,x+1,y+2,Tan);
                if(fill>.6f) front.Line(x,y,x+2,y,Water);
                Stroke(bag+neck*2,mouth,Ink,3);
                Stroke(bag+neck*2,mouth,Straw);
                Grip(grip);
            }

            void DipWater(Vector2 spot,Vector2 mouth,float dip)
            {
                int px=R(spot.x),py=R(spot.y);
                int liquid=tool is Tool.LiquidFlask or Tool.ClayFlask or Tool.TonicFlask ? LiquidColor : Water;
                if(dip>.96f)
                {
                    front.Line(px-2,py,px+2,py,Foam);
                    front.Line(px-1,py+1,px+1,py+1,liquid);
                }
                for(int i=0;i<3;i++)
                {
                    float u=(t-1.84f-.43f*i)*1.24f;
                    if(u<0 || u>=1)continue;
                    int width=R(2+7*u);
                    for(int dx=-width;dx<=width;dx++)
                    {
                        if(px+dx<waterEdge || (tool!=Tool.Waterskin && Mathf.Abs(dx)>7))continue;
                        int dy=R(.33f*Mathf.Sqrt(width*width-dx*dx));
                        int alpha=R(230*(1-u));
                        front.Dot(px+dx,py-dy,Foam,alpha);
                        back.Dot(px+dx,py+dy,Silver,alpha);
                    }
                }
                for(int i=0;i<3;i++)
                {
                    float u=(t-2.95f-i*.13f)*2.65f;
                    if(u<0 || u>=1) continue;
                    int a=R(Mathf.Lerp(mouth.x,px,u)),b=R(Mathf.Lerp(mouth.y,py,u*u));
                    front.Box(a,b,1,2,liquid==Water ? Foam : liquid);
                }
            }
        }
    }
}
