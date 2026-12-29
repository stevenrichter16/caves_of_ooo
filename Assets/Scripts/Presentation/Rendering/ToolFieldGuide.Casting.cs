using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        // The guide supplies staged examples to the same resolved-cast player
        // as the world. Only this isolated zone is made visible to that player.
        Zone practice;
        SpriteSpellFxRenderer effects;
        StarterSpellAudioPlayer spellSound;
        SpellFxSequence sequence;
        SpriteRenderer[] opponents;
        Power power;
        int tint;
        float previous,contact;
        bool released;
        const float Release=2.06f;
        const int Row=Zone.Height-3;
        static int X(Point p) => 8+16*p.X;
        static int Y(Point p) => 42+24*(Row-p.Y);
        Pattern shape=>power.Pattern;
        Effect outcome=>power.After;
        bool landing=>t>=contact;
        void PrepareCasting()
        {
            if(effects!=null)
            {
                effects.ClearAll(); spellSound.ClearAll();
                foreach(var actor in opponents) actor.enabled=false;
            }
            if(!magic) return;
            if(effects==null)
            {
                practice=new Zone("ToolFieldGuide");
                for(int x=0;x<16;x++)
                for(int y=Zone.Height-7;y<Zone.Height;y++)
                {
                    var cell=practice.GetCell(x,y);
                    cell.Explored=cell.IsVisible=true;
                }
                var grid=Map("Spell anchors",-7);
                grid.transform.localPosition=At(0,-6);
                effects=new SpriteSpellFxRenderer(stage.transform,grid);
                effects.SetZone(practice);
                spellSound=new StarterSpellAudioPlayer(stage.transform);
                spellSound.SetZone(practice);
                opponents=new SpriteRenderer[4];
                for(int i=0;i<opponents.Length;i++)
                {
                    opponents[i]=SpriteLayer("Practice target",1);
                    opponents[i].enabled=false;
                }
            }
            power=Powers[chapter];
            tint=power.Id.Split('_')[0] switch
            {
                "Pyromancy"=>Fire, "Cryomancy"=>Foam,"Hydromancy"=>Water,
                "Galvanism"=>Gold,"Corrosion"=>Leaf, "Spellcraft"=>Light,_=>Purple
            };
            sequence=BuildExample();
            previous=0; contact=Release+.28f; released=false;
        }

        SpellFxSequence BuildExample()
        {
            var path=new List<Point>();
            var cells=new List<Point>();
            var targets=new List<SpellFxTargetResult>();
            int column=shape switch
            {
                Pattern.Ring or Pattern.Self or Pattern.Gear=>5,
                Pattern.Near or Pattern.Melee or Pattern.Wood or Pattern.Oil or Pattern.Warm or Pattern.Miss or Pattern.Heat=>5,
                Pattern.Line or Pattern.Trail=>2, _=>3
            };
            var origin=new Point(column,Row);
            Point AtCell(int dx,int dy=0)=>new(column+dx,Row-dy);
            void LineOf(int distance) { for(int d=1;d<=distance;d++) path.Add(AtCell(d)); }
            void Victim(int dx,int dy=0)
            {
                var cell=AtCell(dx,dy);
                var final=AtCell(dx+(outcome switch
                {
                    Effect.Push or Effect.PushFire or Effect.PushWet=>1, Effect.Pull=>-1,
                    Effect.Shove=>2*Math.Sign(dx), _=>0
                }),dy);
                string[] status=outcome switch
                {
                    Effect.Peace=>new[]{"Pacified"}, Effect.Ice=>new[]{"FrozenEffect"},
                    Effect.Wet or Effect.Pull or Effect.PushWet=>new[]{"WetEffect"},
                    Effect.Burn or Effect.PushFire=>new[]{"BurningEffect"}, _=>Array.Empty<string>()
                };
                int n=power.Rite?power.Before==Effect.Triple?3:power.Before==Effect.Steam?2:1:0;
                targets.Add(new SpellFxTargetResult("Guide"+targets.Count,cell,final,
                    appliedEffects:status,marksConsumed:n,isDirectTarget:true));
                if(!cells.Contains(cell)) cells.Add(cell);
            }
            switch(shape)
            {
                case Pattern.Shot: LineOf(4); Victim(4); break;
                case Pattern.Near: case Pattern.Miss: case Pattern.Melee: Victim(1); break;
                case Pattern.Line:
                    int length=outcome switch { Effect.Pull=>3,Effect.Push=>4,Effect.Beam=>7,Effect.Volt=>8,_=>6 };
                    LineOf(length); Victim(2); Victim(Math.Min(length,4));
                    if(length>5) Victim(6);
                    break;
                case Pattern.Ring:
                    int radius=outcome==Effect.Shove?1:2;
                    for(int x=-radius;x<=radius;x++)
                    for(int y=-radius;y<=radius;y++) if(x!=0 || y!=0) cells.Add(AtCell(x,y));
                    Victim(-radius); Victim(radius);
                    if(radius==2) Victim(1,1);
                    break;
                case Pattern.Cluster:
                    LineOf(4); Victim(4); Victim(5,1); Victim(5,-1); break;
                case Pattern.Cone:
                    int depth=outcome==Effect.Burn || outcome==Effect.Break?3:2;
                    for(int x=1;x<=depth;x++) for(int y=1-x;y<x;y++) cells.Add(AtCell(x,y));
                    Victim(depth-1); Victim(depth,1); Victim(depth,-1);
                    break;
                case Pattern.Trail: LineOf(outcome==Effect.Oil?4:3); cells.AddRange(path); break;
                case Pattern.Wall: for(int i=-1;i<=1;i++) cells.Add(AtCell(2,i)); break;
                case Pattern.Crop: Victim(1,-1); Victim(2); Victim(3,1); break;
                case Pattern.Self: case Pattern.Gear: cells.Add(origin); break;
                case Pattern.Water: LineOf(2); cells.Add(AtCell(2)); break;
                default: cells.Add(AtCell(1)); break;
            }
            return new SpellFxSequence(power.Id,practice,null,origin,path,cells,targets,cosmeticSeed:chapter);
        }

        void CastLesson()
        {
            if(t>=Release && !released)
            {
                released=true;
                var def=SpellFxCatalog.Find(power.Id);
                if(def!=null && outcome!=Effect.SharedWound && outcome!=Effect.SaintsLace)
                {
                    float duration=effects.Play(sequence,def);
                    if(duration>0) contact=Release+effects.LastContactSeconds;
                    else if (SpellFxSettings.Mode!=SpellFxMode.Off) Debug.LogWarning("Guide missing FX "+power.Id);
                }
                spellSound.Play(sequence,contact-Release,false);
            }
            float dt=Mathf.Max(0,t-previous);
            if(released)
            {
                float age=Mathf.Min(dt,t-Release);
                effects.Update(age);
                spellSound.Update(dt,age,age);
            }
            previous=t;
            float charge=Bump(1.19f,Release,contact+.28f);
            bool miss=shape==Pattern.Miss;
            bool melee=shape==Pattern.Melee;
            int x=X(sequence.Source),y=Y(sequence.Source);
            Stand(x,y,miss?Bump(1.18f,1.7f,2.11f):charge*.29f,false,!miss && charge>.7f);
            if(power.Rite)
            {
                back.Box(x-7,y-7,14,4,Ink);
                back.Box(x-6,y-6,12,2,released?Iron:Purple);
            }
            if(charge>0 && !miss)
            {
                int px=x+7,py=y+13+R(charge*3);
                front.Glow(px,py,R(22*charge),tint,R(127*charge));
                if(melee)
                {
                    float swing=Bump(1.7f,contact,contact+.4f);
                    int a=px+R(12*swing),b=py+12-R(14*swing);
                    front.Line(px,py,a,b,Ink,4); front.Line(px,py,a,b,White,2);
                }
                else for(int i=0;i<6;i++)
                {
                    float a=i*1.047f+t*5;
                    float r=10-7*charge;
                    front.Box(px+R(r*Mathf.Cos(a)),py+R(r*Mathf.Sin(a)),2,2,tint);
                }
                Hand(px,py);
            }
            if(miss && t>1.22f && t<2.16f)
            {
                front.Line(x+12,y+15,x+4,y+19,Silver,2);
                front.Text(x-12,y+28,"MISS",White);
            }
            if((outcome==Effect.Drain || outcome==Effect.Acid) && shape==Pattern.Shot && t>=Release && !landing)
            {
                int ax=L(x+8,x+63,U(Release,contact));
                front.Line(ax-8,y+13,ax,y+13,Leaf,2);
            }
            for(int i=0;i<sequence.Targets.Count;i++)
            {
                var target=sequence.Targets[i];
                if(shape==Pattern.Crop) Crop(X(target.Cell),Y(target.Cell));
                else Enemy(target,i);
            }
            EnvironmentSpell(x,y);
            if(landing && power.Rite)
            {
                float u=U(contact,contact+.85f);
                for(int i=0;i<4;i++)
                {
                    float angle=i*1.57f+u*5;
                    front.Oval(x+R(15*u*Mathf.Cos(angle)),y+14+R(15*u*Mathf.Sin(angle)),1,1,Purple,R(230*(1-u)));
                }
            }
        }

        void Enemy(SpellFxTargetResult target,int index)
        {
            var view=opponents[index];
            var end=target.FinalCell;
            float move=S(contact,contact+.47f);
            int x=L(X(target.Cell),X(end),move),y=L(Y(target.Cell),Y(end),move);
            bool sliding=target.Moved && move>0 && move<1;
            bool passive=shape==Pattern.Miss && t>1.41f && t<1.91f;
            float woundTime = contact + (index==0 ? .66f : 1.05f);
            bool hurt=outcome==Effect.SharedWound ? t>=woundTime && t<woundTime+.19f :
                landing && t<contact+.27f && outcome!=Effect.Peace;
            var state=passive?EntityVisualState.Attack:hurt?EntityVisualState.Hurt:
                sliding?EntityVisualState.Walk:EntityVisualState.Idle;
            var art=people.LocalAsset(PeatWorksFigures.Watch+index);
            view.enabled=true;
            view.sprite=art.GetFrame(state,EntityVisualFacing.East,sliding?Mathf.FloorToInt(t*8)%2:0);
            view.flipX=x>=actorX;
            view.transform.position=At(x,y);
            view.color=hurt?new Color(1,.67f,.62f):Color.white;
            back.Oval(x,y+1,8,3,Ink,138);
            if(!landing || outcome==Effect.Flare || outcome==Effect.Cool || outcome==Effect.Volt
                || outcome==Effect.Drain && shape!=Pattern.Shot) Mark(x,y,power.Before);
            if(!landing) return;
            if (outcome == Effect.SharedWound)
            {
                if (index > 0)
                {
                    var anchor = sequence.Targets[0].Cell;
                    int a=X(anchor), b=Y(anchor)+3;
                    int side = y>b ? 1 : -1;
                    float growth = S(contact,contact+.4f);
                    float pulse = U(contact+.66f,woundTime);
                    for (int j=0; j<=R(24*growth); j++)
                    {
                        float u=j/24f;
                        int px=L(a,x,u)+R(2*Mathf.Sin(j*.39f));
                        int py=b+j*side;
                        bool hot=pulse>0 && pulse<1 && Mathf.Abs(pulse-u)<.15f;
                        back.Dot(px,py,hot?Red:Light);
                        if (j%6==3)
                        {
                            int tip=px+(j%12==3 ? 4 : -4);
                            back.Line(px,py,tip,py+side*2,hot?Red:Purple);
                            back.Dot(tip,py+side*2,Leaf);
                        }
                    }
                }
                if (hurt) Tag(x,y+22,index==0?"-10":"-3",Red);
                return;
            }
            Burst(x,y+12,contact,tint,11,16);
            if(outcome!=Effect.Last || index==sequence.Targets.Count-1) Mark(x,y,outcome);
            if(outcome==Effect.Bleed) Mark(actorX,actorY,Effect.Bleed);
        }
    }
}
