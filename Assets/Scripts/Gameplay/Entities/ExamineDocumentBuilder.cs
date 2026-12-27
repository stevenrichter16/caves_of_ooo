using System;
using System.Collections.Generic;
using System.Globalization;

namespace CavesOfOoo.Core
{
    /// <summary>Truthful explicit-read snapshots. Uses the same live description providers as
    /// ordinary Examine; does not infer composition, simulate actions, or reveal unseen owners.</summary>
    public static class ExamineDocumentBuilder
    {
        /// <summary>Only a current visible occupied cell may identify its subject. Footprint cells
        /// are supported; they need not be the subject's anchor cell.</summary>
        public static AnnouncementDocument BuildWorld(Entity target,Zone zone,Cell cell,Entity viewer=null)
        {
            if(!VisibleOwner(target,zone,cell) || !SameFloor(viewer,zone,cell))return null;
            var examinable=target.GetPart<ExaminablePart>();
            var document=Build(target,zone,cell,viewer);
            return VisibleOwner(target,zone,cell)&&SameFloor(viewer,zone,cell)&&ReferenceEquals(examinable,target.GetPart<ExaminablePart>())?document:null;
        }

        /// <summary>Requires the actual carried/equipped subject and its current owning viewer.
        /// A bare entity reference is not permission to inspect somebody else's inventory.</summary>
        public static AnnouncementDocument BuildInventory(Entity target,Entity viewer=null)
        {
            if(!Owned(target,viewer))return null;
            var examinable=target.GetPart<ExaminablePart>();
            var document=Build(target,null,null,viewer);
            return Owned(target,viewer)&&ReferenceEquals(examinable,target.GetPart<ExaminablePart>())?document:null;
        }

        /// <summary>Metadata for an already captured carried/equipped inspection. Does not
        /// invoke description, state or enhancement providers a second time.</summary>
        public static AnnouncementDocument BuildInventorySnapshot(Entity target, Entity viewer,
            IEnumerable<AnnouncementSection> sections)
        {
            if (!Owned(target, viewer)) return null;
            var examinable = target.GetPart<ExaminablePart>();
            var facts = new List<AnnouncementFact>();
            AddFacts(target, facts);
            var render = target.GetPart<RenderPart>();
            var display = sections == null ? new List<AnnouncementSection>() : new List<AnnouncementSection>(sections);
            if (!display.Exists(section => section?.Heading == RepairExamine.Heading)
                && RepairExamine.Section(target, viewer) is AnnouncementSection repair) display.Insert(0, repair);
            var document = new AnnouncementDocument(StorageLabels.MarkedName(target), "EXAMINE", display, facts,
                target.BlueprintName, string.IsNullOrEmpty(render.RenderString) ? (char?)null : render.RenderString[0],
                render.ColorString, target, null, null, viewer);
            return Owned(target, viewer) && ReferenceEquals(examinable, target.GetPart<ExaminablePart>()) ? document : null;
        }

        /// <summary>Open-time authority for a current subject portrait. Rechecks only physical
        /// ownership and the captured visible cell/viewer; never calls description providers or
        /// refreshes the document's prose. An unrelated replacement owner or zone grants no access.</summary>
        public static bool IsCurrentSubject(AnnouncementDocument document)
        {
            if(document?.Subject==null)return false;
            if(document.SubjectZone==null)
                return document.SubjectCell==null&&Owned(document.Subject,document.SubjectViewer);
            if(document.SubjectViewer!=null&&!PresentViewer(document.SubjectViewer,document.SubjectZone))return false;
            return VisibleOwner(document.Subject,document.SubjectZone,document.SubjectCell)
                && SameFloor(document.SubjectViewer,document.SubjectZone,document.SubjectCell);
        }

        static bool SameFloor(Entity viewer,Zone zone,Cell cell)
            => viewer==null || zone.UpperLayout==null || zone.GetEntityCell(viewer)?.Level==cell.Level;

        static bool PresentViewer(Entity viewer,Zone zone)
        {
            if(viewer==null||zone==null)return false;
            var cell=zone.GetEntityCell(viewer);var physical=viewer.GetPart<PhysicsPart>();
            return viewer.SpatialZone==zone&&cell?.ParentZone==zone
                &&zone.GetCell(cell.X,cell.Y,cell.Level)==cell&&cell.Objects.Contains(viewer)
                &&physical?.ParentEntity==viewer&&physical.InInventory==null&&physical.Equipped==null;
        }

