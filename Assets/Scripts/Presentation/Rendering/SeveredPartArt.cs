using System;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        // Positions are in the same 16 px/world unit grid as the combatants.
        // Every pose is sampled directly from time, including the blood and
        // rebound. A missed render frame cannot accumulate extra momentum.
        internal sealed class SeveredPartArt : IDisposable
        {
            internal static readonly Vector2 Origin = new(96, 32);
            readonly Sheet ink;
            readonly Color32[] head = new Color32[16 * 24];
            readonly Vector2[] segments = new Vector2[10];
            bool sampledHead, pair, wet;
            string kind;
            int variant, side, spin, stain, dark, fresh, skin, cloth;
            Vector2 joint, center;
            float headX, headY, angle, seconds;
            Flight path;
            internal int CutHeight => R(joint.y - Origin.y);
            internal int Blood => wet ? stain : 0;
            internal float Landing => path.Catch + path.Time;
            internal int Offset { get; private set; }
            private int travel;
            internal const int Width = 20, Height = 16, GroundRow = 4;
            internal const string PoseKey = "SeveredPose.v1";

            // Separation delay, flight seconds, horizontal throw, arc height,
            // tumble, rebound height, skid. A delayed tear catches on tissue.
            readonly struct Flight
            {
                internal readonly float Catch, Time, Throw, Arc, Turn, Bounce, Slide;
                internal Flight(float hold, float time, float distance, float arc, float turn, float bounce, float slide)
                    => (Catch,Time,Throw,Arc,Turn,Bounce,Slide) = (hold,time,distance,arc,turn,bounce,slide);
            }

            static Flight Path(string type, int v) => (type,v) switch
            {
                ("Head",0) => new(.032f,.37f,16,14,108,3,5), // cheek first, then roll
                ("Head",1) => new(.10f,.29f,10,7,45,1,3),  // hang by the neck
                ("Head",_) => new(.017f,.43f,20,19,294,4,2),
                ("Arm",0) => new(.04f,.33f,17,10,104,2,5),
                ("Arm",1) => new(.12f,.24f,11,5,72,1,3),
                ("Arm",_) => new(.02f,.41f,18,16,265,3,2),
                ("Hand",0) => new(.015f,.33f,19,11,292,3,3),
                ("Hand",1) => new(.044f,.24f,13,5,95,2,7),
                ("Hand",_) => new(.01f,.39f,20,15,467,4,1),
                ("Feet",0) => new(.03f,.24f,15,5,86,2,5),
                ("Feet",1) => new(.018f,.34f,12,10,235,3,2),
                ("Feet",_) => new(.07f,.16f,16,2,44,1,8),
                ("Tail",0) => new(.02f,.33f,16,9,175,2,4),
                ("Tail",1) => new(.11f,.27f,11,6,61,1,4),
                ("Tail",_) => new(.032f,.40f,17,14,258,3,1),
                ("Wing",0) => new(.04f,.48f,18,13,62,1,1),
                ("Wing",1) => new(.012f,.35f,14,8,237,2,3),
                ("Wing",_) => new(.07f,.49f,12,15,110,1,5),
                ("Tendril",0) => new(.09f,.33f,15,9,105,2,2),
                ("Tendril",1) => new(.04f,.42f,14,15,235,3,3),
                _ => new(.135f,.22f,12,4,58,1,6)
            };

            internal SeveredPartArt(SpriteRenderer renderer)
            {
                ink = new Sheet(renderer);
            }

            public void Dispose() => ink.Dispose();

            internal void Start(BodyPart part, Entity owner, MeleeTargetBody sample, bool flipped, int direction, int take, int cells)
            {
                kind = part.Type;
                variant = take;
                path = Path(kind, take);
                // Keep the endpoint inside the actual pickup square. A wall
                // shortens the whole flight, including its final skid.
                travel = Mathf.Min(cells * 16 + 6, R(path.Throw + path.Slide));
                Offset = direction * (travel - cells * 16);
                int bits = part.GetLaterality();
                pair = kind == "Feet" && bits == 0;
                int flank = (bits & Laterality.LEFT) != 0 ? 1 : (bits & Laterality.RIGHT) != 0 ? -1 : direction;
                if (flipped) flank = -flank;
                side = direction;
                spin = (take == 1 ? 1 : -1) * side;
                int toe = (bits & Laterality.FORE) != 0 ? 4 : (bits & Laterality.HIND) != 0 ? -4 : 0;
                joint = Origin + (kind switch
                {
                    "Head" => new Vector2(0,14),
                    "Arm" => new Vector2(flank * 4,13),
                    "Hand" => new Vector2(flank * 5,9),
                    "Feet" => new Vector2(pair ? 0 : toe + flank,4),
                    "Wing" => new Vector2(flank * 3,12),
                    "Tail" => new Vector2(flipped ? 5 : -5,9),
                    _ => new Vector2(flipped ? -4 : 4,13)
                });
                bool machine = part.Category is BodyPartCategory.CYBERNETIC or BodyPartCategory.MECHANICAL
                    or BodyPartCategory.METAL or BodyPartCategory.BONE or BodyPartCategory.STONE;
                wet = MeleeImpact.Surface(owner) == ThrustMaterial.Flesh && !machine;
                string fallback = part.Category switch
                {
                    BodyPartCategory.PLANT => "&g", BodyPartCategory.FUNGAL => "&m", _ => "&r"
                };
                stain = wet ? MeleeImpact.Blood(owner.GetTag("BloodColor", fallback)) : Iron;
                dark = (stain & 0xfefefe) >> 1;
                fresh = wet ? stain + dark : Silver;
                skin = machine ? Steel : 0xcd925c;
                cloth = machine ? Iron : 0x815031;
                sampledHead = false;
                if (sample == null) return;

                // Keep the actual victim's face, helmet and plume. Find the
                // joint in the painted frame rather than assuming full height.
                var region = LimbSilhouette.Region(part);
                int minX=16, maxX=-1, minY=24, maxY=-1, count=0, best=180;
                if (kind == "Head") Array.Clear(head, 0, head.Length);
                for (int y=0; y<24; y++)
                for (int i=0; i<16; i++)
                {
                    var pixel = sample.Pixel(i,y);
                    if (pixel.a < 128 || !sample.Removed(region,i,y)) continue;
                    int x = flipped ? 15-i : i;
                    minX=Math.Min(minX,x); maxX=Math.Max(maxX,x);
                    minY=Math.Min(minY,y); maxY=Math.Max(maxY,y);
                    count++;
                    if (kind == "Head") head[x + y*16] = pixel;
                    int value = pixel.r + pixel.g + pixel.b;
                    if (value > best && value < 460)
                    {
                        best = value;
                        cloth = pixel.r << 16 | pixel.g << 8 | pixel.b;
                    }
                }
                if (count < 3) return;
                headX = (minX + maxX) * .5f;
                headY = (minY + maxY) * .5f;
                sampledHead = kind == "Head" && count >= 12;
                joint = Origin + new Vector2(headX-7.5f, kind == "Head" ? minY :
                    kind == "Tail" || kind == "Wing" ? headY : maxY);
            }

            // Save only the settled part with its item. The pool belongs to
            // the floor and must never travel in the player's backpack.
            internal string RestPose()
            {
                Paint(Landing + .35f, true);
                var bytes = new byte[1 + Width * Height * 4];
                bytes[0] = (byte)(Offset + 6);
                int n = 1;
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var p = ink.Pixel(R(center.x) + x - Width / 2, R(Origin.y) + y - GroundRow);
                    bytes[n++] = p.r;
                    bytes[n++] = p.g;
                    bytes[n++] = p.b;
                    bytes[n++] = p.a;
                }
                return Convert.ToBase64String(bytes);
            }

            internal bool Draw(float age)
            {
                if (age >= Landing + .35f) return false;
                Paint(age, false);
                ink.Flush();
                return true;
            }

            private void Paint(float age, bool resting)
            {
                seconds = age;
                float after = age - Landing;
                ink.Clear();
                float t = Mathf.Clamp01((age - path.Catch) / path.Time);
                float land = Mathf.Clamp01(after / .18f);
                float settle = land * (2-land);
                float bounce = 4 * land * (1-land);
                float height = kind is "Head" or "Wing" ? 4 : kind == "Arm" ? 3 : 2;
                float distance = path.Throw * t + path.Slide * settle;
                // Clear the far wrist past the shoulder before the hand
                // reaches its apex, where the helmet can hide the fingers.
                if (kind == "Hand" && variant != 1) distance += 16 * t * (1-t);
                distance *= travel / (path.Throw + path.Slide);
                float sway = kind == "Wing" ? Mathf.Sin(t * Mathf.PI * (variant == 2 ? 4 : 2)) * 4 : 0;
                center = Vector2.Lerp(joint, Origin + Vector2.up * height, t);
                center.x += side * (distance + sway);
                center.y += 4 * path.Arc * t * (1-t) + path.Bounce * bounce;
                angle = spin * (path.Turn * t + (kind == "Head" ? 72 : 32) * settle);
                if (kind == "Head") center.y += (1-t) * 3;
                if (kind == "Arm") center.y -= (1-t) * 3;
                if (kind == "Hand") center.y -= 1-t;
                if (kind == "Feet") center.y -= (1-t) * 2;
                float strain = Mathf.Clamp01(age / path.Catch) *
                    (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .26f, t)));
                center += new Vector2(side * strain * 2, -strain);
                angle -= spin * 21 * strain;
                int ground = R(Origin.y);
                int gx = R(center.x);
                if (t > .24f) ink.Oval(gx, ground, 2+R(2*t), 0, Ink, R(58+94*t));
                if (wet && !resting) Wound(age, t);
                switch (kind)
                {
                    case "Head": Head(); break;
                    case "Arm": Arm(t,land); break;
                    case "Hand": Hand(t,land); break;
                    case "Feet": Foot(0); if (pair) Foot(1); break;
                    case "Wing": Wing(t, resting); break;
                    case "Tail": Spine(t, false); break;
                    case "Tendril": Spine(t, true); break;
                }
            }

            void Wound(float age, float travel)
            {
                bool major = kind is "Arm" or "Head" or "Feet";
                float released = age - path.Catch;
                float strength = 1 - Mathf.InverseLerp(.21f, .43f, age);
                int alpha = R(255 * strength);
                int x = R(joint.x), y = R(joint.y);
                if (strength > 0)
                {
                    ink.Oval(x,y,major ? 2 : 1,1,dark,alpha);
                    ink.Line(x-1,y,x+1,y,fresh,1,alpha);
                    ink.Line(x,y,x,y-R(Mathf.Min(joint.y-Origin.y,age*27)),stain,1,alpha);
                    if (travel < (variant == 1 ? .34f : .20f))
                    {
                        var sag = (center+joint)*.5f + Vector2.down * (variant == 1 ? 3 : 1);
                        ink.Line(x,y,R(sag.x),R(sag.y),stain,1,alpha);
                        ink.Line(R(sag.x),R(sag.y),R(center.x),R(center.y),fresh,1,alpha);
                    }
                }
                // A short arterial pulse and a smaller, delayed beat.
                int count = major ? 9 : 5;
                for (int i=0; i<count; i++)
                {
                    bool second = i >= count-3;
                    float t = (released + .024f - (second ? .13f : 0) - .012f*(i%3)) / .32f;
                    if (t <= 0 || t >= 1) continue;
                    float spread = side * (4 + i*7%13);
                    if (kind == "Head") spread = i*9%19 - 9;
                    float lift = (kind == "Head" ? 25 : major ? 15 : 10) - i*5%9;
                    var velocity = new Vector2(spread,lift) * (second ? .61f : 1);
                    var p = joint + velocity*t + Vector2.down*(27*t*t);
                    var tail = p - (velocity + Vector2.down*(54*t)) * Mathf.Min(t,.17f*(1-t));
                    if (p.y < Origin.y)
                    {
                        p.y=Origin.y;
                        tail=p+Vector2.right;
                    }
                    int a = R(255*(1-Mathf.InverseLerp(.68f,1,t)));
                    ink.Line(R(tail.x),R(tail.y),R(p.x),R(p.y),i%3==0 ? dark : stain,1,a);
                    ink.Dot(R(p.x),R(p.y),fresh,a);
                }
            }

            static Vector2 Turn(Vector2 v, float degrees)
            {
                float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                return new Vector2(v.x*c - v.y*s, v.x*s + v.y*c);
            }
            Vector2 At(float x, float y) => center + Turn(new Vector2(x,y),angle);
            void Stroke(Vector2 a, Vector2 b, int color, int width=1)
                => ink.Line(R(a.x),R(a.y),R(b.x),R(b.y),color,width);
            void Spot(Vector2 p, int color) => ink.Dot(R(p.x),R(p.y),color);
            void Joint(Vector2 p)
            {
                ink.Oval(R(p.x),R(p.y),1,1,dark);
                Spot(p,fresh);
                Spot(p+Vector2.up,wet ? 0xf4c496 : Steel);
            }

            void Head()
            {
                if (sampledHead)
                {
                    // Inverse sample the spinning cutout to avoid holes in
                    // the eye line or helmet as it turns through a diagonal.
                    float a=angle*Mathf.Deg2Rad, c=Mathf.Cos(a), s=Mathf.Sin(a);
                    for (int j=-10;j<=10;j++)
                    for (int i=-10;i<=10;i++)
                    {
                        int x=R(headX+i*c+j*s), y=R(headY+j*c-i*s);
                        if ((uint)x>=16 || (uint)y>=24) continue;
                        var p=head[x+16*y];
                        if (p.a>0) ink.Dot(R(center.x)+i,R(center.y)+j,p.r<<16|p.g<<8|p.b,p.a);
                    }
                }
                else
                {
                    ink.Oval(R(center.x),R(center.y),4,4,Ink);
                    ink.Oval(R(center.x),R(center.y),3,3,skin);
                    Stroke(At(-2,1),At(2,1),Bark,2);
                    Spot(At(-1,1),White); Spot(At(2,1),White);
                    Stroke(At(-1,-2),At(1,-2),Ink);
                }
                Joint(At(0,-3));
            }

            void Arm(float t,float land)
            {
                var elbow=At(0,0);
                var shoulder=At(0,4);
                float curl = variant == 0 ? 54*(1-t) : variant == 1 ? 100*t : -76*Mathf.Sin(t*Mathf.PI);
                var palm=elbow+Turn(Vector2.down*4,angle+spin*(curl+land*30));
                Stroke(shoulder,elbow,Ink,5); Stroke(elbow,palm,Ink,4);
                Stroke(shoulder,elbow,cloth,3); Stroke(elbow,palm,Umber,2);
                Stroke(At(-1,3),At(-1,0),Tan);
                Stroke(palm,palm+Turn(Vector2.down*2,angle),skin,2);
                Joint(shoulder);
                if (variant==1) Stroke(shoulder,At(1,6),fresh);
            }

            void Hand(float t,float land)
            {
                float clench = variant == 0 ? land : variant == 1 ? 1-t : .5f+.5f*Mathf.Cos(seconds*32);
                Stroke(At(0,-1),At(0,1),Ink,4);
                Stroke(At(0,-1),At(0,1),skin,3);
                for (int i=-1;i<=1;i++)
                {
                    var tip=At(i*(2-clench),3.5f-Mathf.Abs(i)-1.5f*clench);
                    Stroke(At(i,0),tip,Umber,2);
                    Stroke(At(i,0),tip,skin);
                    if (clench < .65f) Spot(tip,Straw);
                }
                Stroke(At(1,0),At(3,1-clench),Tan);
                Joint(At(0,-2));
            }

            void Foot(int other)
            {
                Vector2 offset = pair ? new Vector2((other==0 ? 1 : -1)*(2+Mathf.Min(seconds*6,2)),0) : Vector2.zero;
                float roll = other==0 ? angle : -angle*.73f;
                Vector2 Boot(float x,float y) => center+offset+Turn(new Vector2(x,y),roll);
                var toe=Boot(2,-1);
                Stroke(Boot(-1,2),Boot(-1,-1),Ink,4);
                Stroke(Boot(-1,-1),toe,Ink,4);
                Stroke(Boot(-1,1),Boot(-1,-1),cloth,2);
                Stroke(Boot(-1,-1),toe,Umber,2);
                Stroke(Boot(-1,0),Boot(1,0),Tan);
                Joint(Boot(-1,2));
            }

            void Wing(float t, bool resting)
            {
                float beat = Mathf.Sin(seconds * (variant==2 ? 29 : 19));
                float open = variant==0 ? 1-t*.7f : variant==1 ? t : .55f+.42f*beat;
                var bone=At(-3,-1);
                var jointAt=At(0,3);
                // Outline the whole fan before drawing the vanes. Outlining
                // one feather at a time blacks out its neighbor on the fold.
                Stroke(bone,jointAt,Ink,4);
                for (int pass=0;pass<2;pass++)
                for (int i=0;i<5;i++)
                {
                    var root=At(-i*.6f,3-i*.7f);
                    var tip=At(6-i*.9f,2-i*open*2+beat*(1-t));
                    if (pass==0) { Stroke(root,tip,Ink,4); continue; }
                    Stroke(root,tip,i%2==0 ? 0x689d99 : 0x355464,2);
                    Spot(tip,Silver);
                }
                Stroke(bone,jointAt,cloth,2);
                Stroke(jointAt,At(5,2),Silver);
                Joint(bone);
                if (resting) return;
                for (int i=0;i<3;i++)
                {
                    float f=seconds*(1.3f+i*.2f);
                    if (f>=1) continue;
                    var feather=joint+new Vector2(side*(4+i*5)*f+Mathf.Sin(f*12+i)*3,14*f-23*f*f);
                    Stroke(feather,feather+Turn(Vector2.up*2,f*320+i*73),i==1?Silver:cloth);
                }
            }

            void Spine(float t,bool tendril)
            {
                // A tail whips tip-last. Tendrils contract from the cut,
                // then keep curling on the floor as the pulse dies away.
                float wave = seconds * (tendril ? 23 : 16);
                float twitch = (1-Mathf.InverseLerp(path.Time+.1f,path.Time+.36f,seconds));
                int count=tendril ? 9 : 7;
                var root=At(-3,1);
                segments[0]=root;
                for (int i=0;i<count;i++)
                {
                    float bend = variant switch
                    {
                        0 => Mathf.Sin(i*.83f-wave)*54,
                        1 => (i-2)*(12+22*t),
                        _ => Mathf.Cos(i*.46f-wave)*76 + i*6
                    };
                    float turn=angle+bend*twitch*(tendril ? 1.34f : .86f);
                    var next=segments[i]+Turn(Vector2.right*1.6f,turn);
                    next.y=Mathf.Max(Origin.y+1,next.y);
                    segments[i+1]=next;
                    Stroke(segments[i],next,Ink,i<3 ? 5 : i<count-2 ? 4 : 3);
                }
                for (int i=0;i<count;i++)
                {
                    var p=segments[i];
                    Stroke(p,segments[i+1],tendril ? (i%2==0 ? Plum : Purple) : cloth,
                        i<3 ? 3 : i<count-2 ? 2 : 1);
                    if (tendril && i%2==0) Spot(p+Vector2.up,Light);
                    if (!tendril && i<4) Spot(p+Vector2.up,Tan);
                }
                if (!tendril) Stroke(segments[count-1],segments[count],Straw);
                Joint(root);
            }
        }
    }
}
