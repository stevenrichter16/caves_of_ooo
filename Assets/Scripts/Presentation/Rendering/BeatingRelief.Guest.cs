using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class BeatingRelief
    {
        // A travelling camp is separate from fixed guest towns, freight
        // and waterworks. Leave custom, metered and altered fixtures alone.
        static bool WellInCamp(Entity e,RenderPart r) =>
            e.GetIntProperty(StampCatalog.GuestPiece)==35 && r.ColorString=="&c" &&
            e.GetPart<WellPart>() is { Stock:-1 } && OrdinaryWell(e,r);

        static bool OrdinaryWell(Entity e,RenderPart r) =>
            r.RenderString=="O" && r.RenderLayer==1 && string.IsNullOrEmpty(r.BackgroundColor) &&
            e.GetPart<PhysicsPart>() is { Solid:true, Takeable:false } && e.HasTag("Solid") &&
            e.GetPart<WellPart>() is { IsUsable:true, MeteredHydration:false } well &&
            well.ParentEntity==e && e.HasPart<ExaminablePart>() && !e.HasPart<WellSitePart>() &&
            !e.HasPart<RepairablePart>() && !e.HasPart<LiquidPoolPart>() && !e.HasPart<TileStateSourcePart>() &&
            !e.HasPart<SpatialFootprintPart>() && !e.HasPart<ContainerPart>() && !e.HasPart<DestructiblePart>() &&
            string.IsNullOrEmpty(e.GetProperty("SettlementSiteId"));

        static bool GuestPerson(Entity e,RenderPart r) =>
            e.GetIntProperty(StampCatalog.GuestPiece)==45 && r.RenderString=="@" && r.ColorString=="&y"
            && string.IsNullOrEmpty(r.GlyphVariants) && e.HasTag("Creature") && !e.HasTag("Player")
            && e.GetStatValue("Hitpoints")>0 && e.GetPart<PhysicsPart>() is { InInventory:null,Equipped:null }
            && e.GetPart<ConversationPart>()?.ConversationID=="TentRightHost_1"
            && e.GetPart<CavesOfOoo.Core.Body>()?.GetPartByType("Head")?.Equipped?.BlueprintName=="LeatherCap"
            && e.GetPart<InventoryPart>()?.GetEquippedWithPart<MeleeWeaponPart>()==null;

        internal static bool IsGuestScreen(Entity e) =>
            e.BlueprintName=="TentWall" && e.GetIntProperty(StampCatalog.GuestPiece) is
                1 or 2 or 3 or 6 or 7 or 8 or 9 or 11 or 14 or 16 or 17 or 19 or 22 or 24
            && FlatPixelSharedCampClothCatalog.CanonicalCloth(e);

        int PanelId(int mask,int x,bool torn)
        {
            // The four hanging side panels can be seen from either end.
            // A cut, hidden neighbour or odd join still gets the real cap.
            int side=imprint.PanelAt(x);
            if(side==0 || (mask&10)!=0) return GuestScreen+mask+(torn?16:0);
            int vertical=(mask&1)+(mask>>1);
            return OtherPanels+(side-1)*8+(torn?4:0)+vertical;
        }
    }
}