        static bool VisibleOwner(Entity target,Zone zone,Cell cell)
        {
            if(target==null||zone==null||cell==null||string.IsNullOrEmpty(target.ID)
                ||cell.ParentZone!=zone||zone.GetCell(cell.X,cell.Y,cell.Level)!=cell||!cell.Explored||!cell.IsVisible
                ||target.SpatialZone!=zone||!cell.Occupants.Contains(target))return false;
            var anchor=zone.GetEntityCell(target);var render=target.GetPart<RenderPart>();var physical=target.GetPart<PhysicsPart>();
            return anchor?.ParentZone==zone&&anchor.Level==cell.Level&&zone.GetCell(anchor.X,anchor.Y,anchor.Level)==anchor&&anchor.Objects.Contains(target)
                &&render?.ParentEntity==target&&render.Visible&&physical?.ParentEntity==target
                &&physical.InInventory==null&&physical.Equipped==null
                &&target.GetPart<ExaminablePart>()?.ParentEntity==target&&ValidStack(target);
        }

        static bool Owned(Entity target,Entity viewer)
        {
            if(target==null||viewer==null||target.SpatialZone!=null||!ValidStack(target))return false;
            var inventory=viewer.GetPart<InventoryPart>();var physical=target.GetPart<PhysicsPart>();var render=target.GetPart<RenderPart>();
            if(inventory?.ParentEntity!=viewer||physical?.ParentEntity!=target||render?.ParentEntity!=target||!render.Visible)return false;
            var examinable=target.GetPart<ExaminablePart>();
            if(examinable!=null&&examinable.ParentEntity!=target)return false;
            if(physical.InInventory==viewer&&physical.Equipped==null)return inventory.Objects.Contains(target);
            return physical.Equipped==viewer&&physical.InInventory==null&&inventory.EquippedItems.ContainsValue(target);
        }

        static bool ValidStack(Entity target)
        {var stack=target.GetPart<StackerPart>();return stack==null||(stack.ParentEntity==target&&stack.StackCount>0);}

