using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class RegionalAtmosphere
    {
        // The air layer sits behind actors. This small, pooled mesh puts
        // the waterline in front of boots, chair legs and lamp posts.
        // Only a real water bed receives a line, even under a cut roof.
        readonly List<(Entity body,int x,int y,int radius)> wading=new(24);
        WeatherPixels surfaceBreak;
        int lastWave=-1;
        bool wasWalking;

        void ClearWaterline()
        {
            wading.Clear();
            surfaceBreak?.Hide();
            lastWave=-1;
            wasWalking=false;
        }

        bool RiverAt(int x,int y)
        {
            if((uint)x>=Zone.Width || (uint)y>=Zone.Height ||
                !vegetation.ShowsWater(current,(Zone.Height-1-y)*Zone.Width+x))return false;
            return current.GetCell(x,y) is { IsVisible:true, Explored:true } &&
                FlatPixelSillRiverCatalog.PermanentWater(current.TileState.Get(x,y));
        }

        void RiverContact(Cell cell,Entity owner,byte mark)
        {
            if(mark is not (4 or 5 or 7) || owner==null || owner.HasTag("Flying"))return;
            int x=cell.X,y=cell.Y;
            if(!RiverAt(x,y))
            {
                if(mark!=5)return;
                // A landing on a dry bank can still start in the pool.
                bool shore=false;
                for(int j=-1;j<=1 && !shore;j++)
                for(int i=-1;i<=1;i++)
                    if(RiverAt(x+i,y+j)){shore=true;break;}
                if(!shore)return;
            }
            wading.Add((owner,x,y,mark==7?6:mark==4?3:5));
        }

        void Waterline(int tick,double time,bool changed)
        {
            int phase=(int)(time*6);
            bool drift=false;
            foreach(var foot in wading)
            {
                if(!GroveActors || !GroveActors.TryGetWalkingAnchor(current,foot.body,out _))continue;
                drift=true;
                break;
            }
            if(!changed && phase==lastWave && !drift && !wasWalking)return;
            wasWalking=drift;
            lastWave=phase;
            surfaceBreak??=new WeatherPixels(grid,"In the water",AnimatedEntityRenderer.BodySortingOrder+1,128);
            surfaceBreak.Begin();
            float night=PeatWorksRelief.LightStep(tick)/(float)PeatWorksRelief.DuskSteps;
            var teal=Color32.Lerp(new Color32(8,69,80,204),new Color32(5,26,48,215),night);
            var glint=Color32.Lerp(new Color32(148,211,194,186),new Color32(60,128,143,159),night);
            var curl=Color32.Lerp(new Color32(61,149,151,173),new Color32(34,98,128,148),night);
            foreach(var foot in wading)
            {
                int x=foot.x*W+8,y=foot.y*H+21;
                if(drift && GroveActors && GroveActors.TryGetWalkingAnchor(current,foot.body,out var at))
                {
                    var local=grid.InverseTransformPoint(at);
                    x=Mathf.RoundToInt(local.x*W);
                    y=Zone.Height*H-Mathf.RoundToInt(local.y*W)-3;
                }
                if(x<0 || y<0 || !RiverAt(x/W,y/H))continue;
                int pulse=(phase+foot.x*3+foot.y)&7;
                int surface=y-(pulse is 2 or 3?4:3);
                int radius=foot.radius;
                Wash(x-radius,surface,2*radius,teal);
                Wash(x-radius,surface+1,2*radius,teal);
                Wash(x-radius,surface+2,2*radius,teal);
                Wash(x-radius+1,surface+3,2*radius-2,teal);
                if(surface+3<y)Wash(x-radius+1,y,2*radius-2,teal);
                Wash(x-radius-1,surface+1,3,curl);
                Wash(x+radius-2,surface+1,3,curl);
                Wash(x-radius,surface,2+radius/2,glint);
                Wash(x+1,surface+1,pulse<5?radius-1:2,glint);
                Wash(x-2,surface+4,4,curl);
            }
            surfaceBreak.Submit();
        }

        // Split a moving mark at a wet/dry boundary. No spill into a
        // neighboring cell carrying a coating or a remembered water tile.
        void Wash(int x,int y,int count,Color32 color)
        {
            if(y<0 || y>=Zone.Height*H)return;
            int right=Mathf.Min(Zone.Width*W,x+count);
            for(int a=Mathf.Max(0,x);a<right;)
            {
                int b=Mathf.Min(right,(a/W+1)*W);
                if(RiverAt(a/W,y/H))surfaceBreak.Rect(a,y,b-a,1,color);
                a=b;
            }
        }
    }
}
