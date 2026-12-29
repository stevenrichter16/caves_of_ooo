using System;
using CavesOfOoo.Core;
using UnityEngine;
using Object=UnityEngine.Object;

namespace CavesOfOoo.Rendering
{
    public sealed partial class ToolFieldGuide
    {
        const int Ink=0x100f1d,Night=0x101827,Deep=0x243042,Iron=0x46536b,Steel=0x859eb2,
            Silver=0xc4dee0,White=0xfff7da,Bark=0x47212a,Umber=0x713737,Wood=0xab5935,
            Tan=0xda8744,Straw=0xf3be68,Gold=0xffd779,GoldLight=0xffefac,Red=0xed5535,
            Fire=0xff902f,Water=0x399bce,Foam=0x9feef0,Blue=0x274773,Green=0x579250,
            Leaf=0xc4d653,Light=0xa3efb5,Purple=0xb38aef,Plum=0x683966;

        // Two point-filtered planes let a hand, sleeve or hose cross the body
        // while the work surface stays behind the original resident frames.
        internal sealed class Sheet : IDisposable
        {
            readonly Color32[] pixels=new Color32[W*H];
            readonly Texture2D texture;
            readonly Sprite sprite;
            internal Sheet(SpriteRenderer renderer)
            {
                texture=new Texture2D(W,H,TextureFormat.RGBA32,false)
                {
                    filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                    hideFlags=HideFlags.HideAndDontSave,name=renderer.name
                };
                sprite=Sprite.Create(texture,new Rect(0,0,W,H),Vector2.zero,16,0,SpriteMeshType.FullRect);
                renderer.sprite=sprite;
            }
            internal void Clear() => Array.Clear(pixels,0,pixels.Length);
            internal Color32 Pixel(int x, int y) => pixels[x + W*y];
            internal void Erase(int x, int y)
            {
                if ((uint)x < W && (uint)y < H) pixels[x + y * W] = default;
            }
            internal void Flush() { texture.SetPixels32(pixels); texture.Apply(false,false); }
            public void Dispose()
            {
                if (Application.isPlaying) { Object.Destroy(sprite); Object.Destroy(texture); }
                else { Object.DestroyImmediate(sprite); Object.DestroyImmediate(texture); }
            }

            internal void Dot(int x,int y,int color,int opacity=255)
            {
                if ((uint)x>=W || (uint)y>=H || opacity<=0) return;
                int index=x+W*y;
                int r=(color>>16)&255,g=(color>>8)&255,b=color&255;
                if (opacity<255)
                {
                    var prev=pixels[index];
                    int kept=(255-opacity)*prev.a/255, sum=kept+opacity;
                    r=(r*opacity+prev.r*kept)/sum;
                    g=(g*opacity+prev.g*kept)/sum;
                    b=(b*opacity+prev.b*kept)/sum;
                    opacity=sum;
                }
                pixels[index]=new Color32((byte)r,(byte)g,(byte)b,(byte)Math.Min(255,opacity));
            }
            internal void Box(int x,int y,int w,int h,int color,int alpha=255)
            {
                for (int v=y;v<y+h;v++)
                for (int u=x;u<x+w;u++) Dot(u,v,color,alpha);
            }
            internal void Line(int x,int y,int u,int v,int color,int width=1,int alpha=255)
            {
                int n=Math.Max(1,Math.Max(Math.Abs(u-x),Math.Abs(v-y)));
                for(int i=0;i<=n;i++)
                {
                    int px=x+R((u-x)*i/(float)n),py=y+R((v-y)*i/(float)n);
                    if (width==1) Dot(px,py,color,alpha);
                    else Box(px-width/2,py-width/2,width,width,color,alpha);
                }
            }
            internal void Oval(int x,int y,int rx,int ry,int color,int alpha=255)
            {
                if (rx<0 || ry<0) return;
                for (int j=-ry;j<=ry;j++)
                {
                    int half=R(rx*Mathf.Sqrt(1-j*j/((ry+.3f)*(ry+.3f))));
                    Box(x-half,y+j,2*half+1,1,color,alpha);
                }
            }
            internal void Ring(int x,int y,int rx,int ry,int color,int alpha=255)
            {
                if (rx<1 || ry<1) return;
                for(int i=-rx;i<=rx;i++)
                {
                    int dy=R(ry*Mathf.Sqrt(1-i*i/(float)(rx*rx)));
                    Dot(x+i,y+dy,color,alpha); Dot(x+i,y-dy,color,alpha);
                }
                for(int i=-ry;i<=ry;i++)
                {
                    int dx=R(rx*Mathf.Sqrt(1-i*i/(float)(ry*ry)));
                    Dot(x+dx,y+i,color,alpha); Dot(x-dx,y+i,color,alpha);
                }
            }
            internal void Glow(int x,int y,int radius,int color,int alpha)
            {
                if (radius<=0 || alpha<=0) return;
                for(int j=-radius;j<=radius;j++)
                for(int i=-radius;i<=radius;i++)
                {
                    float u=1-(i*i+j*j)/(float)(radius*radius);
                    if(u>0) Dot(x+i,y+j,color,(int)(alpha*u*u));
                }
            }
            internal void Text(int x,int y,string value,int color)
            {
                foreach(char c in value)
                {
                    for(int row=0;row<7;row++)
                    {
                        int data=HudPixelFont.RowBits(c,row);
                        for(int k=0;k<5;k++) if((data&(16>>k))!=0) Dot(x+k,y+6-row,color);
                    }
                    x+=6;
                }
            }
        }

