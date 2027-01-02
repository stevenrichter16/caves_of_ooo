using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        const string Ledger=DrownedLedgerCompositionPlan.ZoneID;
        int[] excavation;
        int excavationSeed;
        DrownedLedgerCompositionPlan digLayout;

        // Cache only a trace of past traffic. Never use the construction
        // plan to reconstruct a deck, a visible building or a current route.
        void PrepareDig(int seed)
        {
            if (excavation!=null && seed==excavationSeed) return;
            var plan=digLayout=DrownedLedgerCompositionPlan.Create(Ledger,seed);
            excavation??=new int[Zone.Width*Zone.Height];
            for(int y=0;y<Zone.Height;y++)
            for(int x=0;x<Zone.Width;x++)
            {
                int frame=PeatWorksPalette.PeatFrame(x,y);
                if(plan.IsApproach(x,y))
                {
                    int mask=(plan.IsApproach(x,y-1)?1:0) | (plan.IsApproach(x+1,y)?2:0)
                        | (plan.IsApproach(x,y+1)?4:0) | (plan.IsApproach(x-1,y)?8:0);
                    frame=mask==15 ? PeatWorksPalette.YardFrame(x,y)
                        : PeatWorksPalette.Rutted+15*(Pattern(x,y)%3)+mask;
                }
                excavation[y*Zone.Width+x]=frame;
            }
            excavationSeed=seed;
        }

        int DigFloor(int x,int y) => excavation[y*Zone.Width+x];

        static bool CanvasAt(Zone zone,int x,int y)
            => VisibleSource(zone,x,y) is { BlueprintName:"TentWall" } panel
                && FlatPixelSharedCampClothCatalog.CanonicalCloth(panel);

        static int? LedgerProp(Zone zone,Entity owner,int x,int y)
        {
            if (owner?.GetPart<PhysicsPart>() is not { InInventory:null, Equipped:null } physics
                || physics.ParentEntity!=owner || owner.HasTag("Creature") || owner.HasTag("Player")
                || owner.GetPart<RenderPart>() is not { } render || !string.IsNullOrEmpty(render.BackgroundColor)
                || owner.GetPart<DestructiblePart>() is { Gone:true }) return null;
            if (owner.BlueprintName=="TentWall" && FlatPixelSharedCampClothCatalog.CanonicalCloth(owner))
            {
                int mask=(CanvasAt(zone,x,y-1)?1:0) | (CanvasAt(zone,x+1,y)?2:0)
                    | (CanvasAt(zone,x,y+1)?4:0) | (CanvasAt(zone,x-1,y)?8:0);
                return PeatWorksPalette.Canvas+mask+(owner.GetPart<DestructiblePart>().HP<=4?16:0);
            }
            return owner.BlueprintName switch
            {
                // PlaceSiteObjectPart.Look publishes slack, patched and stable
                // states via Render. Do not inspect hidden settlements or stock.
                "SurveyLine" when PlainForm(owner,"|") && owner.GetPart<PlaceSiteObjectPart>()?.ParentEntity==owner
                    => render.ColorString switch
                    {
                        "&g" or "&y" => PeatWorksPalette.Reel,
                        "&W" => PeatWorksPalette.Reel+1,
                        "&c" => PeatWorksPalette.Reel+2,
                        _ => null
                    },
                "PreFellingBody" when PlainForm(owner,"&") && render.ColorString=="&y" => PeatWorksPalette.Bier,
                "SurveyStake" when PlainForm(owner,"|") && render.ColorString=="&Y" => PeatWorksPalette.Picket,
                "ReadingTable" when PlainForm(owner,"=") && render.ColorString=="&W" => PeatWorksPalette.Folio,
                "DeadTree" when PlainForm(owner,"T") && render.ColorString=="&w" => PeatWorksPalette.Pollard+Pattern(x,y)%4,
                "Campfire" => FerryBody(owner),
                _ => null
            };
        }
    }
}
