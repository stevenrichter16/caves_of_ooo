namespace CavesOfOoo.Core
{
    /// <summary>
    /// One exact, player-readable line per <see cref="Effect"/> instance,
    /// read from the LIVE fields — so clamps, defaults, and remaining
    /// durations are reported as they truly are. Shared by the tonic
    /// Examine popup (constructed-effect preview), the look-mode FOCUS
    /// panel, and entity Examine (live afflictions). Keep the wording
    /// CP437-safe: plain ASCII only.
    /// </summary>
    public static class EffectDescriber
    {
        public static string ShortName(Effect effect) => effect is WetEffect wet
            ? (wet.SuppressesIgnition ? "Soaked" : "Damp") : effect?.DisplayName;

        public static string Describe(Effect effect)
        {
            switch (effect)
            {
                case EnGardeEffect guard:
                    return "En Garde - " + (guard.Spent ? "spent." : "+30 percentage points to parry one perceived adjacent would-hit strike with a held long blade; failed parry halves its damage, rounded up; "
                        + guard.Duration + " of your turns left. Spells, guaranteed damage and environmental harm bypass it.");
                case VaultPoiseEffect poise:
                    return "Vault poise - +2 accuracy on " + poise.Charges
                        + " adjacent melee hit roll, spent even on a miss; " + poise.Duration + " of your turns left.";
                case TonicStatSurgeEffect surge:
                    return surge.StatName + " surge: +" + surge.Amount + " for " + surge.Duration + " turns; repeat doses refresh, not stack.";
                case BrokenEffect broken:
                    return broken.PenaltyApplied
                        ? "Broken: " + (broken.HitPenalty > 0 ? "-" + broken.HitPenalty + " melee accuracy. " : "")
                            + (broken.ArmorPenalty > 0 ? "-" + broken.ArmorPenalty + " armor. " : "")
                            + "Unequip and repair with the listed material."
                        : "Broken: damaged condition.";
                case PreparedMealEffect meal:
                    return "Prepared meal - " + meal.Describe();
                case SteepedAcidEffect steeped:
                    return "Proofed against " + SteepedAcidEffect.ElementLabel(steeped.Kind) + " - " + steeped.Describe();
                case LeyTapEffect ley:
                    return "Ley Tap - 1 damaging cast: +" + ley.BonusDamage
                        + " damage per target; " + ley.Duration + " of your turns left.";
                case HeartFlameEffect heart:
                    return "Heart Flame - " + heart.ChargesRemaining
                        + " Fire/Heat damage casts at +100% base damage; "
                        + heart.Duration + " of your turns left.";
                case PoisonedEffect p:
                    return "Poisoned - " + p.DamageDice + " damage a turn"
                        + ForTurns(p.Duration) + ".";
                case BurningEffect b:
                    // Duration is assigned on the recipient. A preview has no
                    // fuel or resistance to consult, and intensity can change.
                    if (b.Owner == null) return "Set ablaze - fire intensity " + b.Intensity.ToString("0.#") + ".";
                    if (b.Duration == 0) return "Set ablaze - fire ending.";
                    if (b.Duration > 0)
                        return "Burning - " + b.Duration + (b.Duration == 1 ? " turn" : " turns")
                            + " left. May leave charring.";
                    return b.Owner.HasPart<FuelPart>() ? "Set ablaze - burning through fuel."
                        : "Set ablaze - burning.";
                case AcidicEffect a:
                    // A preview starts at the constructed strength. On a live target the
                    // coating can fade before the next hit, and protection can change it.
                    if (a.Owner == null)
                        return "Acid starts at " + a.BaseDamage + " base damage to organic targets and weakens each turn.";
                    const string warning = "Acid harms organic tissue and weakens each turn.";
                    return a.Owner.HasTag("Player") && a.Owner.HasTag("Creature")
                        ? warning + " Rinse with " + AcidRinseActions.WaterCost + " clean water."
                        : warning;
                case ElectrifiedEffect el:
                {
                    string status = "Electrified - charge " + el.Charge.ToString("0.#")
                        + ForTurns(el.Duration) + ".";
                    // The shock underfoot can discharge before the object stops conducting.
                    if (el.Owner is { } prop && !prop.HasTag("Creature") && prop.SpatialZone is { } zone
                        && zone.GetEntityCell(prop) is { IsVisible: true, Level: WalkLevel.Ground } cell)
                        status += zone.TileState.Charge(cell.X, cell.Y) > 0
                            ? " Ground below is charged." : " Ground below has no charge.";
                    return status;
                }
                case SteamEffect steam:
                    return SteamContact.SourceRejectionReason(steam.Owner, steam) == null
                        ? "Hot steam - scalds creatures on or beside its source for 2 Heat damage per pulse (Heat resistance applies)."
                        : "Steam - cools and lightly wets neighboring objects as it fades.";
                case WetEffect w:
                {
                    // A rounded reading must not put the item on the wrong side of a cutoff.
                    string percent = (w.Moisture * 100f).ToString("0");
                    if ((percent == "35" && w.SuppressesIgnition) || (percent == "20" && w.AmplifiesShock))
                        percent = "over " + percent;
                    string text = ShortName(w) + " - " + percent + "% moisture.";
                    if (w.Owner?.HasPart<TorchLightPart>() == true)
                    {
                        if (w.SuppressesIgnition) text += " Dry to 35% or less to light.";
                        else if (w.Owner.HasEffect<FrozenEffect>()) text += " Thaw before lighting.";
                        else if (w.Owner.GetPart<LightSourcePart>()?.Enabled != true) text += " Dry enough to light.";
                    }
                    else if (w.SuppressesIgnition) text += " Resists ignition from heat.";
                    if (w.AmplifiesShock) text += " Stronger shocks and deeper freezing.";
                    return text;
                }
                case FrozenEffect fz:
                    return "Frozen over - " + (fz.Cold * 100f).ToString("0")
                        + "% iced; thaws in about " + fz.TurnsToThaw
                        + (fz.TurnsToThaw == 1 ? " turn" : " turns") + " (fire thaws it faster).";
                case StoneskinEffect s:
                    return "Stoneskin - incoming damage reduced by " + s.Reduction
                        + ForTurns(s.Duration) + ".";
                case BleedingEffect bl:
                    return "Bleeding - " + bl.DamageDice
                        + " damage a turn until staunched (save " + bl.SaveTarget + ").";
                case CharredEffect _:
                    return "Charred - scorched, and far less combustible.";

                // --- world / material afflictions (live-play finding:
                //     "drenched" is LiquidCoveredEffect, not WetEffect) ---
                case LiquidCoveredEffect lc:
                {
                    var liquid = LiquidRegistry.IsInitialized ? LiquidRegistry.Get(lc.LiquidId) : null;
                    string named = liquid == null ? lc.LiquidId : lc.LiquidName;
                    return "Drenched in " + (string.IsNullOrEmpty(named) ? "liquid" : named)
                        + " (" + lc.Amount + ")." + LiquidWords.WhileWorn(liquid);
                }
                case CoatedInPlasmaEffect _:
                    return "Coated in plasma - heat and cold bite far deeper.";
                case PoisonedByGasEffect pg:
                    return "Choking - " + pg.DamagePerTurn + " damage a turn from "
                        + pg.GasTypeKey.ToLowerInvariant() + " gas" + ForTurns(pg.Duration) + ".";
                case AsleepByGasEffect asleep:
                    return "Asleep" + ForTurns(asleep.Duration)
                        + ". Losing HP wakes the sleeper. More sleep vapor can renew the effect.";
                case FungalInfectionEffect fi:
                    return "Fungal infection - spreading (" + fi.TurnsInfected + " turns in).";
                case SmolderingEffect sm:
                    return "Smoldering - about to catch fire" + ForTurns(sm.Duration) + ".";

                // --- control / combat afflictions ---
                case StunnedEffect st:
                    return st.SaveTarget > 0
                        ? "Stunned - can't act" + ForTurns(st.Duration)
                            + " (Toughness may shake it off, save " + st.SaveTarget + ")."
                        : "Stunned - can't act" + ForTurns(st.Duration) + ".";
                case ParalyzedEffect pz:
                    return "Paralyzed - can't move or act" + ForTurns(pz.Duration) + ".";
                case ConfusedEffect cf:
                {
                    bool agility = cf.Owner == null || cf.Owner.GetStat("Agility") != null;
                    bool dodge = cf.Owner == null || cf.Owner.GetStat("DV") != null;
                    string penalty = agility && dodge ? " Lower Agility and dodge."
                        : agility ? " Lower Agility." : dodge ? " Lower dodge." : "";
                    return "Confused" + ForTurns(cf.Duration) + "." + penalty;
                }
                case FirmFootingEffect ff:
                    return "Firm-footed - a heavy blow will not knock it back" + ForTurns(ff.Duration) + ".";
                case RootedEffect rt:
                    return "Rooted" + ForTurns(rt.Duration) + " - cannot walk."
                        + (rt.Owner?.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true ? "" : " Can attack in place.");
                case GrappledEffect grip:
                    return "Held - try to move once per turn to test Strength. You can still attack."
                        + (grip.SqueezeDamage > 0 ? " The grip deals damage each turn." : "")
                        + " Break the grip by separating or disabling the holder.";
                case HobbledEffect hb:
                    return "Hobbled - -3 DV (easier to hit)" + ForTurns(hb.Duration) + ".";
                case WeakenedEffect wk:
                    return "Weakened - -" + wk.StrPenalty + " Strength" + ForTurns(wk.Duration) + ".";
                case HookedEffect hk:
                    return "Hooked - dragged and held (save " + hk.SaveTarget + ").";
                case ShatterArmorEffect sa:
                {
                    string current = MessageLog.CanObserve(sa.Owner)
                        ? "Now " + InventoryScreenData.ArmorValueText(sa.Owner) + " AV. " : "";
                    return current + "Armor penalty up to " + ShatterArmorEffect.AV_REDUCTION * sa.StackCount
                        + " AV" + ForTurns(sa.Duration) + ".";
                }
                case BerserkEffect bz:
                {
                    bool strength = bz.Owner == null || bz.Owner.GetStat("Strength") != null;
                    bool dodge = bz.Owner == null || bz.Owner.GetStat("DV") != null;
                    string modifiers = strength ? $" +{BerserkEffect.STR_BONUS} Strength" : "";
                    if (dodge) modifiers += (strength ? ", " : " ") + $"-{BerserkEffect.DV_PENALTY} dodge";
                    if (modifiers.Length > 0) modifiers += ".";
                    return "Berserk" + ForTurns(bz.Duration) + "." + modifiers + " No forced attacks.";
                }

                case ParchedEffect pa:
                    return "Parched x" + pa.Stacks + " - -" + pa.Stacks
                        + " Strength and Agility until watered.";
                case UnderTheClothEffect oath:
                    int left = System.Math.Max(0, oath.ExpiryTick - WorldClock.CurrentTick);
                    string time = left == 0 ? "Guest-right is ending."
                        : left >= WorldClock.DayLengthTicks / 24 ? "Time left: " + WorldClock.DescribeDuration(left) + "."
                        : left == 1 ? "1 tick left." : left + " ticks left.";
                    if (oath.Owner?.HasTag("Player") == true)
                        return "You are a guest. People spare you. Beasts can attack. Striking a person breaks the oath. " + time;
                    if (!string.IsNullOrEmpty(oath.HostId) && oath.HostId == Storylets.StoryletPart.LocalPlayer?.ID)
                        return "Your guest. People spare them. Beasts can attack. Hitting them breaks your oath. " + time;
                    return "Guest-right. People spare this guest. Beasts can attack. " + time;

                case WitnessedEffect shaken:
                    return "Shaken - " + (string.IsNullOrEmpty(shaken.Saw) ? "" : "witnessed a death: " + shaken.Saw + ". ")
                        + shaken.Duration + (shaken.Duration == 1 ? " turn left." : " turns left.");

                case null:
                    return "Nothing.";
                default:
                {
                    // Presentable fallback for effects without bespoke
                    // wording: cleaned type name + remaining duration.
                    string label = CleanTypeName(effect);
                    if (effect.Duration > 0)
                        return label + " - " + effect.Duration + " turns left.";
                    return label + ".";
                }
            }
        }

        /// <summary>" for N turns" when finite; empty for indefinite.</summary>
        private static string ForTurns(int duration)
        {
            return duration > 0 ? " for " + duration + (duration == 1 ? " turn" : " turns") : "";
        }

        /// <summary>"PoisonedEffect" -> "Poisoned" for unknown effect types.</summary>
        private static string CleanTypeName(Effect effect)
        {
            string name = effect.GetType().Name;
            const string suffix = "Effect";
            if (name.EndsWith(suffix) && name.Length > suffix.Length)
                name = name.Substring(0, name.Length - suffix.Length);
            return name;
        }
    }
}
