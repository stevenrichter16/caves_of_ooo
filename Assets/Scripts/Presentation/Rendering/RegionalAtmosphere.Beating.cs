using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class RegionalAtmosphere
    {
        // Reuse the point-sampled sky mask. Never manufacture a shoreline
        // from fog or remembered terrain. The player may cover a real pool.
        bool openDesert;
        const byte Brine=255, WetGround=210, FrontSteps=172, Raised=160, Mineral=96, CreatureInAir=24;
        Vector2 skyOrigin;
        static readonly int BrineReflection=Shader.PropertyToID("_BrineReflection");
        static readonly int DesertSun=Shader.PropertyToID("_DesertSun");
        static readonly int OpenAir=Shader.PropertyToID("_OpenAir");
        static readonly int OpenLight=Shader.PropertyToID("_OpenLight");

        SpriteRenderer daylight;
        Material daylightMaterial;

        void ExposeFlats(bool enabled)
        {
            if (enabled && !daylight)
            {
                // Reuse the sky's exact geometry, point map and grain.
                // Multiplying this field preserves dark contours. The sky
                // itself still needs alpha blending for sand and glints.
                var shader=Resources.Load<Shader>("BeatingDaylight");
                if (shader)
                {
                    var layer=new GameObject("Open sunlight") { layer=sky.gameObject.layer };
                    layer.transform.SetParent(sky.transform,false);
                    daylight=layer.AddComponent<SpriteRenderer>();
                    daylightMaterial=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
                    daylightMaterial.SetTexture("_Grain",noise);
                    daylight.sharedMaterial=daylightMaterial;
                    daylight.sprite=skySprite;
                    daylight.sortingOrder=sky.sortingOrder;
                }
            }
            if(daylight && daylight.enabled!=enabled) daylight.enabled=enabled;
            if(openDesert) FitMasonryLight(enabled);
        }

        void FitMasonryLight(bool enabled)
        {
            if (!vegetation || vegetation.DesertMasonry(current) is not Material surface) return;
            if (!enabled)
            {
                surface.SetVector(OpenLight,new Vector4(0,0,0,-1));
                return;
            }
            surface.SetTexture(OpenAir,mask);
            surface.SetTexture("_Grain",noise);
        }

        void ExposedDesert(Cell cell,Entity owner,int slot,ref Color32 mark)
        {
            if(cell.Level==WalkLevel.Upper)
            {
                mark.r=Raised;
                var layout=current.UpperLayout;
                if(layout.TrySupport(cell.X,cell.Y,out var support) && support==UpperSupport.Solid)
                {
                    if(!layout.TryStair(cell.X,cell.Y,out var foot)) mark.g=8;
                    else if (foot.y>cell.Y && (current.HasDunePass || current.HasSaltShelf || current.HasFirebreak))
                        mark.r=FrontSteps;
                }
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
            if(owner==null || owner.HasTag("Player")) return;
            if(owner.HasTag("Creature"))
            {
                // A lit outline must survive the passing veil. The two
                // dry material bands have space for one occupancy bit.
                // Never mark the hidden occupant of a pool or cover.
                if (FlatPixelFallbackCatalog.CurrentOwner(current,cell,owner,out _))
                    mark.r+=CreatureInAir;
                return;
            }
            byte form=owner.BlueprintName switch
            {
                "Rock"=>1, "DryBrush" or "Saltbriar"=>2, "BrokenColumn" or "Pillar"=>3,
                "SandstoneWall" or "StoneWall"=>4, "Signpost" or "Cistern"=>5,
                "PaleSaltVein"=>6, "DuneCrest"=>7, _=>0
            };
            if(form!=0 && owner.GetPart<DestructiblePart>() is not ({ Gone:true } or { HP:<=0 }) &&
                FlatPixelFallbackCatalog.CurrentOwner(current,cell,owner,out _)) mark.g=form;
            if(owner.BlueprintName=="DryBrush")
            {
                int fuel=BeatingRelief.BurningBrush(current,cell,owner);
                if(fuel>0) mark.b=(byte)(136+27*fuel);
                else if(mark.g==2 && BeatingRelief.BehindSideLanding(current,cell.X,cell.Y) &&
                    FlatPixelBeatingMaterialsCatalog.IsEligibleDryBrush(owner)) mark.g=9;
                return;
            }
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

        void DesertLight(int tick,float night,float wet)
        {
            // Rake from either side of Height. Smooth transitions are
            // uniforms only. Weather never advances the play clock.
            float day=WorldClock.TickOfDay(tick)/(2f*WorldClock.BandLengthTicks);
            float altitude=Mathf.Clamp01(Mathf.Sin(day*Mathf.PI));
            float side=Mathf.Cos(day*Mathf.PI);
            float low=Mathf.SmoothStep(0,1,1-altitude);
            var sun=new Vector4(low,side,raining?1:0,salt%997);
            var weather=new Vector4(skyOrigin.x-(float)driftX*3.5f,skyOrigin.y-(float)driftY*3.5f,wet,night);
            skyMaterial.SetVector(DesertSun,sun);
            skyMaterial.SetVector(BrineReflection,vegetation.BrineReflection);
            if (daylightMaterial)
            {
                daylightMaterial.SetFloat(ShelterLighting,!feltTown?0:
                    current.ZoneID==LastCounterCompositionPlan.ZoneID?3:current.ZoneID==StillleafSaltVault.ZoneId?2:1);
                if(feltTown)
                {
                    daylightMaterial.SetVector(FireAndLamp,campLights);
                    daylightMaterial.SetVector(OtherFire,secondHearth);
                }
                daylightMaterial.SetVector(DesertSun,sun);
                daylightMaterial.SetVector(OpenLight,weather);
            }
            if (vegetation.DesertMasonry(current) is Material surface)
            {
                surface.SetVector(DesertSun,sun);
                surface.SetVector(OpenLight,weather);
            }
        }
    }
}
