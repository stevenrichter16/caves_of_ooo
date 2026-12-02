using System.Collections;
using System.Linq;
using CavesOfOoo.Core;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class DesignLabFieldPlayer
    {
        bool IsQuietWork=>workFixture?.phase=="quiet-work";
        const string QuietWorkFixtureDescription="Reserved seed66/67 depth9 quiet cold-work checkpoint after actual core-command Bone acquisition, disclosed player-only assisted carry and one paid wait. This native continuation starts with the previously acquired Bone already carried: it performs no pickup and claims no native acquisition or surface journey. Verified exact checkpoint import/native boot C; original source, finite stock, dagger and Bone stack are retained. Exact-source C/inventory menu host entry and complete-map route planning are assisted; row/option choices, optional unnecessary throw, movement, ascent and F5/F6 use native keys. The source zone has no sound hunters. Work/retreat is bounded at32 paid actions, followed by one actual ascent action, with scheduler overshoots retained as failures.";
        const string QuietWorkCanVerify="Native continuation of the documented core acquisition: direct gathering or an unnecessary one-unit Bone throw, exact dagger C-menu work, finite stock/output accounting, retreat to a real stair, actual ascent retaining every earned unit, and in-session F5/F6 preservation. Native pickup is not performed. Comparison with the other declared strategy remains a separate outcome.";

        IEnumerator VerifyQuietWorkPreparation(Entity bone,Zone source)
        {
            Require(workFixture.depth==9&&workFixture.tier==4&&workFixture.acquisition!=null
                &&(workFixture.strategy=="direct-work"||workFixture.strategy=="unnecessary-throw-work"),
                "quiet continuation uses the exact reserved core-acquisition receipt and declared contrast strategy");
            Require(!source.GetReadOnlyEntities().Any(e=>e.HasPart<HuntsBySoundPart>())&&hunter==null,
                "the actual quiet source zone contains no sound hunter");
            Require(bone?.BlueprintName=="Bone"&&FindOwned(WorkSite.bone)==bone&&source.GetEntityCell(bone)==null
                &&Units(bone)==WorkSite.boneUnits&&At.X==WorkSite.x&&At.Y==WorkSite.y,
                "the exact previously acquired Bone stack is already carried at the recorded source approach");
            Check("work_core_acquisition_checkpoint_retained",NativeBoneState(source)!=null&&FindOwned(daggerId)!=null);
            observations.Add(new{phase="quiet-work-prior-core-preparation",nativePickupPerformed=false,
                coreReceipt=workFixture.acquisition,checkpointTick=workFixture.checkpointTick,
                carriedBone=bone.ID,quantity=Units(bone),boundary="Preparation belongs to the core receipt; native arm starts here."});
            yield return Capture("work-01-already-acquired-bone");
        }
    }
}
