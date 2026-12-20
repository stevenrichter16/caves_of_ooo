using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>A Part's explicit processing contract. Implementations must be
    /// pure: validate before creation, then retain immutable live-state evidence.
    /// Register a policy for a new Part instead of editing the transaction engine.</summary>
    public interface IMaterialProcessPartPolicy
    {
        bool ValidTemplate(IReadOnlyDictionary<string,string> parameters);
        bool MatchesTemplate(Part part,IReadOnlyDictionary<string,string> parameters);
        object Capture(Part part);
        bool Matches(Part part,object state);
    }
    /// <summary>An explicit contract for an extra Part attached to one input.
    /// Output creation still requires the stricter authored-template admission.</summary>
    public interface IMaterialProcessInstancePartPolicy : IMaterialProcessPartPolicy
    { bool AllowsInstance(Part part); }
    /// <summary>Separate opt-in proof that construction/Initialize/ObjectCreated
    /// create no external inventory, currency or world side effects.</summary>
    public interface IMaterialProcessCreationPartPolicy : IMaterialProcessPartPolicy
    { bool AllowsCreation { get; } }
    /// <summary>Marks a Part that gameplay attaches to ANY item and never removes (a throw receipt, an effects list).
    /// While inert it carries no recipe-relevant state, so it must not make a declared input unsplittable, unmergeable
    /// or ambiguous. A live one (an outstanding recovery claim, an active effect) is treated as private state and refuses.
    /// Assembly-internal and built-in only: adding another bookkeeping Part means editing this file, on purpose.</summary>
    internal interface IMaterialProcessTrackingPolicy { bool Inert(Part part); }
    public static class MaterialProcessPayloadPolicies
    {
        static readonly Dictionary<Type,IMaterialProcessPartPolicy> Policies=new Dictionary<Type,IMaterialProcessPartPolicy>();
        static MaterialProcessPayloadPolicies()
        {
            foreach(var type in new[]{typeof(RenderPart),typeof(PhysicsPart),typeof(ExaminablePart),typeof(CommercePart),
                typeof(StackerPart),typeof(WeaponComponentPart),typeof(MaterialPart),typeof(CompositionPart),typeof(GritMaterialPart),
                typeof(PreparationRecipePart),typeof(MaterialProcessInputPart),typeof(MeleeWeaponPart),typeof(HandlingPart),typeof(FieldWorkToolPart),typeof(DirectedAirPart),typeof(TrailMarkingPart),typeof(TrailMarkPart),typeof(CargoSledPart),typeof(CargoFittingsPart),typeof(ScreeningToolPart),typeof(MineralPreparationPart),typeof(DirectLiquidPumpPart),typeof(LiquidPoolPart)})Policies[type]=new ScalarPolicy(type);
            foreach(var type in new[]{typeof(ArmorPart),typeof(EquippablePart),typeof(ThermalPart),typeof(RepairablePart)})
                Policies[type]=new ScalarPolicy(type,false);
            // Input-only data capability: creation remembers payload protection.
            // It is not admitted as a nested stock/output creation permission.
            Policies[typeof(SiftableStockPart)]=new ScalarPolicy(typeof(SiftableStockPart),false);
            Policies[typeof(RepairMaterialPart)]=new ScalarPolicy(typeof(RepairMaterialPart));
            Policies[typeof(BotanicalProcessingPart)]=new ScalarPolicy(typeof(BotanicalProcessingPart));
            Policies[typeof(SeedPart)]=new ScalarPolicy(typeof(SeedPart));
            Policies[typeof(ReagentPart)]=new ScalarPolicy(typeof(ReagentPart));
            Policies[typeof(TorchRefuelPart)]=new ScalarPolicy(typeof(TorchRefuelPart),false);
            // Compared by inertness only, never by Revision: consuming the last unit of a stack invalidates its throw
            // receipt (bumping Revision), which must not make the commit that caused it refuse.
            Policies[typeof(ThrownRecoveryPart)]=new TrackingPolicy<ThrownRecoveryPart>(t=>string.IsNullOrEmpty(t.ThrowerId) && string.IsNullOrEmpty(t.ItemId)
                && string.IsNullOrEmpty(t.Blueprint) && string.IsNullOrEmpty(t.ZoneId) && t.Serial==0);
            Policies[typeof(StatusEffectsPart)]=new TrackingPolicy<StatusEffectsPart>(t=>t.EffectCount==0);
            // Cosmetic labels do not change material capability. Native stack operations
            // separately require equal labels and copy them when splitting physical units.
            Policies[typeof(StorageLabelPart)]=new TrackingPolicy<StorageLabelPart>(t=>StorageLabels.TryRead(t.ParentEntity,out _));
        }
        public static void Register(Type partType,IMaterialProcessPartPolicy policy)
        {
            if(partType==null || !typeof(Part).IsAssignableFrom(partType) || policy==null)throw new ArgumentException("A Part and explicit policy are required.");
            if(Policies.TryGetValue(partType,out var existing) && existing is IMaterialProcessTrackingPolicy)throw new ArgumentException("A built-in bookkeeping Part cannot be given another policy.");
            Policies[partType]=policy;
        }
        public static bool Unregister(Type type,IMaterialProcessPartPolicy expected)
        {return type!=null && Policies.TryGetValue(type,out var current) && current==expected && Policies.Remove(type);}
        internal static IMaterialProcessPartPolicy Get(Type type)=>Policies.TryGetValue(type,out var policy)?policy:null;
        // Pure component definition for previews and field binding. No Entity,
        // Initialize or ObjectCreated callback is run to read authored numbers.
        internal static WeaponComponentPart ReadComponentDefinition(CavesOfOoo.Data.EntityFactory factory,string blueprint)
        {
            if(factory==null || !factory.Blueprints.TryGetValue(blueprint,out var bp) || !bp.Parts.TryGetValue("WeaponComponent",out var values)
                || Get(typeof(WeaponComponentPart)) is not ScalarPolicy scalar || !scalar.ValidTemplate(values))return null;
            return scalar.Template(values) as WeaponComponentPart;
        }

        internal static bool IsInertTracking(Part part)=>part!=null && Get(part.GetType()) is IMaterialProcessTrackingPolicy tracking && tracking.Inert(part);
        internal static bool CanSplitProcessingInput(Entity owner)
            => !MaterialProcessRegistry.IsPayload(owner) || SplitStats(owner)
                && owner.Parts.All(p=>p!=null && (Get(p.GetType()) is ScalarPolicy scalar && scalar.CanClone(p)
                    || IsInertTracking(p) || ConnectedClayProvenance.CompatibleStamp(owner,p)));
        static bool SplitStats(Entity owner)
            => owner.Statistics?.Count==0 || owner.BlueprintName=="LeatherArmor" && owner.HasPart<ArmorPart>()
                && owner.Statistics?.Count==1 && owner.Statistics.TryGetValue("Hitpoints",out var hp)
                && hp!=null && hp.Owner==owner && hp.Name=="Hitpoints";
        static bool SameStats(Entity a,Entity b)
            => a.Statistics.Count==b.Statistics.Count && a.Statistics.All(p=>b.Statistics.TryGetValue(p.Key,out var q)
                && p.Value!=null && q!=null && p.Value.Owner==a && q.Owner==b && p.Value.Name==q.Name
                && p.Value.sValue==q.sValue && p.Value.BaseValue==q.BaseValue && p.Value.Bonus==q.Bonus
                && p.Value.Penalty==q.Penalty && p.Value.Boost==q.Boost && p.Value.Min==q.Min && p.Value.Max==q.Max);
        internal static bool CanMergeProcessingInputs(Entity first,Entity second)
        {
            if(!MaterialProcessRegistry.IsPayload(first) && !MaterialProcessRegistry.IsPayload(second))return true;
            if(!MaterialProcessRegistry.IsPayload(first) || !MaterialProcessRegistry.IsPayload(second)
                || !CanSplitProcessingInput(first) || !CanSplitProcessingInput(second))return false;
            // A validated clay stamp is compared and transferred by the quantity operation.
            var left=first.Parts.Where(p=>!IsInertTracking(p) && p is not ConnectedClayOriginPart).ToArray();
            var right=second.Parts.Where(p=>!IsInertTracking(p) && p is not ConnectedClayOriginPart).ToArray();
            if(left.Length!=right.Length)return false;
            bool Same<K,V>(IDictionary<K,V> a,IDictionary<K,V> b)=>a!=null&&b!=null&&a.Count==b.Count&&a.All(p=>b.TryGetValue(p.Key,out var v)&&EqualityComparer<V>.Default.Equals(p.Value,v));
            if(!Same(first.Tags,second.Tags)||!Same(first.Properties,second.Properties)||!Same(first.IntProperties,second.IntProperties)||!SameStats(first,second))return false;
            // A saved material can predate a recipe Part. Commerce is passive
            // value data. Align that one Part on these private copies, keeping
            // every active Part in relative order and comparing the value below.
            int price = Array.FindIndex(left, p => p.GetType() == typeof(CommercePart));
            int otherPrice = Array.FindIndex(right, p => p.GetType() == typeof(CommercePart));
            if ((price < 0) != (otherPrice < 0)) return false;
            if (price >= 0)
            {
                if (left.Count(p => p is CommercePart) != 1 || right.Count(p => p is CommercePart) != 1) return false;
                if (price != otherPrice)
                {
                    var value = right[otherPrice];
                    if (price < otherPrice) Array.Copy(right, price, right, price + 1, otherPrice - price);
                    else Array.Copy(right, otherPrice + 1, right, otherPrice, price - otherPrice);
                    right[price] = value;
                }
            }
            for(int i=0;i<left.Length;i++)
            {var policy=Get(left[i].GetType());if(left[i].GetType()!=right[i].GetType()||!policy.Matches(right[i],policy.Capture(left[i])))return false;}
            return true;
        }

        /// <summary>Policy for a built-in bookkeeping Part. Never a valid authored template; never a creation payload.</summary>
        sealed class TrackingPolicy<T>:IMaterialProcessInstancePartPolicy,IMaterialProcessTrackingPolicy where T:Part
        {
            readonly Func<T,bool> inert;
            internal TrackingPolicy(Func<T,bool> inert){this.inert=inert;}
            public bool ValidTemplate(IReadOnlyDictionary<string,string> parameters)=>false;
            public bool MatchesTemplate(Part part,IReadOnlyDictionary<string,string> parameters)=>false;
            public bool Inert(Part part)=>part is T typed && inert(typed);
            public bool AllowsInstance(Part part)=>Inert(part);
            public object Capture(Part part)=>Inert(part);
            public bool Matches(Part part,object state)=>part is T && state is bool saved && saved==Inert(part);
        }

        // A bounded adapter for the existing simple data Parts. This is not a
        // general object serializer: only scalar authoring fields are supported.
        sealed class ScalarPolicy : IMaterialProcessCreationPartPolicy
        {
            public bool AllowsCreation { get; }
            readonly Type type; readonly FieldInfo[] fields;
            public ScalarPolicy(Type type,bool creationSafe=true)
            {
                this.type=type;AllowsCreation=creationSafe;
                fields=type.GetFields(BindingFlags.Public|BindingFlags.Instance).Where(f=>f.Name!="ParentEntity"
                    && !(type==typeof(PhysicsPart)&&(f.Name=="InInventory"||f.Name=="Equipped"))
                    && !(type==typeof(StackerPart)&&f.Name=="StackCount")
                    && f.Name!="MaterialTags").OrderBy(f=>f.Name,StringComparer.Ordinal).ToArray();
            }
            object Value(Part part,FieldInfo field)
            {
                var value=field.GetValue(part);
                return type==typeof(EquippablePart) && (field.Name=="AppliedEquipBonuses" || field.Name=="AppliedEquipSkillBonuses")
                    && value==null?"":value;
            }
            internal bool CanClone(Part part)=>(part is not EquippablePart equip
                || string.IsNullOrEmpty(equip.AppliedEquipBonuses) && string.IsNullOrEmpty(equip.AppliedEquipSkillBonuses))
                && fields.All(f=>f.FieldType.IsPrimitive || f.FieldType.IsEnum || f.FieldType==typeof(string) || f.GetValue(part)==null);
            internal Part Template(IReadOnlyDictionary<string,string> parameters)
            {
                var part=(Part)Activator.CreateInstance(type);
                foreach(var pair in parameters)
                {
                    var field=type.GetField(pair.Key,BindingFlags.Public|BindingFlags.Instance);
                    var property=type.GetProperty(pair.Key,BindingFlags.Public|BindingFlags.Instance);
                    var target=field?.FieldType??(property?.CanWrite==true?property.PropertyType:null);
                    if(target==null || pair.Key=="ParentEntity")return null;
                    object value;
                    if(target==typeof(string))value=pair.Value;
                    else if(target.IsEnum)value=Enum.Parse(target,pair.Value,true);
                    else if(target==typeof(int)||target==typeof(float)||target==typeof(double)||target==typeof(bool))value=Convert.ChangeType(pair.Value,target,CultureInfo.InvariantCulture);
                    else return null;
                    if(value is float f && (float.IsNaN(f)||float.IsInfinity(f)) || value is double d && (double.IsNaN(d)||double.IsInfinity(d)))return null;
                    if(field!=null)field.SetValue(part,value);else property.SetValue(part,value);
                }
                return part;
            }
            public bool ValidTemplate(IReadOnlyDictionary<string,string> parameters)
            {try{return parameters!=null && Template(parameters)!=null;}catch{return false;}}
            public bool MatchesTemplate(Part part,IReadOnlyDictionary<string,string> parameters)
            {
                try
                {
                    var expected=Template(parameters);if(expected==null || part?.GetType()!=type)return false;
                    if(!fields.All(f=>Equals(Value(part,f),Value(expected,f))))return false;
                    if(part is MaterialPart material)
                        return material.MaterialTags.SetEquals((material.MaterialTagsRaw??"").Split(',').Select(s=>s.Trim()).Where(s=>s.Length>0));
                    return true;
                }catch{return false;}
            }
            public object Capture(Part part)=>new ScalarState(fields.Select(f=>Value(part,f)).ToArray(),
                part is MaterialPart material?material.MaterialTags.OrderBy(s=>s,StringComparer.Ordinal).ToArray():null);
            public bool Matches(Part part,object state)
            {
                if(part?.GetType()!=type || state is not ScalarState saved)return false;
                return fields.Select(f=>Value(part,f)).SequenceEqual(saved.Values)
                    && (saved.MaterialTags==null || part is MaterialPart material && material.MaterialTags.SetEquals(saved.MaterialTags));
            }
            sealed class ScalarState
            {internal readonly object[] Values;internal readonly string[] MaterialTags;internal ScalarState(object[] values,string[] tags){Values=values;MaterialTags=tags;}}
        }
    }

    /// <summary>One captured, admitted blueprint and its Part-owned policies.
    /// No outputs are created while validating this template.</summary>
    internal sealed class MaterialProcessTemplate
    {
        readonly EntityFactory factory;readonly Blueprint blueprint;readonly string name;readonly bool requireCreationSafe, fixedHarvest, timberFuel;
        readonly Dictionary<string,string> tags,props;readonly Dictionary<string,int> ints;
        readonly Dictionary<string,(string Name,string Text,int Value,int Min,int Max,int Boost)> stats;
        static Dictionary<string,(string,string,int,int,int,int)> StatValues(Blueprint bp)=>bp.Stats.ToDictionary(p=>p.Key,p=>(p.Value.Name,p.Value.sValue,p.Value.Value,p.Value.Min,p.Value.Max,p.Value.Boost));
        static bool Same<K,V>(IDictionary<K,V> a,IDictionary<K,V> b)=>a!=null && b!=null && a.Count==b.Count && a.All(p=>b.TryGetValue(p.Key,out var v)&&EqualityComparer<V>.Default.Equals(p.Value,v));
        readonly Dictionary<string,Dictionary<string,string>> parameters;
        readonly Dictionary<string,(Type type,IMaterialProcessPartPolicy policy)> policies;
        MaterialProcessTemplate(EntityFactory factory,Blueprint blueprint,
            Dictionary<string,(Type,IMaterialProcessPartPolicy)> policies,bool requireCreationSafe,bool fixedHarvest,bool timberFuel)
        {
            this.timberFuel=timberFuel;
            this.requireCreationSafe=requireCreationSafe;
            this.fixedHarvest=fixedHarvest;
            this.factory=factory;this.blueprint=blueprint;name=blueprint.Name;this.policies=policies;
            parameters=blueprint.Parts.ToDictionary(p=>p.Key,p=>new Dictionary<string,string>(p.Value));
            tags=new Dictionary<string,string>(blueprint.Tags);props=new Dictionary<string,string>(blueprint.Props);ints=new Dictionary<string,int>(blueprint.IntProps);stats=StatValues(blueprint);
        }
        internal static MaterialProcessTemplate Capture(EntityFactory factory,string name,bool requireCreationSafe=false)
            => Capture(factory,name,requireCreationSafe,false);

        // Old saves retain the old use text and list of recipes. Neither changes
        // fuel value. Snapshot still pins their actual fields until payment commits.
        internal static MaterialProcessTemplate CaptureTimberFuel(EntityFactory factory)
            => Capture(factory, "SalvagedTimber", false, false, timberFuel: true);

        // A fixed harvest reveals existing mixed stock. Recipe outputs still
        // reject a SiftableStock Part and mixtures with nested packets.
        internal static MaterialProcessTemplate CaptureFixedHarvest(EntityFactory factory,string name)
            => Capture(factory,name,true,true);

        static bool AllowsCreation(EntityFactory factory,string name,Type type,IMaterialProcessPartPolicy policy,
            Dictionary<string,string> values,bool fixedHarvest)
            => policy is IMaterialProcessCreationPartPolicy { AllowsCreation: true }
                || fixedHarvest && type == typeof(SiftableStockPart)
                && values.TryGetValue(nameof(SiftableStockPart.Contents),out var contents)
                && SiftableStockPart.DeclaredDefinition(factory,name,contents)!=null;

        static MaterialProcessTemplate Capture(EntityFactory factory,string name,bool requireCreationSafe,bool fixedHarvest,bool timberFuel=false)
        {
            if(factory?.Blueprints==null || !factory.Blueprints.TryGetValue(name,out var bp) || bp?.Parts==null || bp.Name!=name || bp.Tags==null || bp.Props==null || bp.IntProps==null || bp.Stats==null || bp.Stats.Values.Any(v=>v==null))return null;
            bool dryFuel = name is SeedFramePart.Chaff or HarvestablePart.Kindling;
            if (dryFuel && (!ValidDryFuel(factory, bp) || !requireCreationSafe)) return null;
            var policies=new Dictionary<string,(Type,IMaterialProcessPartPolicy)>();
            foreach(var row in bp.Parts)
            {
                if(row.Value==null || !factory.TryGetRegisteredPartType(row.Key,out var type))return null;
                // The ward-oil inputs use legacy packaged reagents; no ordinary reagent or torch-fuel action is created as a process output.
                if (type == typeof(ReagentPart) && (row.Key != "Reagent"
                    || !dryFuel && (requireCreationSafe || name is not (MaterialProcessInputPart.WardOilSource or "FireMoss")))) return null;
                if (type == typeof(TorchRefuelPart) && (requireCreationSafe || name != MaterialProcessInputPart.WardOilSource || row.Key != "TorchRefuel")) return null;
                // Only the known stand's ordinary cultivated-bed seed is admitted as an output.
                if(type==typeof(SeedPart) && (!requireCreationSafe || name!="KnotflaxSeed" || row.Value.Count!=2
                    || !row.Value.TryGetValue("CropBlueprint",out string crop) || crop!="KnotflaxCrop"
                    || !row.Value.TryGetValue("RequireCultivatedSoil",out string requiresSoil)
                    || !bool.TryParse(requiresSoil,out bool required) || !required
                    || !factory.Blueprints.TryGetValue(crop,out var plant) || !plant.Parts.ContainsKey("Crop")))return null;
                var policy=MaterialProcessPayloadPolicies.Get(type);
                if(policy==null || !policy.ValidTemplate(row.Value)
                    || requireCreationSafe && !AllowsCreation(factory,name,type,policy,row.Value,fixedHarvest))return null;
                policies.Add(row.Key,(type,policy));
            }
            return new MaterialProcessTemplate(factory,bp,policies,requireCreationSafe,fixedHarvest,timberFuel);
        }
        static bool ValidDryFuel(EntityFactory factory, Blueprint blueprint)
        {
            var parts = blueprint.Parts;
            return MaterialProcessRegistry.Portable(factory, blueprint.Name) && blueprint.Stats.Count == 0
                && blueprint.Props.Count == 0 && blueprint.IntProps.Count == 0
                && blueprint.Tags.Count == 1 && blueprint.Tags.TryGetValue("Item", out var itemTag) && itemTag == ""
                && parts.Count == 5 && parts.ContainsKey("Render") && parts.ContainsKey("Examinable")
                && parts.TryGetValue("Stacker", out var stack) && stack?.Count == 0
                && parts.TryGetValue("Physics", out var physics) && physics?.Count == 2
                && physics.TryGetValue("Weight", out var weight) && weight == "1"
                && factory.TryGetRegisteredPartType("Reagent", out var type) && type == typeof(ReagentPart)
                && parts.TryGetValue("Reagent", out var reagent) && reagent?.Count == 1
                && reagent.TryGetValue("PropertiesRaw", out var raw) && raw == SeedFramePart.ChaffFuel;
        }
        internal bool Current()
        {
            if(factory.Blueprints==null || !factory.Blueprints.TryGetValue(name,out var now) || now!=blueprint || now.Name!=name || now.Parts?.Count!=parameters.Count
                || !Same(now.Tags,tags) || !Same(now.Props,props) || !Same(now.IntProps,ints) || now.Stats==null || now.Stats.Values.Any(v=>v==null) || !Same(StatValues(now),stats))return false;
            foreach(var row in parameters)
                if(!now.Parts.TryGetValue(row.Key,out var p) || p==null || p.Count!=row.Value.Count || !row.Value.All(k=>p.TryGetValue(k.Key,out var v)&&v==k.Value)
                    || !factory.TryGetRegisteredPartType(row.Key,out var type) || type!=policies[row.Key].type
                    || MaterialProcessPayloadPolicies.Get(type)!=policies[row.Key].policy
                    || requireCreationSafe && !AllowsCreation(factory,name,type,policies[row.Key].policy,p,fixedHarvest))return false;
            return true;
        }
        internal bool Matches(Entity owner,bool allowInstances=false,bool allowClayStamp=false)
            => Matches(owner, allowInstances, allowClayStamp, null);

        // A diagnostic only. An actual payment snapshot must match every Part.
        internal bool WouldMatchWithoutCraftingMark(Entity owner)
        {
            var mark = owner?.GetPart<CraftingMarkPart>();
            return mark?.GetType() == typeof(CraftingMarkPart) && CraftingMarkPart.IsMarkable(owner)
                && owner.Parts.Count(part => part is CraftingMarkPart) == 1
                && Matches(owner, true, false, mark);
        }

        // Read-only diagnosis. Never forgive wetness in a payment snapshot.
        internal bool WouldMatchAfterDrying(Entity owner)
        {
            var effects = owner?.GetPart<StatusEffectsPart>();
            return effects?.GetType() == typeof(StatusEffectsPart) && effects.ParentEntity == owner
                && owner.Parts.Count(p => p is StatusEffectsPart) == 1 && effects.EffectCount == 1
                && effects.GetEffect<WetEffect>() is WetEffect wet && wet.GetType() == typeof(WetEffect)
                && wet.Owner == owner && (wet.Duration == Effect.DURATION_INDEFINITE || wet.Duration > 0)
                && wet.Moisture > 0 && wet.Moisture <= 1 && Matches(owner, true, false, null, effects);
        }

        // The harvest owns a newly applied wet effect independently. Validate
        // every other authored field and Part against its original template.
        internal bool MatchesPreparedWetStock(Entity owner, StatusEffectsPart prepared)
            => prepared?.ParentEntity == owner && owner?.GetPart<StatusEffectsPart>() == prepared
                && Matches(owner, false, false, null, prepared);

        private bool Matches(Entity owner, bool allowInstances, bool allowClayStamp, CraftingMarkPart ignoredMark,
            StatusEffectsPart preparedWet = null)
        {
            if(!Current() || owner?.BlueprintName!=name || owner.Parts.Count<parameters.Count
                || owner.Parts.Any(p=>p==null||p.ParentEntity!=owner) || owner.GetPart<PhysicsPart>()?.Weight<0
                || !Same(owner.Properties,props) || !Same(owner.IntProperties,ints) || owner.Statistics==null || owner.Statistics.Count!=stats.Count)return false;
            foreach(var row in stats)
            {
                var expected=row.Value;
                if(!owner.Statistics.TryGetValue(row.Key,out var stat) || stat==null || stat.Owner!=owner || stat.Name!=expected.Name || stat.sValue!=expected.Text
                    || stat.BaseValue!=expected.Value || stat.Min!=expected.Min || stat.Max!=expected.Max || stat.Boost!=expected.Boost || stat.Bonus!=0 || stat.Penalty!=0)return false;
            }
            var expectedTags=new Dictionary<string,string>(tags);
            foreach(var material in owner.Parts.OfType<MaterialPart>())foreach(var tag in material.MaterialTags)expectedTags[tag]="";
            if(!Same(owner.Tags,expectedTags))return false;
            foreach(var extra in owner.Parts.Where(p=>!parameters.ContainsKey(p.Name) && !MaterialProcessPayloadPolicies.IsInertTracking(p)))
            {
                if (ReferenceEquals(extra, ignoredMark) || ReferenceEquals(extra, preparedWet)) continue;
                if(allowClayStamp && ConnectedClayProvenance.CompatibleStamp(owner,extra))continue;
                if(!allowInstances || MaterialProcessPayloadPolicies.Get(extra.GetType()) is not IMaterialProcessInstancePartPolicy policy || !policy.AllowsInstance(extra))return false;
            }
            foreach(var row in parameters)
            {
                var parts=owner.Parts.Where(p=>p.Name==row.Key).ToArray();var expected=policies[row.Key];
                if(parts.Length!=1 || parts[0].GetType()!=expected.type)return false;
                if(timberFuel && (expected.type==typeof(ExaminablePart) || expected.type==typeof(PreparationRecipePart)))continue;
                if(!expected.policy.MatchesTemplate(parts[0],row.Value))return false;
            }
            return true;
        }
        internal MaterialProcessItemState Snapshot(Entity owner,bool allowInstances=false,bool allowClayStamp=false)
            => Matches(owner,allowInstances,allowClayStamp)?new MaterialProcessItemState(owner,this,allowInstances,allowClayStamp):null;
    }
    internal sealed class MaterialProcessItemState
    {
        internal readonly Entity Owner;
        readonly MaterialProcessTemplate template;
        readonly bool allowInstances, allowClayStamp;
        readonly string id;
        readonly Part[] parts, payloadParts;
        readonly object[] values;readonly IMaterialProcessPartPolicy[] policies;readonly Dictionary<string,string> tags;
        readonly ConnectedClayProvenance.Snapshot clay;
        internal MaterialProcessItemState(Entity owner,MaterialProcessTemplate template,bool allowInstances,bool allowClayStamp)
        {
            Owner=owner;this.template=template;this.allowInstances=allowInstances;this.allowClayStamp=allowClayStamp;
            id=owner.ID;parts=owner.Parts.ToArray();tags=new Dictionary<string,string>(owner.Tags);
            payloadParts=allowClayStamp?parts.Where(p=>p is not ConnectedClayOriginPart).ToArray():parts;
            clay=new ConnectedClayProvenance.Snapshot(owner);
            policies=payloadParts.Select(p=>MaterialProcessPayloadPolicies.Get(p.GetType())).ToArray();
            values=payloadParts.Select((p,i)=>policies[i].Capture(p)).ToArray();
        }
        internal bool Matches()=>MatchesAfterPayment(0);
        internal bool MatchesAfterPayment(int spent)=>Owner.ID==id && Owner.Parts.SequenceEqual(parts) && template.Matches(Owner,allowInstances,allowClayStamp)
            && Owner.Tags.Count==tags.Count && tags.All(p=>Owner.Tags.TryGetValue(p.Key,out var v)&&v==p.Value)
            && (!allowClayStamp || !clay.Changed(Owner,spent))
            && payloadParts.Select((p,i)=>MaterialProcessPayloadPolicies.Get(p.GetType())==policies[i] && policies[i].Matches(p,values[i])).All(v=>v);
    }
}
