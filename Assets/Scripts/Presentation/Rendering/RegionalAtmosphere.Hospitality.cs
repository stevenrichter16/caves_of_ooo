using System;
using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class RegionalAtmosphere
    {
        bool feltTown;
        Vector4 campLights, secondHearth;
        static readonly int ArchiveWater=Shader.PropertyToID("_ArchiveWater");
        static readonly int OtherFire=Shader.PropertyToID("_OtherFire");
        static readonly int ShelterLighting=Shader.PropertyToID("_ShelterLighting");
        static readonly int FireAndLamp=Shader.PropertyToID("_FireAndLamp");

        // Alpha remains the rain mask. The red channel admits only a
        // disclosed interior, even when the camera sees through a cut wall.
        // No extra texture or list of people to keep in sync with movement.
        void ShelterLight(Cell cell,Entity e,ref Color32 mark)
        {
            if(cell.IsInterior)mark.r=255;
            if(e==null || e.GetPart<DestructiblePart>() is { Gone:true } or { HP:<=0 } ||
                !FlatPixelFallbackCatalog.CurrentOwner(current,cell,e,out var render))return;
            // Storage shares a single silhouette including the ambush
            // owner. Match its cast shadow and rain mask before checking
            // creature motion. Never ask an AI whether it is awake.
            if(e.BlueprintName is "Chest" or "BaseChest" or "LockedChest" or "MimicChest" &&
                render.RenderString=="=" && e.GetPart<ContainerPart>()?.ParentEntity==e &&
                string.IsNullOrEmpty(render.VisualID) && string.IsNullOrEmpty(render.VisualVariant) &&
                string.IsNullOrEmpty(render.GlyphVariants))
            {
                mark.g=7;
                return;
            }
            if(e.HasTag("Creature") || e.HasTag("Player")){mark.g=5;return;}
            if(!string.IsNullOrEmpty(render.VisualID) || !string.IsNullOrEmpty(render.VisualVariant))return;
            int x=cell.X,y=cell.Y;
            switch(e.BlueprintName)
            {
                case "SandstoneWall" when current.ZoneID is (StillleafSaltVault.ZoneId or LastCounterCompositionPlan.ZoneID) &&
                    FlatPixelBeatingMaterialsCatalog.SandstoneWallFrame(e,x,y)>=0:
                    mark.g=8;
                    break;
                case StillleafSaltVault.CabinetBlueprint when current.ZoneID==StillleafSaltVault.ZoneId &&
                    e.HasPart<ContainerPart>() && render.RenderString=="=":
                    mark.g=6;
                    break;
                case "TentWall" when FlatPixelSharedCampClothCatalog.CanonicalCloth(e):
                    bool Along(int i,int j) =>
                        PeatWorksRelief.VisibleSource(current,x+i,y+j) is { BlueprintName:"TentWall" } rail &&
                        FlatPixelSharedCampClothCatalog.CanonicalCloth(rail);
                    mark.g=Along(1,0) || Along(-1,0)?(byte)2:(byte)3;
                    break;
                case "GuestClothPole" when FlatPixelSharedCampClothCatalog.CanonicalCloth(e):
                    mark.g=4;
                    break;
                case "Well" when render.RenderString=="O" && e.GetPart<WellPart>()?.ParentEntity==e:
                case "Oven" when render.RenderString=="#" && e.GetPart<OvenSitePart>()?.ParentEntity==e:
                case "MarketStall" when render.RenderString=="=":
                    mark.g=6;
                    break;
                case "LastCounterSign" when current.ZoneID==LastCounterCompositionPlan.ZoneID &&
                        render.RenderString=="I" && render.ColorString=="&W" && render.RenderLayer==2 &&
                        e.HasTag("Furniture") && string.IsNullOrEmpty(render.GlyphVariants):
                    mark.g=9;
                    break;
                case "Oven" when current.ZoneID==LastCounterCompositionPlan.ZoneID && render.RenderString=="#":
                case "AlchemyShelf" when current.ZoneID==LastCounterCompositionPlan.ZoneID && render.RenderString=="n":
                    mark.g=6;
                    break;
                case "Chair" when current.ZoneID is (StillleafSaltVault.ZoneId or LastCounterCompositionPlan.ZoneID) && render.RenderString=="h":
                case "Rock" when render.RenderString=="o":
                case "WoodenBarrel" when render.RenderString=="0":
                case "Crate" when render.RenderString=="0":
                case "WellmeetGuestLocker" when render.RenderString=="=":
                    mark.g=7;
                    break;
                case "WatchLantern" when render.RenderString=="!":
                    mark.g=current.ZoneID==LastCounterCompositionPlan.ZoneID?(byte)10:(byte)4;
                    if(PeatWorksRelief.WarmLamp(current,e,out _))
                    {
                        campLights.z=x*16+8;
                        campLights.w=y*24+9;
                    }
                    break;
                case "Campfire" when FlatPixelSettlementGroundCatalog.IsOrdinaryHearth(e) &&
                        BeatingRelief.LiveCampfire(e):
                    if(current.ZoneID==LastCounterCompositionPlan.ZoneID && cell.IsInterior)
                    {
                        // The bunk room has its own light. Keep the two
                        // fires on the sand from reaching through walls.
                        secondHearth.z=x*16+8;
                        secondHearth.w=y*24+15;
                    }
                    else if(campLights.x<0)
                    {
                        campLights.x=x*16+8;
                        campLights.y=y*24+15;
                    }
                    else if(current.ZoneID is FirstTentCompositionPlan.ZoneID or LastCounterCompositionPlan.ZoneID)
                        secondHearth=new Vector4(x*16+8,y*24+15,0,0);
                    break;
            }
        }
    }
}
