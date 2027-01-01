using System;
using System.Collections.Generic;
using System.Reflection;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// The core game object. Every item, creature, wall, and effect is an Entity.
    /// Mirrors Qud's GameObject: a bag of Parts with Stats and Tags.
    /// Entities have no behavior of their own — all behavior comes from Parts.
    /// </summary>
    public class Entity
    {
        public string ID;
        public string BlueprintName;
        internal CavesOfOoo.Data.EntityFactory ContentFactory { get; set; }

        /// <summary>
        /// All parts attached to this entity.
        /// </summary>
        public List<Part> Parts = new List<Part>();

        /// <summary>
        /// Named statistics (HP, Strength, Speed, etc.)
        /// </summary>
        public Dictionary<string, Stat> Statistics = new Dictionary<string, Stat>();

        /// <summary>
        /// String key-value tags for metadata (Tier, Faction, etc.)
        /// </summary>
        public Dictionary<string, string> Tags = new Dictionary<string, string>();

        /// <summary>
        /// String properties copied from blueprint.
        /// </summary>
        public Dictionary<string, string> Properties = new Dictionary<string, string>();

        /// <summary>
        /// Integer properties copied from blueprint.
        /// </summary>
        public Dictionary<string, int> IntProperties = new Dictionary<string, int>();

        // Derived location; save files still serialize one canonical cell reference.
        internal Zone SpatialZone;

        // --- Part Management ---

        public void AddPart(Part part)
        {
            if(part is SpatialFootprintPart && HasPart<SpatialFootprintPart>())
                throw new InvalidOperationException("An entity has exactly one physical footprint.");
            part.ParentEntity = this;
            Parts.Add(part);
            if(part is SpatialFootprintPart && SpatialZone != null && !SpatialZone.RefreshFootprint(this))
            {
                Parts.Remove(part); part.ParentEntity=null;
                throw new InvalidOperationException("The complete footprint cannot be placed here.");
            }
            SpatialZone?.NotifyEntityPartsChanged(this);
            part.Initialize();
        }

        public bool RemovePart(Part part)
        {
            int index=Parts.IndexOf(part);
            if(index<0) return false;
            Parts.RemoveAt(index);
            if(part is SpatialFootprintPart && SpatialZone != null && !SpatialZone.RefreshFootprint(this))
            {Parts.Insert(index,part);return false;}
            SpatialZone?.NotifyEntityPartsChanged(this);
            part.Remove();
            part.ParentEntity = null;
            return true;
        }

        // A visible step can make thousands of these short searches.
        // Let Mono specialize them at the call site. Keep the live list
        // and first-match semantics, including derived and replaced parts.
#if ENABLE_MONO && !ENABLE_IL2CPP
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
#endif
        public T GetPart<T>() where T : Part
        {
            for (int i = 0; i < Parts.Count; i++)
            {
                if (Parts[i] is T typed)
                    return typed;
            }
            return null;
        }

        public Part GetPart(string name)
        {
            for (int i = 0; i < Parts.Count; i++)
            {
                if (Parts[i].Name == name)
                    return Parts[i];
            }
            return null;
        }

        public bool HasPart<T>() where T : Part
        {
            return GetPart<T>() != null;
        }

        public bool HasPart(string name)
        {
            return GetPart(name) != null;
        }

        // --- Stat Access ---

        public Stat GetStat(string name)
        {
            Statistics.TryGetValue(name, out Stat stat);
            return stat;
        }

        public int GetStatValue(string name, int defaultValue = 0)
        {
            if (Statistics.TryGetValue(name, out Stat stat))
                return stat.Value;
            return defaultValue;
        }

        public void SetStatValue(string name, int value)
        {
            if (Statistics.TryGetValue(name, out Stat stat))
            {
                int oldValue = stat.Value;
                stat.Value = value;
                int newValue = stat.Value;

                if (newValue != oldValue)
                {
                    var statChanged = GameEvent.New("StatChanged");
                    statChanged.SetParameter("Stat", name);
                    statChanged.SetParameter("OldValue", oldValue);
                    statChanged.SetParameter("NewValue", newValue);
                    FireEventAndRelease(statChanged);
                }
            }
        }

        // --- MP Economy ---

        /// <summary>
        /// Qud-style check: entities can only gain mutation points if they have an MP stat.
        /// </summary>
        public bool CanGainMP()
        {
            return Statistics.ContainsKey("MP");
        }

        /// <summary>
        /// Gain mutation points by increasing MP.BaseValue and firing GainedMP.
        /// </summary>
        public bool GainMP(int amount)
        {
            if (Statistics.TryGetValue("MP", out Stat stat))
            {
                stat.BaseValue += amount;
                FireEventAndRelease(GameEvent.New("GainedMP", "Amount", amount));
                return true;
            }

            return false;
        }

        /// <summary>
        /// Spend mutation points by increasing MP.Penalty and firing UsedMP with context.
        /// </summary>
        public bool UseMP(int amount, string context = "default")
        {
            if (Statistics.TryGetValue("MP", out Stat stat))
            {
                stat.Penalty += amount;
                var usedMP = GameEvent.New("UsedMP");
                usedMP.SetParameter("Amount", amount);
                usedMP.SetParameter("Context", context ?? "default");
                FireEventAndRelease(usedMP);
                return true;
            }

            return false;
        }

        // --- Tag Access ---

        public string GetTag(string name, string defaultValue = null)
        {
            if (Tags.TryGetValue(name, out string value))
                return value;
            return defaultValue;
        }

        public bool HasTag(string name)
        {
            return Tags.ContainsKey(name);
        }

        public void SetTag(string name, string value = "")
        {
            Tags[name] = value;
        }

        // --- Property Access ---

        public string GetProperty(string name, string defaultValue = null)
        {
            if (Properties.TryGetValue(name, out string value))
                return value;
            return defaultValue;
        }

        public int GetIntProperty(string name, int defaultValue = 0)
        {
            if (IntProperties.TryGetValue(name, out int value))
                return value;
            return defaultValue;
        }

        public void SetIntProperty(string name, int value, bool removeIfZero = false)
        {
            int oldValue = GetIntProperty(name, 0);

            if (removeIfZero && value == 0)
            {
                IntProperties.Remove(name);
            }
            else
            {
                IntProperties[name] = value;
            }

            int newValue = GetIntProperty(name, 0);
            if (newValue != oldValue)
            {
                var changed = GameEvent.New("IntPropertyChanged");
                changed.SetParameter("Name", name);
                changed.SetParameter("OldValue", oldValue);
                changed.SetParameter("NewValue", newValue);
                FireEventAndRelease(changed);
            }
        }

        public int ModIntProperty(string name, int delta, bool removeIfZero = false)
        {
            int value = GetIntProperty(name, 0) + delta;
            SetIntProperty(name, value, removeIfZero);
            return value;
        }

        public void RemoveIntProperty(string name)
        {
            int oldValue = GetIntProperty(name, 0);
            if (IntProperties.Remove(name))
            {
                var changed = GameEvent.New("IntPropertyChanged");
                changed.SetParameter("Name", name);
                changed.SetParameter("OldValue", oldValue);
                changed.SetParameter("NewValue", 0);
                FireEventAndRelease(changed);
            }
        }

        // --- Event System ---

        /// <summary>
        /// Fire an event on this entity. All parts get a chance to handle it.
        /// Returns true if no part stopped propagation (event was not "consumed").
        /// Returns false if a part returned false from HandleEvent (event was consumed).
        /// </summary>
        public bool FireEvent(GameEvent e)
        {
            for (int i = 0; i < Parts.Count; i++)
            {
                var part = Parts[i];
                if (!part.HandleEvent(e))
                    return false;
                if (e.Handled)
                    return false;

                // A handler may mutate the Parts list mid-dispatch — the
                // shipped case is a first ApplyEffect lazily creating
                // StatusEffectsPart, whose Initialize front-inserts it at
                // Parts[0]. That shifts every index up by one, so the
                // naive walk RE-VISITS the part it just ran (audit F18:
                // double-applied ApplyHeat doses). The mirror case is a
                // part removing itself, which slides its successor into
                // the current slot and SKIPS it. Re-anchor on the part we
                // just ran; if it is gone, the next unvisited part now
                // occupies our slot. IndexOf only runs on the rare
                // mutation path — the steady state stays allocation-free.
                if (i >= Parts.Count || !ReferenceEquals(Parts[i], part))
                {
                    int at = Parts.IndexOf(part);
                    i = at >= 0 ? at : i - 1;
                }
            }
            return true;
        }

        /// <summary>
        /// Fire an event and immediately release it to the pool.
        /// Only use when the caller does NOT read event parameters after firing.
        /// </summary>
        public bool FireEventAndRelease(GameEvent e)
        {
            bool result = FireEvent(e);
            e.Release();
            return result;
        }

        /// <summary>
        /// Fire an event by ID with no parameters.
        /// </summary>
        public bool FireEvent(string eventID)
        {
            return FireEventAndRelease(GameEvent.New(eventID));
        }

        // --- Status Effects ---

        /// <summary>
        /// THE application door for status effects (status study step 3,
        /// Docs/STATUS-EFFECTS-STUDY-2026-08.md §6 Option 2). Every
        /// production caller comes through here, so the scenery gate is
        /// an INVARIANT rather than a convention:
        /// <list type="bullet">
        /// <item>Creature target → passes through unchanged.</item>
        /// <item>Non-creature target + an effect the
        /// <see cref="ObjectStatusMatrix"/> has a row for → the matrix
        /// verdict; WrongMaterial is refused (and diag'd as
        /// <c>effect/ObjectEffectRefused</c>) — a stone wall cannot be set
        /// ablaze through this door.</item>
        /// <item>Non-creature target + an effect with NO matrix row →
        /// passes through, exactly as before this door existed. Twenty of
        /// the shipped effect types are creature/item statuses (Broken on
        /// equipment, Recruited on followers, gas statuses on statted
        /// props) that legitimately land on non-creatures; failing closed
        /// here would silently kill every one of them.</item>
        /// </list>
        /// The bypass — <c>StatusEffectsPart.ApplyEffect</c> called
        /// directly — is pinned to zero production users by
        /// <c>StatusApplicationFacadeTests.NoProductionCode_BypassesTheFacade</c>.
        /// Auto-creates StatusEffectsPart if needed.
        /// </summary>
        public bool ApplyEffect(Effect effect, Entity source = null, Zone zone = null)
        {
            SpellFxCapture.Target(zone, this);
            if (!ObjectStatusMatrix.PassesTheDoor(effect, this, source))
            {
                SpellFxCapture.RecordEffect(zone, this, effect?.GetType().Name, applied: false);
                return false;
            }
            bool applied = EnsureStatusEffectsPart().ApplyEffect(effect, source, zone);
            SpellFxCapture.RecordEffect(zone, this, effect?.GetType().Name, applied);
            return applied;
        }

        // Inventory care keeps the same material/immunity facade while recording
        // the intrinsic effect mutation before independent lifecycle observers.
        internal bool ApplyEffectWithReceipt(Effect effect, Entity source, Zone zone, Action beforeChange, Action afterChange,
            Action<Action> afterCommit = null)
        {
            SpellFxCapture.Target(zone, this);
            if (!ObjectStatusMatrix.PassesTheDoor(effect, this, source))
            {
                SpellFxCapture.RecordEffect(zone, this, effect?.GetType().Name, applied: false);
                return false;
            }
            bool applied = EnsureStatusEffectsPart().ApplyEffectWithReceipt(effect, source, zone, beforeChange, afterChange, afterCommit);
            SpellFxCapture.RecordEffect(zone, this, effect?.GetType().Name, applied);
            return applied;
        }

        /// <summary>
        /// Force-apply a status effect, bypassing standard CanApply checks.
        /// "Force" skips the effect's own CanBeAppliedTo — it does NOT skip
        /// the material door: the matrix answers a different question
        /// (can this material carry this status at all?), and forcing fire
        /// onto a stone wall is still fire onto a stone wall.
        /// </summary>
        public bool ForceApplyEffect(Effect effect, Entity source = null, Zone zone = null)
        {
            SpellFxCapture.Target(zone, this);
            if (!ObjectStatusMatrix.PassesTheDoor(effect, this, source))
            {
                SpellFxCapture.RecordEffect(zone, this, effect?.GetType().Name, applied: false);
                return false;
            }
            bool applied = EnsureStatusEffectsPart().ForceApplyEffect(effect, source, zone);
            SpellFxCapture.RecordEffect(zone, this, effect?.GetType().Name, applied);
            return applied;
        }

        public bool HasEffect<T>() where T : Effect
        {
            return GetPart<StatusEffectsPart>()?.HasEffect<T>() ?? false;
        }

        public T GetEffect<T>() where T : Effect
        {
            return GetPart<StatusEffectsPart>()?.GetEffect<T>();
        }

        public bool RemoveEffect<T>() where T : Effect
        {
            return GetPart<StatusEffectsPart>()?.RemoveEffect<T>() ?? false;
        }

        public bool RemoveEffect(Type effectType)
        {
            return GetPart<StatusEffectsPart>()?.RemoveEffect(effectType) ?? false;
        }

        public bool RemoveEffect(Predicate<Effect> filter)
        {
            return GetPart<StatusEffectsPart>()?.RemoveEffect(filter) ?? false;
        }

        private StatusEffectsPart EnsureStatusEffectsPart()
        {
            var sep = GetPart<StatusEffectsPart>();
            if (sep != null)
                return sep;

            sep = new StatusEffectsPart();
            AddPart(sep);
            return sep;
        }

        // --- Cloning ---

        /// <summary>
        /// Create a structural clone of this entity suitable for stack splitting.
        /// Copies tags, properties, stats, and parts (public fields on derived types).
        /// </summary>
        public Entity CloneForStack()
        {
            if (CommercialLotPart.Held(this))
                throw new InvalidOperationException("A reserved delivery cannot be copied.");
            if (MaterialProcessService.IsProtected(this) || !MaterialProcessPayloadPolicies.CanSplitProcessingInput(this) || !CuttingToolPart.CanSplitInstance(this))
                throw new InvalidOperationException("This processing instance cannot be cloned without losing its behavior.");
            var torch = GetPart<TorchLightPart>();
            if (torch != null && !torch.CanSplitSafely())
                throw new InvalidOperationException("Cannot clone a torch with unsupported effect state.");
            // A split unit is independently selectable, including during Part.Initialize.
            var clone = new Entity { ID = Guid.NewGuid().ToString("N") };
            clone.BlueprintName = BlueprintName;
            clone.ContentFactory = ContentFactory;

            foreach (var kvp in Tags)
                clone.Tags[kvp.Key] = kvp.Value;
            foreach (var kvp in Properties)
                clone.Properties[kvp.Key] = kvp.Value;
            foreach (var kvp in IntProperties)
                clone.IntProperties[kvp.Key] = kvp.Value;
            foreach (var kvp in Statistics)
            {
                clone.Statistics[kvp.Key] = new Stat(kvp.Value) { Owner = clone };
            }

            foreach (var part in Parts)
            {
                var type = part.GetType();
                var newPart = (Part)Activator.CreateInstance(type);
                foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (field.DeclaringType == typeof(Part)) continue;
                    field.SetValue(newPart, field.GetValue(part));
                }
                if (newPart is ConnectedClayOriginPart origin)
                {
                    // A structural copy owns no original units. The split can transfer them.
                    origin.OwnerID = clone.ID;
                    origin.Units = 0;
                }
                clone.AddPart(newPart);
            }

            torch?.CopySplitEffectsTo(clone);

            // Clear context references — clone starts fresh
            var clonePhysics = clone.GetPart<PhysicsPart>();
            if (clonePhysics != null)
            {
                clonePhysics.InInventory = null;
                clonePhysics.Equipped = null;
            }
            // A new loose unit never owns the source unit's applied contribution.
            var cloneEquippable = clone.GetPart<EquippablePart>();
            if (cloneEquippable != null)
            {
                cloneEquippable.AppliedEquipBonuses = "";
                cloneEquippable.AppliedEquipSkillBonuses = "";
            }

            return clone;
        }

        // --- Display ---

        /// <summary>
        /// Get the display name of this entity from its Render-equivalent part or blueprint name.
        /// Includes stack count if stacked (e.g. "torch (x5)").
        /// </summary>
        public string GetDisplayName() => GetDisplayName(includeStackCount: true);

        internal string GetDisplayName(bool includeStackCount)
        {
            var render = GetPart("Render");
            string name;
            if (render is RenderPart rp && !string.IsNullOrEmpty(rp.DisplayName))
            {
                name = rp.DisplayName;
                if (HasTag("DramaNpcId") && GetPart<HouseDramaPart>() is HouseDramaPart member && member.ParentEntity == this)
                    name = member.DisplayName(name);
                if (name == "grimoire copy" && GrimoirePart.IsBlankCopy(this))
                    name = "blank grimoire copy";
                if (BlueprintName == "SealedLibraryDoor" && name == "sealed archive door"
                    && GetPart<SealedLibraryBarrierPart>() is { IsClosed: false })
                    name = "open archive door";
                if (BlueprintName == "WaterPuddle" && name == "puddle of water" && FishPond.IsVillageLakeWater(this))
                    name = "lake water";
                if (BlueprintName == "WaterPuddle" && name == "puddle of water" &&
                    BeatingOasis.Holds(this,SpatialZone?.GetEntityCell(this)))
                    name = GetPart<LiquidPoolPart>().Volume>0 ? "oasis water" : "spent oasis shallows";
                if (rp.ParentEntity == this && GetPart<KitchenBatchPart>() is KitchenBatchPart batch && batch.ParentEntity == this)
                    name = batch.ResolveDisplayName(name);
            }
            else
                name = BlueprintName ?? ID ?? "unknown";

            // A flint striker shows its strikes wherever it is named (pack list, menus, messages).
            if (BlueprintName == FlintStrikerPart.Blueprint && GetPart<FlintStrikerPart>() is FlintStrikerPart striker && striker.ParentEntity == this) name += " [" + striker.Strikes + "]";

            var stacker = GetPart<StackerPart>();
            if (includeStackCount && stacker != null && stacker.StackCount > 1)
                name += $" (x{stacker.StackCount})";

            return name;
        }

        public override string ToString()
        {
            return $"Entity({GetDisplayName()})";
        }
    }
}
