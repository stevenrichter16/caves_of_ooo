using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>Explicit permission to sacrifice one carried unit for body-coat
    /// cleanup. Capacity is instance state; zero disables the use. No ground
    /// cleaning, medical cure or material-name inference is granted.</summary>
    public sealed class BodyAbsorbentPart : Part
    {
        public override string Name => "BodyAbsorbent";
        public int Capacity;
        public const int BandageCapacity = 12;

        // Deliberately bounded admission: unknown instance behavior and stored
        // resources need an explicit sacrifice policy before they can be spent.
        static bool SimpleDisposable(Entity item)
        {
            foreach(var part in item.Parts)
            {
                if(part == null || part.ParentEntity != item)return false;
                var type=part.GetType();
                if(type==typeof(BodyAbsorbentPart) || type==typeof(RenderPart) || type==typeof(PhysicsPart)
                    || type==typeof(ExaminablePart) || type==typeof(CommercePart) || type==typeof(StackerPart)
                    || type==typeof(HandlingPart) || type==typeof(MaterialPart) || type==typeof(CompositionPart)
                    || type==typeof(ReagentPart) || type==typeof(TonicPart) || type==typeof(CureTonicPart))continue;
                if(!MaterialProcessPayloadPolicies.IsInertTracking(part))return false;
            }
            return true;
        }
        internal static bool SameStackCapability(Entity a,Entity b)
            => StackCapacity(a,out int ac) && StackCapacity(b,out int bc) && ac==bc;
        static bool StackCapacity(Entity item,out int capacity)
        {
            capacity=item.BlueprintName=="PrismreedPith" ? BodyCoatingCleanupActions.MaximumAmount
                : item.BlueprintName=="KnotflaxBandage" ? BandageCapacity : 0;
            bool found=false;
            foreach(var part in item.Parts)
                if(part is BodyAbsorbentPart absorbent)
                {
                    if(found || absorbent.ParentEntity!=item)return false;
                    found=true; capacity=absorbent.Capacity;
                }
            return true;
        }

        internal static bool TryRead(Entity item, out BodyAbsorbentPart provider, out int capacity)
        {
            provider = item?.GetPart<BodyAbsorbentPart>(); capacity = 0;
            if (item == null || !SimpleDisposable(item)) return false;
            if (provider != null)
            {
                if (provider.ParentEntity != item || item.Parts.Count(p => p is BodyAbsorbentPart) != 1) return false;
                capacity = provider.Capacity;
            }
            else
            {
                // Narrow read-only adapter for pre-capability saved items. An
                // explicit Part, including Capacity=0, always overrides it.
                if (item.BlueprintName == "PrismreedPith") capacity = BodyCoatingCleanupActions.MaximumAmount;
                else if (item.BlueprintName == "KnotflaxBandage") capacity = BandageCapacity;
            }
            return capacity > 0;
        }
    }
}
