from pathlib import Path
def replace(p,old,new):
 f=Path(p);s=f.read_text();assert s.count(old)==1,(p,old);f.write_text(s.replace(old,new))
p='Assets/Scripts/Gameplay/Items/HandlingService.cs'
replace(p,'''            int effectiveWeight = Math.Max(0, GetWeight(item));
            int baseLift = (int)Math.Ceiling(effectiveWeight / 2.0);
            if (GetGripType(item) == GripType.OneHand)
                baseLift += 1;

            var handling = item.GetPart<HandlingPart>();
            int minLiftStrength = handling?.MinLiftStrength ?? 0;
            return Math.Max(baseLift, minLiftStrength);''','''            return GetLiftStrengthRequirement(GetWeight(item), GetGripType(item), item.GetPart<HandlingPart>()?.MinLiftStrength ?? 0);
        }

        internal static int GetLiftStrengthRequirement(int weight, GripType grip, int minimum = 0)
        {
            int baseLift = (int)Math.Ceiling(Math.Max(0, weight) / 2.0);
            if (grip == GripType.OneHand)
                baseLift += 1;
            return Math.Max(baseLift, minimum);''')
p='Assets/Scripts/Gameplay/World/RegionalSituations.cs'
replace(p,'        private const int IronSupplyRewardDrams = 24;','''        // Both recovery contracts use a sealed, one-handed sack.
        internal const int SealedParcelWeight = 6;
        private const int IronSupplyRewardDrams = 24;''')
replace(p,'handling.Weight=6;', 'handling.Weight=SealedParcelWeight;')
replace(p,'physics.Weight=6;', 'physics.Weight=SealedParcelWeight;')
replace(p,'        internal readonly int SourceX,SourceY,RecipientX,RecipientY;', '''        internal string BankBonusText => Id == "sumphold-oil" ? " 3 extra drams if the marked bank stays intact." : "";
        internal readonly int SourceX,SourceY,RecipientX,RecipientY;''')
replace('Assets/Scripts/Gameplay/World/RegionalSituationNotes.cs','" Follow the dry approach; heat makes peat release marsh gas. Leaving the marked bank intact earns three extra drams."','" Follow the dry approach; heat makes peat release marsh gas." + d.BankBonusText')
p='Assets/Scripts/Gameplay/World/RegionalRequestPart.cs'
replace(p,'''                    if (definition.Kind == RegionalSituationKind.Supply)
                    {
                        var factory = WorldLocationContext.For(zone).Factory;
                        offer.Hint = SupplyInPack(actor, factory) + " " + RewardText(factory);
                    }''','''                    var factory = WorldLocationContext.For(zone).Factory;
                    offer.Hint = definition.Kind == RegionalSituationKind.Recovery
                        ? RecoveryPackText(actor) + " " + RewardText(factory) + definition.BankBonusText
                        : SupplyInPack(actor, factory) + " " + RewardText(factory);''')
replace(p,'''                    preview = SupplyInPack(actor, manager.Factory) + " The marked source is optional. " + preview;''','''                    preview = SupplyInPack(actor, manager.Factory) + " The marked source is optional. " + preview;
                if (definition.Kind == RegionalSituationKind.Recovery)
                    preview = RecoveryPackText(actor) + " " + preview;''')
replace(p,'        private string RewardText(EntityFactory factory)','''        private string RecoveryPackText(Entity actor)
        {
            var parcel = RegionalSituations.CarriedCargo(actor, definition, expectedInstance);
            if (parcel != null)
                return $"You already carry the {definition.RecoveryCargoName} ({InventoryPart.GetItemWeight(parcel)} lb).";

            const int weight = RegionalSituations.SealedParcelWeight;
            string load = $"Bring the {definition.RecoveryCargoName} ({weight} lb).";
            var pack = actor.GetPart<InventoryPart>();
            if (pack == null) return load + " You have no pack.";

            int carried = pack.GetCarriedWeight();
            long free = (long)pack.MaxWeight - carried;
            string space = pack.MaxWeight < 0 ? "You have room for the parcel."
                : free >= weight ? $"You have room for the parcel ({free} lb free)."
                : $"{Math.Max(0, free)} lb free. You need {weight - free} lb more room.";
            int lift = HandlingService.GetLiftStrengthRequirement(weight, GripType.OneHand);
            if (actor.GetStatValue("Strength", 0) < lift)
                return $"{load} {space} You need Strength {lift} to lift it.";

            int walkingLimit = pack.GetMaxCarryWeight();
            if ((pack.MaxWeight < 0 || free >= weight) && walkingLimit >= 0 && (long)carried + weight > walkingLimit)
                return $"{load} {space} You cannot walk with that load.";
            return $"{load} {space}";
        }

        private string RewardText(EntityFactory factory)''')
replace(p,'''string bonus = definition.Id == "sumphold-oil" ? " 3 extra drams if the marked bank stays intact." : "";''','''string bonus = definition.BankBonusText;''')