        static AnnouncementDocument Build(Entity owner,Zone zone,Cell cell,Entity viewer)
        {
            var sections=new List<AnnouncementSection>();var facts=new List<AnnouncementFact>();
            bool inWorld=zone!=null&&cell!=null;
            string warning=inWorld?LocalGatheringClaims.WarningFor(viewer,owner,zone):null;
            Add(sections,"Attention",warning,AnnouncementTone.Warning);
            Add(sections,ExaminablePart.RepairInstructionsHeading,owner.GetPart<ExaminablePart>()?.RepairInstructions);
            var repair = RepairExamine.Section(owner, viewer, zone);
            if (repair != null) sections.Add(repair);

            if (CellStatusReadout.TryFireLines(owner, out var fireFuel, out var fireTurns))
            {
                var danger = new List<string>();
                Add(danger,CombatIntentReadout.ActorLine(owner,zone));
                if(inWorld)Add(danger,CombatIntentReadout.ThreatLine(zone,cell));
                Add(sections,"Attention",string.Join("\n",danger),AnnouncementTone.Warning);
                Add(sections,"Fire",fireFuel+"\n"+fireTurns);
                return Complete(owner,zone,cell,viewer,sections,facts);
            }

            // Public commitments, current effects and visible ground must precede long flavor.
            var state=new List<string>();
            Add(state,CombatIntentReadout.ActorLine(owner,zone) ?? ActivityReadout.Line(owner,zone));
            if(inWorld)Add(state,CombatIntentReadout.ThreatLine(zone,cell));
            var effects=owner.GetPart<StatusEffectsPart>()?.GetAllEffects();
            if(effects!=null)for(int i=0;i<effects.Count;i++)
                if(effects[i]!=null&&effects[i].Owner==owner&&effects[i].Duration!=0)Add(state,EffectDescriber.Describe(effects[i]));
            if (inWorld)
            {
                Add(state, CellStatusReadout.PoisonGasLine(zone, cell));
                Add(state, CellStatusReadout.GroundLine(zone, cell, includeFishActivity: true, includePoisonGas: false));
            }
            // Keep the current coverage result in view and the individual approaches in Details.
            var site = inWorld ? owner.GetPart<FieldSitePart>() : null;
            string approachDetails = null;
            if (site != null)
            {
                var context = new DescribeContext { Owner = owner, Zone = zone, Cell = cell, Viewer = viewer, Full = true };
                Add(state, site.DescribeCoverage(context, out approachDetails));
            }
            bool fieldRig = FieldWorkRigRules.Payload(owner);
            StateReader.Collect(owner,true,zone,cell,viewer,state,
                part => !ReferenceEquals(part, site)
                    && (!(part is RepairablePart) || !fieldRig && repair == null)
                    && (!(part is PlaceSiteObjectPart) || repair == null));
            if(inWorld)
            {
                Add(state,owner.GetPart<CampfirePart>()?.DescribeFiniteCooking(zone,cell));
                Add(state,owner.GetPart<CropPart>()?.DescribeGrowth(zone,cell));
                Add(state,CinderholdLoadingVerge.Notice(owner,zone));
            }
            Add(sections,"Current state",string.Join("\n",state));
            bool hasGuide = UseGuides.AppendSections(owner,zone,cell,viewer,sections,hasRepairBill: repair != null);
            if (!string.IsNullOrWhiteSpace(approachDetails))
                sections.Add(new AnnouncementSection("Guard coverage", approachDetails, detailsOnly: true));
            if (inWorld && owner.GetPart<FieldPickupPlanPart>() is { } pickup
                && pickup.DescribeSurveyDetails(new DescribeContext { Owner = owner, Zone = zone, Cell = cell, Viewer = viewer, Full = true }) is string access)
                sections.Add(new AnnouncementSection("Pickup access", access, detailsOnly: true));

            // A loose material keeps its authored clues. Carried guidance checks
            // consumable ownership and can replace the first read with real uses.
            MaterialUseDescription.TryRead(viewer, owner, null, out var materialUses, out var materialOverview);
            if (materialOverview != null)
                Add(sections, "Field uses", materialOverview);
            var examine=owner.GetPart<ExaminablePart>();
            string flavor=examine?.GetDescriptionText();
            if (!string.IsNullOrWhiteSpace(flavor))
            {
                // Some old descriptions are the only source for a use or clue. Defer only
                // reviewed flavor, or fixture descriptions whose operation has its own guide.
                bool hasFixtureGuide = hasGuide
                    && (fieldRig || owner.HasPart<PackableFixturePart>() || owner.HasPart<DirectLiquidPumpPart>());
                sections.Add(new AnnouncementSection("Description",flavor.Trim(),
                    detailsOnly: hasFixtureGuide || materialOverview != null || ReviewedFlavor(owner)));
            }
            string seen=CreatureLessons.Seen(viewer,owner);
            if(seen!=null)Add(sections,"What you've seen",CreatureLessons.Capital(seen)+".");

            var uses=new List<string>();
            if(owner.HasPart<CultivatedSoilPart>())Add(uses,"Tilled growing bed. Plant a carried seed here when the bed is empty. Conjure Rain waters planted crops; watered crops keep growing while you travel and rest, but dry soil stops growth.");
            Add(uses,owner.GetPart<LegendaryIdentityPart>()?.DescribeCarriedReward());
            Add(uses,owner.GetPart<TacticalSupplyPart>()?.Describe());
            Add(uses,owner.GetPart<FieldMedicinePart>()?.Describe());
            if(owner.GetPart<MeleeTraumaProfilePart>()?.AllowIncidentalDismemberment==false)
                Add(uses,"Its ordinary melee attacks can wound and kill, but do not cause incidental limb loss. This does not protect against other hazards.");
            if(ItemExamineService.TryDescribeDetails(owner,out string mechanics))Add(uses,mechanics);
            Add(sections,"Use & mechanics",string.Join("\n",uses));

            // The carried-material provider checks consumable ownership and guide possession itself.
            // Passing no factory uses its canonical authored guide names, without loading more content.
            if (materialOverview != null)
                sections.Add(new AnnouncementSection("Field use notes", materialUses, detailsOnly: true));
            else if (materialUses != null)
                Add(sections, "Field uses", owner.GetDisplayName() + "\n\n" + materialUses);

            var enhancements=new List<string>();
            var parts=new List<Part>(owner.Parts);
            foreach(var part in parts)if(part.ParentEntity==owner&&part is IItemEnhancement enhancement)
                Add(enhancements,enhancement.GetEffectDescription());
            Add(sections,"Enhancements",string.Join("\n",enhancements));
            bool hasNotes = !string.IsNullOrWhiteSpace(examine?.Notes);
            if (hasNotes)
                sections.Add(new AnnouncementSection("Notes", examine.Notes, detailsOnly: true));
            var directions = owner.GetPart<RegionalSignpostPart>()?.GetDirectionsText();
            if (!string.IsNullOrWhiteSpace(directions))
                sections.Add(new AnnouncementSection("Directions", directions, detailsOnly: hasNotes));
            Add(sections,"Local observations",SpreadExplorationReadout.DescribeResident(owner));

            if (inWorld && sections.Count == 0)
                Add(sections, "Current state", examine?.BareObstacle(zone, cell, viewer));
            return Complete(owner,zone,cell,viewer,sections,facts);
        }

