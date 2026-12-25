using System;
using System.Linq;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // A frame and each reusable ball keep their own work, including when
    // dropped or stored. Neither is stackable. A coat lasts one impact.
    public sealed class SlingGearPart : Part, IToolMenuState, IDescribeUse, IInventoryActionReceiptOwner
    {
        public override string Name => "SlingGear";
        public const int SecondStrength=18;
        public bool Braced, Spiked;
        public string First="", Second="", Liquid="", Brew="";
        bool Ball => ParentEntity?.BlueprintName=="SlingBall";
        bool Frame => ParentEntity?.BlueprintName=="Slingshot";
        bool Coated => Liquid!="" || Brew!="";
        const string Prefix="FitSling|";
        public bool OwnsInventoryReceipt(string command)=>command?.StartsWith(Prefix,StringComparison.Ordinal)==true
            && ParentEntity?.GetPart<SlingGearPart>()==this;

        static string Label(string family)=>family switch
        {
            "ShortBlades"=>"short blades", "LongBlades"=>"long blades",
            ""=>"empty", _=>family.ToLowerInvariant()
        };

        public string ToolMenuState()=>Ball
            ? (Spiked?"spiked":"smooth")+(Liquid!=""?" · "+Liquid:Brew!=""?" · "+Brew:"")
            : (Braced?"braced · ":"")+Label(First)+(Braced?" / "+Label(Second):"");
        public int Order=>15;
        public void DescribeUse(DescribeContext context,UseGuide guide)
        {
            guide.How.Add(Ball?"In the pack, fit an iron spike or dip the ball in a filled flask or a brewed coating."
                :"Equip in a hand. Press V, choose a shot, aim and confirm. Use the pack to fit a launcher or frame brace.");
            guide.Limits.Add(Ball?"A spike stays fitted. Liquid or brew wears off on impact."
                :"The first launcher works on a plain frame. A second needs a brace and Strength "+SecondStrength+".");
            guide.Notes.Add(ToolMenuState());
        }

        public bool Held(Entity actor)
        {
            var frame=ParentEntity;
            return Frame && frame.GetPart<SlingGearPart>()==this && actor!=null
                && frame.GetPart<PhysicsPart>()?.Equipped==actor && frame.SpatialZone==null
                && actor.GetPart<Body>()?.GetParts().Any(p=>p.Type=="Hand" && p.Equipped==frame)==true
                && !frame.HasEffect<BrokenEffect>() && !frame.HasEffect<FrozenEffect>() && !RepairablePart.BlocksFunction(frame);
        }
        public static bool Flask(Entity item)=>item?.BlueprintName is "LiquidFlask" or "TonicFlask" or "ClayFlask"
            && item.GetPart<LiquidVesselPart>() is { Volume:>0 } v && v.Volume<=v.Capacity
            && LiquidRegistry.IsInitialized && LiquidRegistry.Get(v.LiquidId)!=null;

        public bool Accepts(Entity actor, Entity ammo)
        {
            if(!Frame || actor==null || ammo==null || ammo==ParentEntity || ammo.HasTag("Creature")
               || ammo.HasPart<ContainerPart>() || ammo.HasPart<GasGrenadePart>()) return false;
            if(ammo.HasPart<LiquidVesselPart>()) return Flask(ammo);
            if(ThrowPayloadResolver.HasTonicPayload(ammo)) return true;
            if(ammo.BlueprintName is "SlingBall" or "SillBankGravel" or "GlowQuartz" or "ChoirIron" or "MuteStone"
                or "SpurgrassSpine" or "IronSpikeComponent" or "FireClay" or "Tepuibone" or "CoarseGrit" or "PaleSalt") return true;
            var weapon=ammo.GetPart<MeleeWeaponPart>();
            if(weapon==null) return false;
            string family=CombatMomentum.WeaponFamily(weapon,true).ToString();
            return First==family || Braced && Second==family && actor.GetStatValue("Strength",0)>=SecondStrength;
        }

        public static int Range(Entity actor,Entity ammo) => Math.Max(8,HandlingService.GetThrowRange(actor,ammo)+4);

        string Option(Entity actor,Entity stock)
        {
            if(stock==null || stock==ParentEntity || !PreparationRecipeService.UsableStock(actor,stock)
                || LocalPorterReservationPart.Blocks(stock)) return null;
            if(Ball)
            {
                if(!Spiked && stock.BlueprintName=="IronSpikeComponent") return "fit iron spike";
                if(Coated) return null;
                if(Flask(stock) && (stock.GetPart<StackerPart>()?.StackCount??1)==1)
                    return "dip in "+stock.GetPart<LiquidVesselPart>().LiquidId+" (1 unit)";
                if(stock.GetPart<BrewItemPart>() is {} brew && Coats(brew))
                    return "coat with "+brew.EffectsRaw;
                return null;
            }
            if(!Frame) return null;
            if(!Braced && stock.BlueprintName=="SlingBrace") return "brace frame for a second launcher";
            if(!stock.BlueprintName.StartsWith("SlingFork",StringComparison.Ordinal)) return null;
            string family=stock.BlueprintName.Substring("SlingFork".Length);
            if(!Enum.TryParse<CombatMomentum.Family>(family,out var key) || key.ToString()!=family
                || key<CombatMomentum.Family.ShortBlades
                || key>CombatMomentum.Family.Improvised || family==First || family==Second) return null;
            return "fit "+Label(family)+" launcher";
        }
        /// <summary>Any brew that does something to whoever it lands on, as a quench takes it. One that only helps is left for drinking.</summary>
        static bool Coats(BrewItemPart brew)
        {
            if(brew.Form=="Food") return false;
            if(brew.Form=="Coating") return brew.GetEffects().Count>0;
            foreach(var entry in brew.GetEffects())
                if(TonicEffectFactory.Create(entry.Property,0,"",entry.Potency,null) is {} effect && effect is not StoneskinEffect) return true;
            return false;
        }
        string LockReason(Entity actor,Entity stock)
        {
            if(!Frame || stock.BlueprintName=="SlingBrace" || First=="") return null;
            if(!Braced) return "Fit a frame brace first.";
            if(Second!="") return "Both launchers are fitted.";
            return actor.GetStatValue("Strength",0)<SecondStrength?"Second launcher requires Strength "+SecondStrength+".":null;
        }

        string Command(Entity stock)=>Prefix+PreparationActions.Escaped(stock)+"|"+ToolMenuState()+"|"
            +stock.BlueprintName+"|"+stock.GetPart<LiquidVesselPart>()?.ToolMenuState()+"|"+stock.GetPart<BrewItemPart>()?.EffectsRaw;
        public override bool HandleEvent(GameEvent e)
        {
            if(e.ID!="GetInventoryActions" && e.ID!="InventoryAction") return true;
            var actor=e.GetParameter<Entity>("Actor");
            if(!PreparationRecipeService.UsableStock(actor,ParentEntity)) return true;
            var pack=actor.GetPart<InventoryPart>();
            if(e.ID=="GetInventoryActions")
            {
                var rows=e.GetParameter<InventoryActionList>("Actions");
                foreach(var item in pack.Objects)
                {
                    var option=Option(actor,item);
                    if(option==null) continue;
                    var reason=LockReason(actor,item);
                    if(reason!=null) rows.AddDisabled("FitSling",option,"socket",reason,'\0',22);
                    else rows.AddAction("FitSling",option,Command(item),'\0',22);
                }
                return true;
            }
            var command=e.GetStringParameter("Command");
            if(!OwnsInventoryReceipt(command)) return true;
            var stock=pack.Objects.FirstOrDefault(x=>x!=null && Command(x)==command);
            if(stock==null || Option(actor,stock)==null || LockReason(actor,stock)!=null) return true;
            var tx=e.GetParameter<InventoryTransaction>("InventoryTransaction");
            var zone=PreparationActions.ZoneFor(e,actor);
            if(!PreparationActions.Begin(actor,ParentEntity,zone,tx,command) || !tx.TryClaim(stock,actor,command)) return true;
            var state=ToolMenuState();
            var vessel=stock.GetPart<LiquidVesselPart>();
            var recipe=stock.BlueprintName;
            string liquid=vessel?.LiquidId, brew=stock.GetPart<BrewItemPart>()?.EffectsRaw;
            int quantity=vessel?.Volume??0;
            if(vessel!=null)
            {
                tx.Do(()=>{ if(--vessel.Volume==0) vessel.LiquidId=""; },
                    ()=>{ vessel.Volume=quantity; vessel.LiquidId=liquid; });
            }
            else
            {
                var payment=InventoryTransferSnapshot.Capture(pack,stock);
                tx.Do(null,payment.Restore);
                if(!payment.Apply(()=>pack.TryConsumeOne(stock)) || !payment.ClaimChanges(tx,actor,command)) return true;
            }
            tx.BeforeCommit(()=>PreparationActions.Carried(actor,ParentEntity) && ParentEntity.GetPart<SlingGearPart>()==this
                && actor.SpatialZone==zone && ToolMenuState()==state && LockReason(actor,stock)==null
                && (vessel==null || PreparationActions.Carried(actor,stock) && stock.GetPart<LiquidVesselPart>()==vessel
                    && vessel.Volume==quantity-1 && vessel.LiquidId==(quantity==1?"":liquid)));
            var old=(Braced,Spiked,First,Second,Liquid,Brew);
            tx.ApplyAtCommit(()=>
            {
                if(vessel!=null) Liquid=liquid;
                else if(brew!=null) Brew=brew;
                else if(recipe=="IronSpikeComponent") Spiked=true;
                else if(recipe=="SlingBrace") Braced=true;
                else if(First=="") First=recipe.Substring("SlingFork".Length);
                else Second=recipe.Substring("SlingFork".Length);
            },()=>(Braced,Spiked,First,Second,Liquid,Brew)=old);
            tx.AfterCommit(()=>MessageLog.Add((Ball?"Sling ball":"Slingshot")+" · "+ToolMenuState()));
            e.Handled=true;
            return false;
        }

        internal void SpendCoat(Entity target, Entity source, Zone zone)
        {
            if(!Ball || !Coated) return;
            string fluid=Liquid, mixture=Brew;
            Liquid=Brew="";
            if(target==null || target.GetStatValue("Hitpoints",0)<=0) return;
            if(fluid!="") target.ApplyEffect(new LiquidCoveredEffect(fluid,1),source,zone);
            if(mixture!="") foreach(var entry in BrewPropertyAmount.ParseList(mixture,lowerCaseNames:false))
            {
                var effect=TonicEffectFactory.Create(entry.Property,0,"",entry.Potency,source);
                if(effect!=null) target.ApplyEffect(effect,source,zone);
            }
        }
    }
}
