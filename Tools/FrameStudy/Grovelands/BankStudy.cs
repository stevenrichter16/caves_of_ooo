using System;
using System.IO;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine;

// Private material proof. Four identical test pieces, same addresses and
// entrances. Only the top pixels, never the lower wall or side stair.
internal static partial class ForestWalk
{
    static Color32[] raw;
    static bool collecting;
    internal static void BankPixels(Color32[] pixels)
    {
        if (collecting) raw=pixels;
    }

    internal static void BankSheet(InputHandler input, string output, bool current)
    {
        var flags = new[]{"HasSpringwell", "HasMossreach", "HasSporewalk", "HasLoamyard"};
        const int width=16*27, height=24*4;
        var plate=new Texture2D(width,height*4,TextureFormat.RGBA32,false);
        var data=new Color32[width*height*4];
        for(int i=0;i<4;i++)
        {
            var z=new Zone("Overworld.7.3.0");
            if (current)
            {
                var marker=input.EntityFactory.CreateEntity("Grass");
                new GroveSite(GroveLayout.Cathedral,GroveProminence.Exceptional).Record(marker);
                if(!z.AddEntity(marker,0,0)) throw new InvalidOperationException("Bank marker");
            }
            var plan=new UpperLevelLayout();
            for (int k=0;k<27;k++)
            {
                if (k is 3 or 4 or 17 or 18) continue;
                for (int j=0;j<3;j++)
                {
                    if (k>=19 && (j==0 && k>21 && k<25 || j==2 && k==21)) continue;
                    if (!plan.TryAddSurface(10+k,10+j,UpperSupport.Solid))
                        throw new InvalidOperationException("Support");
                }
            }
            if(!plan.TryAddStair(14,11,15,11) || !plan.TryAddStair(27,11,26,11) ||
                !z.TryInstallUpperLevel(plan)) throw new InvalidOperationException("Bank layout");
            typeof(Zone).GetProperty(flags[i]).SetValue(z,true);
            collecting=true;
            using var painted=new ArchwayArt(z);
            collecting=false;
            foreach(var entry in plan.Supports)
            {
                var (x,y)=entry.Key;
                var sprite=painted.Floor[(x,y)].sprite;
                int pitch=sprite.texture.width;
                bool edge=!plan.TrySupport(x,y+1,out _);
                for (int row=0;row<(edge ? 12 : 24);row++)
                {
                    int a=((int)sprite.rect.y+ArchwayArt.Lift+23-row)*pitch+(int)sprite.rect.x;
                    int b=((4-i)*height-1-(y-10)*24-row)*width+(x-10)*16;
                    Array.Copy(raw,a,data,b,16);
                }
            }
            raw=null;
        }
        plate.SetPixels32(data);
        plate.Apply();
        File.WriteAllBytes(Path.Combine(output,current?"tops.png":"plain.png"),plate.EncodeToPNG());
        UnityEngine.Object.Destroy(plate);
    }
}
