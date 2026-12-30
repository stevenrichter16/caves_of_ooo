using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class RegionalAtmosphere
    {
        // Reuse the point-sampled sky mask. Never manufacture a shoreline
        // from fog or remembered terrain. The player may cover a real pool.
        bool openDesert;
        const byte Brine=255, WetGround=210, Raised=160, Mineral=96;
        static readonly int DesertSun=Shader.PropertyToID("_DesertSun");

        void ExposedDesert(Cell cell,Entity owner,int slot,ref Color32 mark)
        {
            if(cell.Level==WalkLevel.Upper)
            {
                mark.r=Raised;
                var layout=current.UpperLayout;
                if(layout.TrySupport(cell.X,cell.Y,out var support) && support==UpperSupport.Solid
                    && !layout.TryStair(cell.X,cell.Y,out _)) mark.g=8;
                return;
            }
            if(vegetation.ShowsWater(current,slot))
            {
                mark.r=WetGround;
                foreach(var item in cell.Objects)
                {
                    if(item.BlueprintName!="BrinePool" || !Flowing(item,"brine") ||
                        !WorldResourceActions.DisclosedGroundOccupant(item,current,cell)) continue;
                    mark.r=Brine;
                    return;
                }
                return;
            }
            if(current.LastSeenTerrain[cell.Y*Zone.Width+cell.X] is SeenTerrain.SaltPlate or SeenTerrain.SaltFlat)
                mark.r=Mineral;
            if(owner==null || owner.HasTag("Creature") || owner.HasTag("Player")) return;
            byte form=owner.BlueprintName switch
            {
                "Rock"=>1, "DryBrush" or "Saltbriar"=>2, "BrokenColumn" or "Pillar"=>3,
                "SandstoneWall" or "StoneWall"=>4, "Signpost" or "Cistern"=>5,
                "PaleSaltVein"=>6, "DuneCrest"=>7, _=>0
            };
            if(form!=0 && owner.GetPart<DestructiblePart>() is not ({ Gone:true } or { HP:<=0 }) &&
                FlatPixelFallbackCatalog.CurrentOwner(current,cell,owner,out _)) mark.g=form;
            if(owner.BlueprintName=="Campfire" && !BeatingRelief.LiveCampfire(owner)) return;
            if(owner.HasPart<LightSourcePart>() && PeatWorksRelief.VisibleSource(current,cell.X,cell.Y)==owner &&
                PeatWorksRelief.WarmLamp(current,owner,out float power,true))
                mark.b=(byte)R(255*power);
        }

        // A thin broken thread. The bright end skips, settles and loses
        // the smaller grains. A real obstacle, water or a hidden cell stops
        // this train. Particles never paint the neighboring undisclosed side.
        void Grains(int x,int y,uint pass,float arc,float phase)
        {
            bool dark=band==DayBand.Dark;
            float time=(float)seconds;
            float bearing=.025f*(x*breeze.x+y*breeze.y)+(salt%997)-.025f*Height*breeze.y;
            float across=(Height-y)*breeze.x+x*breeze.y;
            float wave=1.93f*time-bearing+.58f*Mathf.Sin(.71f*time-.39f*bearing+.017f*across);
            float push=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.43f,1,Mathf.Sin(wave+.42f*Mathf.Sin(wave))));
            int a=R(arc*(dark?88:196)*(.19f+.81f*push));
            if(a<8) return;
            int n=(pass&3)==0?16:6;
            for(int i=0;i<n;i++)
            {
                float hop=Mathf.Abs(Mathf.Sin(4*phase+.84f*i));
                int px=x-R(breeze.x*i*2);
                int py=y-R(breeze.y*i*2+hop*(i<5?2:1));
                if((uint)px>=Width || (uint)py>=Height)break;
                var mark=exposure[(Zone.Height-1-py/H)*Zone.Width+px/W];
                if(mark.a==0 || mark.r>=Raised || mark.g>0) break;
                if(i==0 || i<=4 && hop>.52f || ((pass>>(i%19))&1)==1)
                    Dot(px,py,dark ? 0xa3a9c4 : i<3 ? 0xffe29d : 0xffbe70,a);
                a=a*(i<5?9:8)/10;
            }
        }

        void DesertLight(int tick)
        {
            // Rake from either side of Height. Smooth transitions are
            // uniforms only. Weather never advances the play clock.
            float day=WorldClock.TickOfDay(tick)/(2f*WorldClock.BandLengthTicks);
            float sun=Mathf.Clamp01(Mathf.Sin(day*Mathf.PI));
            float side=Mathf.Cos(day*Mathf.PI);
            float low=Mathf.SmoothStep(0,1,1-sun);
            skyMaterial.SetVector(DesertSun,new Vector4(low,side,raining?1:0,salt%997));
        }
    }
}
