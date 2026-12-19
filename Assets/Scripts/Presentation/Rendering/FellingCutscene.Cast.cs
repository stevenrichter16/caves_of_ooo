using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksFigures
    {
        // Costumes for a performance, never new rules for NPC admission.
        internal EntityVisualAsset First(int seat) => LocalAsset(seat switch
        {
            0=>Reader, 1=>Herbalist, 2=>Sorter, 3=>Shop, 4=>Trade, 5=>Watch, _=>Senior
        });
    }

    public sealed partial class FellingCutscene
    {
        sealed class Actor
        {
            internal EntityVisualAsset Art;
            internal SpriteRenderer Body, Lids, Arm, Crown, Light;
        }

        // Both actors stop ten logical pixels from the same haft. Direction
        // is the giver's facing. The recipient always approaches opposite.
        internal readonly struct Pass
        {
            internal readonly float Time;
            internal readonly Vector2 Centre;
            internal readonly int Direction;
            internal Pass(float time,int x,int y,int direction)
            {
                Time=time;
                Centre=new Vector2(x,y);
                Direction=direction;
            }
            internal Vector2 Giver => Centre-Vector2.right*(10*Direction);
            internal Vector2 Receiver => Centre+Vector2.right*(10*Direction);
        }

        const int Naro=6;
        static readonly string[] Names = { "Maeleth", "Selen", "Othren", "Ylaes", "Tovreth", "Dohren", "Naro" };
        // Indexed by recipient. Naro returns the axe without raising it.
        static readonly Pass[] Passes =
        {
            new(2.8f,-10,-61,-1), new(6.45f,-51,-34,-1), new(9.6f,-53,-17,-1),
            new(13.1f,0,-40,1), new(16.4f,53,-17,1), new(19.55f,51,-34,1)
        };
        static readonly Vector2[] Places =
        {
            new(-29,-62),new(-73,-35),new(-78,0),new(78,0),new(73,-35),new(29,-62),Passes[0].Giver
        };
        static readonly Vector2[] Refuge =
        {
            new(-48,-61),new(-78,-41),new(-93,-13),new(39,-58),new(12,-68),new(-19,-70)
        };
        readonly Actor[] actors=new Actor[7];
        Tilemap refusal;
        SpriteRenderer axe;

        void Gather()
        {
            axe=Layer("The shared axe",null,82);
            for (int i=0;i<actors.Length;i++)
            {
                int depth=50+i*4;
                var body=Layer(Names[i],null,depth);
                var root=body.transform;
                Layer("Footing",art.Shadow,39,0,1,root);
                actors[i]=new Actor
                {
                    Art=people.First(i), Body=body,
                    Lids=Layer("Eyelids",null,depth+1,0,0,root),
                    Arm=Layer("Grip",null,83,0,0,root),
                    Crown=Layer("Inheritance",i<Naro ? art.Crowns[i] : null,depth+2,0,26,root),
                    Light=Layer("Leaf-light",art.Glow,40,0,12,root)
                };
            }
            refusal=Map("The seventh",100);
            refusal.transform.localPosition=At(-8,Places[Naro].y+22);
            words.Draw(refusal,0,0,Zone.Height-1,0,true,"No.","&w",false,false);
            words.Flush();
        }

        // Follow one leg of the walk, retaining the ordinary alternating
        // desktop stride and pixel snapping. Arc around the incoming walker.
        static Vector2 Walk(Vector2 from,Vector2 to,float t,float start,float stop,
            out float stride,Vector2 bend=default)
        {
            float u=Progress(t,start,stop);
            stride=u>0 && u<1 ? t-start : 0;
            return Vector2.Lerp(from,to,Ease(u))+bend*(4*u*(1-u)*Mathf.Sin(u*Mathf.PI));
        }

        static Vector2 Position(int i,float t,out int facing,out float stride)
        {
            stride=0;
            if (i==Naro)
            {
                facing=-1;
                return Walk(Places[i],new Vector2(-5,-114),t,3.23f,3.84f,out stride);
            }

            facing=i<3 ? 1 : -1;
            var mark=new Vector2(-38*facing,-6);
            var take=Passes[i];
            float hit=Blows[i];
            if (t<take.Time+.45f)
            {
                if (t>take.Time-1) facing=-take.Direction;
                return Walk(Places[i],take.Receiver,t,take.Time-(i==3?1.35f:.91f),
                    take.Time-.4f,out stride,i==5 ? new Vector2(8,-5) : Vector2.zero);
            }
            if (t<hit+.38f)
                return Walk(take.Receiver,mark,t,take.Time+.53f,hit-.52f,out stride);

            Vector2 home;
            if (i<Blows.Length-1)
            {
                var give=Passes[i+1];
                if (t<give.Time+.23f)
                {
                    facing=give.Direction;
                    return Walk(mark,give.Giver,t,hit+.38f,give.Time-.4f,out stride);
                }
                // Step aside first, then cross behind the next walker.
                Vector2 bend=i switch
                {
                    1=>new Vector2(7,-18), 3=>new Vector2(-7,21),
                    4=>new Vector2(-7,-23), _=>Vector2.zero
                };
                home=Walk(give.Giver,Places[i],t,give.Time+.23f,give.Time+1.15f,out stride,bend);
            }
            else
            {
                // The circle stops one hand short. Face Naro's vacated spot.
                home=Walk(mark,Places[Naro]+Vector2.right*20,t,hit+.38f,hit+1.08f,out stride);
            }

            float retreat=Break-.60f+.12f*(i<3?i+3:5-i);
            if (t<retreat) return home;
            facing=t<retreat+1.02f ? -1 : 1;
            return Walk(home,Refuge[i],t,retreat,retreat+1.02f,out stride);
        }

        void PoseActor(int i,float t)
        {
            var a=actors[i];
            a.Arm.enabled=false;
            if (i==Naro)
            {
                a.Body.gameObject.SetActive(t<Close);
                refusal.gameObject.SetActive(t>=1.1f && t<2.36f);
                if (t>=Close) return;
            }
            var position=Position(i,t,out int facing,out float walk);
            float dt=i==Naro ? -100 : t-Blows[i];
            var state=EntityVisualState.Idle;
            int frame=0;
            if (walk>0)
            {
                state=EntityVisualState.Walk;
                frame=Mathf.FloorToInt(walk*2/a.Art.Definition.MoveDuration)%2;
            }
            if (dt>=-.08f && dt<a.Art.Definition.AttackDuration-.08f)
            {
                state=EntityVisualState.Attack;
                position.x+=facing*2;
            }
            if ((dt>=.19f && dt<.19f+a.Art.Definition.HurtDuration) ||
                (t>=Impact && t<Impact+.13f))
                state=EntityVisualState.Hurt;

            a.Body.transform.localPosition=At(position.x,position.y);
            a.Body.sprite=a.Art.GetFrame(state,EntityVisualFacing.East,frame);
            a.Body.flipX=a.Lids.flipX=facing<0;
            float blink=(t+.76f*i)%(3.25f+.23f*i)*FlatBlinkAtlas.BlinkRate;
            int lid=state==EntityVisualState.Idle && blink<.19f ? eyes.Identify(a.Body.sprite) : -1;
            a.Lids.enabled=lid>=0;
            if (lid>=0) a.Lids.sprite=eyes.Pose(lid,blink>=.04f && blink<.15f);

            bool given=dt>=.075f;
            a.Body.color=Color.Lerp(new Color(.88f,.85f,.91f),new Color(.58f,.59f,.69f),Progress(dt,.12f,1.2f));
            a.Crown.enabled=a.Light.enabled=given;
            if (!given) return;
            Color gift=FellingArt.Rgb(Gifts[i]);
            float surge=Mathf.Exp(-3*(dt-.075f));
            var ink=Color.Lerp(gift,Color.white,surge);
            ink.a=.42f+.58f*(1-Progress(dt,.6f,1.5f));
            a.Crown.color=ink;
            a.Crown.transform.localPosition=At(0,25+3*surge);
            gift.a=.125f+.42f*surge;
            a.Light.color=gift;
        }

        void Grip(int seat,int pose,bool holding)
        {
            var a=actors[seat];
            a.Arm.enabled=true;
            a.Arm.sprite=art.Arms[pose];
            // Mirroring around the edge of an even-width sprite shifts
            // the joint one pixel. Keep the two gripping hands aligned.
            a.Arm.flipX=a.Body.flipX;
            a.Arm.transform.localPosition=At(a.Body.flipX?1:0,0);
            a.Arm.color=a.Body.color;
            if (!holding) return;
            axe.transform.localPosition=a.Body.transform.localPosition+a.Arm.transform.localPosition;
            axe.sprite=art.AxePoses[pose];
            axe.flipX=a.Body.flipX;
        }

        void PoseAxe(float t)
        {
            int holder=Naro;
            for(int i=0;i<Passes.Length;i++)
            {
                float dt=t-Passes[i].Time;
                if (dt<-.59f) break;
                // Carry the edge upright as the two walkers draw close.
                if (dt<-.38f)
                {
                    Grip(holder,19,true);
                    return;
                }
                if (dt<.38f)
                {
                    // Lift the axe upright, then let the second hand close
                    // below the first. Both hands stay shut across the transfer.
                    float offer=Progress(dt,-.38f,-.17f)*Progress(dt,.22f,.09f);
                    float take=Progress(dt,-.22f,-.09f)*Progress(dt,.38f,.17f);
                    if (dt<=.22f) Grip(holder,7+Mathf.RoundToInt(4*offer),dt<0);
                    if (dt>=-.22f) Grip(i,12+Mathf.RoundToInt(4*take),dt>=0);
                    return;
                }
                holder=i;
            }
            float beat=holder==Naro ? -100 : t-Blows[holder];
            int pose=beat switch
            {
                < -.46f => 0, < -.36f => 1, < -.25f => 2, < -.16f => 3,
                < -.105f => 2, < -.067f => 4, < -.032f => 5,
                < .19f => 6, < .27f => 5, < .34f => 4, _ => 0
            };
            if (holder!=Naro && t<Passes[holder].Time+.69f) pose=19;
            // Repeat the offer into the gap, then draw the axe back alone.
            if (holder==Naro-1 && t>=Wide-1.32f && t<Wide)
            {
                float reach=Mathf.Min(Progress(t,Wide-1.32f,Wide-1),Progress(t,Wide,Wide-.34f));
                pose=7+Mathf.RoundToInt(4*reach);
            }
            // Draw the haft in to turn around before walking to the next person.
            if (holder<Naro-1 && Passes[holder+1].Direction!=(holder<3?1:-1))
            {
                float turn=Mathf.Abs(beat-.38f);
                if (turn<.085f) pose=turn<.035f?17:18;
            }
            if (holder==Naro-1 && Mathf.Abs(t-(Break+.42f))<.06f) pose=17;
            Grip(holder,pose,true);
        }
    }
}
