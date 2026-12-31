using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    internal sealed partial class PeatWorksRelief
    {
        // The salt water and the peat's black water must not replace the
        // fallback signal for a mixture, ice, or a different pool material.
        static int? BankBody(Zone zone,int x,int y,Entity owner)
        {
            if (owner?.BlueprintName is not ("CopperPipe" or "BrinePool" or "PeatBog")
                || zone.ZoneID==SumpholdCompositionPlan.ZoneID || IsCopse(zone.ZoneID)) return null;
            return BankMaterial(zone,x,y,owner);
        }

        // The eligibility of a Sodden copse is regional. Only the material and
        // supply rules carry over to pools among the Spread's fields.
        static int? BankMaterial(Zone zone,int x,int y,Entity owner)
        {
            bool salt=owner.BlueprintName=="BrinePool";
            if (salt ? !FlatPixelKitchenBrineCatalog.HasBrineBody(owner)
                     : !FlatPixelSpreadEnvironmentCatalog.IsEligibleFixture(owner)) return null;
            if (owner.BlueprintName=="CopperPipe") return PeatWorksPalette.Elbow;
            var state=zone.TileState.Get(x,y);
            int volume=owner.GetPart<LiquidPoolPart>().Volume;
            if (volume<0) return null;
            if (state==null || state.Coatings.Count==0)
            {
                if (volume>0) return null;
            }
            else if (salt ? !FlatPixelKitchenBrineCatalog.IsSoleLiveBrine(state)
                          : state.Coatings.Count!=1 || state.Coatings[0].Id!="water" || state.Coatings[0].Turns<=0)
                return null;

            // A last flaskful, then exposed mud. Only the visible pool supply
            // controls the waterline. A lingering surface coating is separate.
            int band=volume==0 ? (state?.Coatings.Count>0 ? 3 : 0) : volume<=12 ? 1 : 2;
            return (salt ? PeatWorksPalette.Salt : PeatWorksPalette.Bog)+16*band;
        }

        internal static bool ShowsBankLiquid(Zone zone,int x,int y,in FlatPixelGreyboxCell flat)
            => !flat.Remembered && (flat.Owner?.BlueprintName is "BrinePool" or "PeatBog")
                && SupportsSodden(zone)
                && BankBody(zone,x,y,flat.Owner).HasValue && ReferenceEquals(VisibleSource(zone,x,y),flat.Owner);

        static int? JoinedBank(Zone zone,int x,int y,Entity owner,Entity drawingBrine=null)
        {
            // Only a real change of band arms the dip. A last flask used
            // to be full water. An empty hollow used to be a last flask.
            int? ShownBand(int u,int v,Entity body)
            {
                var band=BankBody(zone,u,v,body);
                if (band==null || body!=drawingBrine) return band;
                return PeatWorksPalette.Salt+(body.GetPart<LiquidPoolPart>().Volume==0 ? 16 : 32);
            }
            if (ShownBand(x,y,owner) is not int first || !ReferenceEquals(VisibleSource(zone,x,y),owner)) return null;
            // Two touching pools can have independent supplies. A dry half
            // needs its own shoreline, even with a wet neighbor.
            bool Joins(int u,int v)
            {
                var neighbor=VisibleSource(zone,u,v);
                if (neighbor?.BlueprintName==owner.BlueprintName) return ShownBand(u,v,neighbor)==first;
                // A bank stays joined when the neighbor changes
                // drawing layers. Leave frozen, hidden and competing
                // sources and the separate district banks alone.
                return owner.BlueprintName=="BrinePool" &&
                    FlatPixelSoddenTravelCatalog.BoardCover(neighbor) && OpenFen(zone) &&
                    zone.TileState.Get(u,v) is not { Cold:>0 } && FieldWaterBand(zone,u,v)==first;
            }
            int edges=(Joins(x,y-1)?1:0)+(Joins(x+1,y)?2:0)+(Joins(x,y+1)?4:0)+(Joins(x-1,y)?8:0);
            if (owner.BlueprintName=="BrinePool" && OpenFen(zone))
            {
                first=first switch
                {
                    PeatWorksPalette.Salt => PeatWorksPalette.DrySalt,
                    PeatWorksPalette.Salt+16 => PeatWorksPalette.LastBrine,
                    PeatWorksPalette.Salt+48 => PeatWorksPalette.DampSalt,
                    _ => first
                };
            }
            return first+edges;
        }
    }
}
