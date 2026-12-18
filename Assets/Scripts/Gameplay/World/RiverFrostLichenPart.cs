using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // A plant on a damp bank, independent of the underlying fixed clay deposit.
    // Only a harvest writes state. Missing years never accumulate.
    public sealed class RiverFrostLichenPart : Part, IDescribeQuickWorldState, IMenuStatus, IMarksActionCells
    {
        const string Action="PickFrostLichen", Prefix=Action+"|", Product="FrostLichen";
        public override string Name => "RiverFrostLichen";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 36;
        public int PickedYear;
        public bool SecondFrond;
        internal enum Growth { None, Fronds, Cut, Buds, Bloom }

        // About one year in eight, the second Stillness shower opens buds
        // on intact fronds. Picking them early removes the buds too.
        static bool BudYear(int seed,int year)
        {
            uint mix=unchecked(((uint)seed ^ (uint)year*0x9e3779b9u)*0x85ebca6bu);
            return ((mix ^ (mix>>16)) & 7)==7;
        }

        internal Growth Stage(Zone zone,int tick,out int year)
        {
            year=0;
            var now=RegionalWeather.Current(zone,tick,RegionalWeather.PolicyVersion);
            if(!now.Valid || now.Season!=3)return Growth.None;
            year=now.Window/RegionalWeather.CycleWindows+1;
            if(PickedYear<0 || PickedYear>year || (PickedYear==0 && SecondFrond))return Growth.None;
            if(PickedYear==year)return SecondFrond ? Growth.Fronds : Growth.Cut;
            int seed=WorldLocationContext.For(zone).WorldSeed;
            if(!BudYear(seed,year))return Growth.Fronds;
            int start=now.Window-now.Window%RegionalWeather.WindowsPerSeason;
            int first=RegionalWeather.NextRainWindow(seed,BiomeType.Spread,start);
            int second=first<0 ? -1 : RegionalWeather.NextRainWindow(seed,BiomeType.Spread,first+1);
            return second>=0 && now.Window>second ? Growth.Bloom : Growth.Buds;
        }

        Growth Read(Zone zone,out int year)
        {
            year=0;
            if(ParentEntity?.GetPart<RiverFrostLichenPart>()!=this
                || ParentEntity.GetPart<RiverClayShelfPart>()?.Read(zone)!=RiverClayShelfPart.Exposure.Submerged)
                return Growth.None;
            return Stage(zone,WorldClock.CurrentTick,out year);
        }

        static string Guide(Growth stage) => stage switch
        {
            Growth.Fronds=>"Pick one frost lichen. Use it to freeze wet ground or brew a cold tonic.",
            Growth.Buds=>"Frost lichen has buds. Pick one now or leave it through the second Stillness rain for two.",
            Growth.Bloom=>"Frost bloom. Pick two frost lichen, one at a time.",
            Growth.Cut=>"Only cut stems remain. Frost lichen grows back next Stillness.",
            _=>null
        };

        public string DescribeState(DescribeContext context) => context!=null && context.Owner==ParentEntity
            ? Guide(Read(context.Zone,out _)) : null;

        public void AppendMenuStatus(DescribeContext context,List<string> lines)
        {
            if(context==null || context.Owner!=ParentEntity)return;
            var stage=Read(context.Zone,out _);
            if(stage is Growth.Buds or Growth.Cut)lines.Add(Guide(stage));
        }

        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(Prefix,StringComparison.Ordinal)==true;
        bool Reach(Entity actor,Zone zone) => WorldResourceActions.Nearby(actor,ParentEntity,zone)
            && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked()!=true;

        public override bool HandleEvent(GameEvent e)
        {
            bool query=e.ID=="GetInventoryActions";
            if(!query && (e.ID!="InventoryAction" || !OwnsInventoryReceipt(e.GetStringParameter("Command"))))return true;
            var actor=e.GetParameter<Entity>("Actor");
            var zone=e.GetParameter<Zone>("Zone")??actor?.SpatialZone;
            var stage=Read(zone,out int year);
            if(stage is Growth.None or Growth.Cut || !Reach(actor,zone)
                || actor.GetPart<InventoryPart>() is not { } pack)return true;
            var factory=WorldLocationContext.For(zone).Factory;
            if(!HarvestablePart.CanCreateYield(factory,Product)
                || !factory.Blueprints[Product].Parts.TryGetValue("Reagent",out var reagent)
                || !reagent.TryGetValue("PropertiesRaw",out var cold) || cold!="cold:2")return true;
            int weight=SiftableStockPart.Weight(factory,Product);
            if(weight<0)return true;
            bool fits=pack.MaxWeight<0 || (long)pack.GetCarriedWeight()+weight<=pack.MaxWeight;
            string key=Prefix+ParentEntity.ID+"|"+year+"|"+stage;
            if(query)
            {
                var list=e.GetParameter<InventoryActionList>("Actions");
                string label=stage==Growth.Bloom ? "pick frost lichen (2 here)" : "pick frost lichen";
                string hint=stage==Growth.Buds ? "Picking now takes the buds too."
                    : "Freeze wet ground with it, load a spring trap or brew a cold tonic.";
                if(fits)list?.AddActionWithHint(Action,label,key,hint,'l',100,time:ActionTime.OneAction);
                else list?.AddDisabled(Action,label,"pack_full","Make room for "+weight+" lb of frost lichen.",'l',100);
                return true;
            }
            if(!fits || key!=e.GetStringParameter("Command") || e.GetParameter<Entity>("Item")!=ParentEntity
                || e.GetParameter<InventoryTransaction>("InventoryTransaction") is not { } tx
                || !tx.TryClaim(ParentEntity,actor,key))return true;
            var from=zone.GetEntityCell(actor);
            var cell=zone.GetEntityCell(ParentEntity);
            var owner=ParentEntity;
            var pool=owner.GetPart<LiquidPoolPart>();
            int volume=pool.Volume;
            var item=factory.CreateEntity(Product);
            if(!PreparationActions.Fresh(item,Product) || item.GetPart<ReagentPart>()?.PropertiesRaw!="cold:2")return true;
            int oldYear=PickedYear;
            bool oldSecond=SecondFrond, remains=stage==Growth.Bloom;
            tx.Do(()=>{PickedYear=year;SecondFrond=remains;},()=>{PickedYear=oldYear;SecondFrond=oldSecond;});
            var receipt=InventoryTransferSnapshot.Capture(pack,item);
            tx.Do(null,receipt.Restore);
            if(!receipt.Apply(()=>pack.AddCraftedUnitWithinCapacity(item,out _)) || !receipt.ClaimChanges(tx,actor,key))return true;
            receipt.WatchChangedOwners(tx);
            tx.BeforeCommit(()=>Read(zone,out var current)==(remains ? Growth.Fronds : Growth.Cut)
                && current==year && PickedYear==year && ParentEntity==owner && owner.GetPart<LiquidPoolPart>()==pool
                && pool.Volume==volume && zone.GetEntityCell(owner)==cell && zone.GetEntityCell(actor)==from
                && actor.GetPart<InventoryPart>()==pack && Reach(actor,zone));
            tx.AfterCommit(()=>{
                RiverClayShelfPart.DirtyReach(cell);
                MessageLog.Add(remains ? "You pick one frost lichen. One frond remains." : "You pick the frost lichen.");
            });
            e.Handled=true;
            return false;
        }
    }
}