        static int R(float x) => Mathf.RoundToInt(x);
        static int L(int a,int b,float u) => R(Mathf.Lerp(a,b,u));
        float U(float a,float b) => Mathf.InverseLerp(a,b,t);
        float S(float a,float b) => Mathf.SmoothStep(0,1,U(a,b));
        float Bump(float start,float peak,float end) => S(start,peak)*S(end,peak);
        int Wave(int range,float rate,float offset=0) => R(range*Mathf.Sin(t*rate+offset));
        int actorX { get => work.actorX; set => work.actorX=value; }
        int actorY { get => work.actorY; set => work.actorY=value; }
        bool moving { get => work.moving; set => work.moving=value; }
        bool strike { get => work.strike; set => work.strike=value; }
        float crouch { get => work.crouch; set => work.crouch=value; }
        void Pose()
        {
            work.FootShadow();
            var person=people.Traveler;
            var state=moving ? EntityVisualState.Walk : strike ? EntityVisualState.Attack : EntityVisualState.Idle;
            var frame=moving ? Mathf.FloorToInt(t*2/person.Definition.MoveDuration)%2 : 0;
            player.sprite=work.HasWorkPose
                ? work.WorkFrame(workingBody ??= new PeatWorksFigures.WorkBody(), moving ? frame+1 : 0)
                : person.GetFrame(state,EntityVisualFacing.East,frame);
            player.transform.position=At(actorX,actorY);
            player.transform.localScale=work.HasWorkPose ? Vector3.one : new Vector3(1,1-crouch*.18f,1);
            float blink=(t+.26f)%3.26f*FlatBlinkAtlas.BlinkRate;
            int id=!work.HasWorkPose && state==EntityVisualState.Idle && blink<.18f?eyes.Identify(player.sprite):-1;
            lids.enabled=id>=0 && !(tool==Tool.CampBedroll && t>3.3f);
            if (id>=0)
            {
                lids.sprite=eyes.Pose(id,blink>.04f && blink<.14f);
                lids.transform.position=player.transform.position;
                lids.transform.localScale=player.transform.localScale;
            }
        }
        void Stand(int x=77,int y=44,float bend=0,bool walk=false,bool attack=false) => work.Stand(x,y,bend,walk,attack);
        void Hand(int x,int y) => work.Hand(x,y);
        void Caption()
        {
            var p=hud;
            p.Box(0,91,W,17,Night,245);
            p.Box(0,91,W,1,Iron);
            p.Box(0,91,22,1,Straw);
            if(magic)
            {
                p.Ring(10,99,6,6,tint);
                if(power.Rite)
                {
                    p.Box(6,96,9,6,White); p.Line(10,95,10,101,Plum);
                    p.Line(7,100,8,100,Ink); p.Line(12,100,13,100,Ink);
                }
                else
                {
                    p.Line(7,99,13,99,tint); p.Line(10,95,10,103,tint);
                    p.Oval(10,99,1,1,White);
                }
            }
            else if(!icon.sprite)
            {
                p.Ring(10,99,6,6,Tan);
                p.Line(7,96,13,102,Gold,2);
                p.Line(10,103,14,99,Silver,2);
            }
            p.Text(23,96,current.Name,GoldLight);
            p.Text(157,96,counter,Silver);
            string line=t<1.55f?current.Prepare:t<3.8f?current.Action:current.Result;
            p.Box(0,0,W,18,Night,248);
            p.Box(0,17,W,1,Iron);
            p.Text((W-line.Length*6)/2,6,line,t<3.8f?White:Light);
            p.Box(0,0,R(W*U(0,Seconds)),1,t<3.8f?Straw:Light);
        }
    }
}
