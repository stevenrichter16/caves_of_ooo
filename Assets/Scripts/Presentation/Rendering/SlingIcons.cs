using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    // At most one small sprite per piece and visible upgrade combination.
    internal static class SlingIcons
    {
        static readonly Dictionary<string,Sprite> Cache=new();
        internal static bool Known(string id)=>id is "Slingshot" or "SlingBall" or "SlingBrace"
            or "SlingForkAxes" or "SlingForkShortBlades" or "SlingForkLongBlades" or "SlingForkCudgels"
            or "SlingForkGlaives" or "SlingForkCutting" or "SlingForkImprovised";

        internal static bool TryGet(Entity item,out Sprite sprite,bool neutral=false)
        {
            sprite=null;
            string id=item.BlueprintName;
            if(!Known(id)) return false;
            var part=neutral?null:item.GetPart<SlingGearPart>();
            bool stud=part?.Spiked==true, dip=part!=null && (part.Brew!="" || part.Liquid!="");
            bool braced=part?.Braced==true;
            string key=stud ? (dip?"dipped spikes":"spikes") : dip?"dipped ball":braced?"braced sling":id;
            if(Cache.TryGetValue(key,out sprite) && sprite) return true;
            const int ink=0x261a24, gold=0xf6c473, wood=0xa15b30, steel=0x7992a4, light=0xd3e3d8;
            var pixels=new Color32[256];
            void Dot(int x,int y,int c)
            {
                if(x<0 || y<0 || x>15 || y>15) return;
                pixels[x+16*(15-y)]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
            }
            void Pin(int x,int y,int color,int shade)
            {
                for(int j=-1;j<=1;j++) for(int i=-1;i<=1;i++) Dot(x+i,y+j,ink);
                Dot(x,y,color);Dot(x+1,y,shade);
            }
            if(id=="Slingshot")
            {
                for(int i=2;i<13;i++) { Dot(i,3,ink);Dot(i,4,i<6 || i>9 ? gold : wood);Dot(i,5,ink); }
                for(int y=13;y>=8;y--) Pin(7,y,gold,wood);
                for(int n=0;n<6;n++) foreach(int sign in new[]{-1,1})
                    Pin(7+sign*(n>4?5:n),8-n,gold,wood);
                for(int x=6;x<=9;x++) { Dot(x,3,wood);Dot(x,4,ink); }
                foreach(int x in new[]{2,12}) Pin(x,3,light,steel);
                for(int x=6;x<=9;x++) { Dot(x,10,braced?light:gold); Dot(x,11,braced?steel:wood); }
            }
            else if(id=="SlingBall")
            {
                if(stud) foreach(int d in new[]{-1,1}) for(int i=2;i<7;i++)
                {
                    Pin(7+d*i,8,light,steel); Pin(7,8+d*i,light,steel);
                    if(i<6) { Pin(7+d*i,8+i,light,steel);Pin(7+d*i,8-i,light,steel); }
                }
                for(int y=-4;y<=4;y++) for(int x=-4;x<=4;x++)
                {
                    int r=x*x+y*y;
                    if(r>20) continue;
                    Dot(7+x,8+y,r>13?ink:r<9 && x+y< -1?light:y+x>1?0x613531:dip?0x50bbaa:0xdc9055);
                }
                if(dip) { Dot(10,11,0x59d9bb); Dot(10,12,0x9dfade); }
            }
            else
            {
                bool brace=id=="SlingBrace";
                for(int n=0;n<8;n++) { Pin(4,4+n,light,steel);Pin(10,4+n,light,steel); }
                for(int x=4;x<=10;x++) {Pin(x,11,gold,wood);if(brace)Pin(x,4,light,steel);}
                if(!brace)
                {
                    int tint=id switch {"SlingForkShortBlades"=>0x97d9ce,"SlingForkLongBlades"=>0xf2de9d,
                        "SlingForkAxes"=>0xd3774d,"SlingForkGlaives"=>0x8eb14e,"SlingForkCudgels"=>0xba8b5a,
                        "SlingForkCutting"=>0xc96e90,_=>0xac94d7};
                    for(int x=4;x<=10;x++) Pin(x,7,tint,tint);
                    Pin(7,9,gold,wood);
                }
            }
            var tex=new Texture2D(16,16,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,
                wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave,name=key};
            tex.SetPixels32(pixels); tex.Apply(false,true);
            sprite=Sprite.Create(tex,new Rect(0,0,16,16),new Vector2(.5f,.5f),16,0,SpriteMeshType.FullRect);
            sprite.hideFlags=HideFlags.HideAndDontSave;
            Cache[key]=sprite;
            return true;
        }
    }
}