        static AnnouncementDocument Complete(Entity owner,Zone zone,Cell cell,Entity viewer,
            List<AnnouncementSection> sections,List<AnnouncementFact> facts)
        {
            AddFacts(owner,facts);
            var render=owner.GetPart<RenderPart>();
            if(render?.ParentEntity!=owner||!render.Visible)return null;
            char? glyph=zone!=null&&cell!=null?render.ResolveGlyph(cell.X,cell.Y):string.IsNullOrEmpty(render.RenderString)?(char?)null:render.RenderString[0];
            // Display a personal mark only on the inspected subject. A placed
            // holder still has to pass the same checks as the world menu.
            string title = zone == null ? StorageLabels.MarkedName(owner)
                : owner.HasPart<StorageLabelPart>() ? WorldInteractionSystem.GroundChoiceName(owner, cell)
                : owner.GetDisplayName();
            return new AnnouncementDocument(title,"EXAMINE",sections,facts,
                owner.BlueprintName,glyph,render.ColorString,owner,zone,cell,viewer);
        }

        static void AddFacts(Entity owner,List<AnnouncementFact> facts)
        {
            var physical=owner.GetPart<PhysicsPart>();
            string type=owner.HasTag("Creature")?"Creature":owner.GetPart<CropPart>()!=null?"Crop"
                :owner.HasTag("Terrain")?"Terrain":!string.IsNullOrWhiteSpace(physical?.Category)?physical.Category
                :owner.HasTag("Item")?"Item":"Object";
            facts.Add(new AnnouncementFact("Type",type));
            var material=owner.GetPart<MaterialPart>();
            if(material?.ParentEntity==owner&&!string.IsNullOrWhiteSpace(material.MaterialID)
                &&!string.Equals(material.MaterialID.Trim(),"Generic",StringComparison.OrdinalIgnoreCase))
                facts.Add(new AnnouncementFact("Material",material.MaterialID.Trim()));
            string behaviour=MaterialBehaviour.Describe(owner);
            if(behaviour!=null)facts.Add(new AnnouncementFact("Behaviour",behaviour));
            var composition=owner.GetPart<CompositionPart>();
            if(composition?.ParentEntity==owner&&!string.IsNullOrWhiteSpace(composition.MaterialsRaw))
            {
                var values=new List<string>();
                foreach(string raw in composition.MaterialsRaw.Split(','))
                {string value=raw.Trim();if(value.Length>0&&!values.Contains(value))values.Add(value);}
                if(values.Count>0)facts.Add(new AnnouncementFact("Composition",string.Join(", ",values)));
            }
            AddRepairFact(owner,facts);
            if(physical?.Takeable==true)
            {
                int count=owner.GetPart<StackerPart>()?.StackCount??1,weight=HandlingService.GetWeight(owner);
                if(weight>=0)
                {
                    facts.Add(new AnnouncementFact("Weight",weight.ToString(CultureInfo.InvariantCulture)+" lb each"));
                    if(count>1)facts.Add(new AnnouncementFact("Stack",count.ToString(CultureInfo.InvariantCulture)+"; "+((long)weight*count).ToString(CultureInfo.InvariantCulture)+" lb total"));
                }
            }
            var structure=owner.GetPart<DestructiblePart>();
            if(structure?.ParentEntity==owner&&structure.MaxHP>0)
                facts.Add(new AnnouncementFact("Structure",structure.HP.ToString(CultureInfo.InvariantCulture)+" / "+structure.MaxHP.ToString(CultureInfo.InvariantCulture)));
        }

        static void AddRepairFact(Entity owner,List<AnnouncementFact> facts)
        {
            var repair = owner.GetPart<RepairablePart>();
            var recipe = RepairExamine.ApplicableRecipe(owner, repair, owner.HasEffect<BrokenEffect>());
            if (recipe == null) return;
            // A requirement, not a claim that the viewer has supplies, is in reach, or can act.
            facts.Add(new AnnouncementFact("Repair", repair.Bill(recipe)));
        }

        internal static bool ReviewedFlavor(Entity owner)
        {
            const string tag = "ExamineFlavor";
            string id = owner.BlueprintName;
            if (string.IsNullOrEmpty(id)) return false;
            // An inherited review must not apply to a different blueprint's prose.
            if (owner.GetTag(tag) == id) return true;
            // Use current authored metadata for an instance loaded from an older save.
            return HarvestablePart.Factory?.Blueprints.TryGetValue(id, out var blueprint) == true
                && blueprint.Tags.TryGetValue(tag, out string reviewed) && reviewed == id;
        }

        static void Add(List<string> values,string text) { if(!string.IsNullOrWhiteSpace(text))values.Add(text); }
        static void Add(List<AnnouncementSection> values,string heading,string text,AnnouncementTone tone=AnnouncementTone.Normal)
        { if(!string.IsNullOrWhiteSpace(text))values.Add(new AnnouncementSection(heading,text,tone)); }
    }
}
