set -eu
d=$(dirname "$0")
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 "$d/recheck.py"
bash "$d/mirror.sh" "$d"
bash "$d/check.sh" "$1" '(HotbarPointerInputTests|HotbarStateBuilderTests|HudPolishAdversarialTests|HotbarRendererTests|GameAuditHotbarSelectionTests|QudControllerHotbarHintTests|AbilityManager|ChargingStrikePaymentTests|SkillsPartTests|ShortBladesShankTests|ShortBladesFlurryTests|ShortBladesBackstabTests|CudgelSlamTests|CudgelConkTests|CudgelDisarmTests|AxeHookAndDragTests|AxeRendArmorTests|FrostbindTests|ThrowCursorInputTests|VaultCursorInputTests|PlayerMessageGrammar|MessageLogTests|ActivatedAbilitiesPartTests|GrimoireTooltipDataTests|RitePreviewTests|AbilityTargetingTests|AdjacentSkill|SkillCombatHelpers|AbilityInput|Wsp83EndToEndTests|HudPolishBehaviorTests|ElementalPortTests|ElementalTargetingTests|ElementalSpellDamageContractTests|SpellFxSequenceTests|SpellSkill|SidebarStateBuilderTests|SidebarTextFormatterTests|Wsp71ElementalTreesTests|Wsp73ElementalRetortsTests|CryomancyRimeGripTests|SkillLine|SkillCommand|MorrowfastScene|WorldMapCellTests|CellTests|ThrowPreview|MultiCell|SpellcraftCalm|ArcBolt|EmberSpit|ProjectileSpell|CausticDraw|Footprint|SkillEventDispatcherTests|ActivatedAbility|MessageLog|DirectionLine|VaultCursor|HotbarLedger|AbilityDetails|SpellTargeting|WorldAffordanceTests|ThrowTrajectoryTests|ThrowingRulesTests|WorldCursorTests|ThrowPreviewTests|GalvanismGroundSurgeTests|HydromancyJetBlastTests|PyromancyFlameJetTests|PyromancyPortTests|GalvanismOverloadTests|SpellTerrainCastContractTests|SidebarRendererTests|SkillPushHelperTests|HotbarTests|MultiCellAbilityTests|SpringTrapTests|ActivatedAbilitiesTests|SpellContextTests|SpellSkillPartTests|SpellDamageTests|HotbarSkillTests|RangedTargetTests|SkillTargetTests|MovementSystemTests|Corrosion.*Tests|SkillTargetReliabilityAdversarialTests|SpellTarget|SkillTacticsTests)' > "$d/$1-summary.txt" 2>&1 || true
rg 'error CS' "$d/$1.log" |head -6
python3 "$d/out.py" "$1"
python3 - "$d/$1.xml" <<'PY'
import sys,xml.etree.ElementTree as et
a=et.parse(sys.argv[1]).getroot()
assert a.get("total")==a.get("passed") and int(a.get("passed"))>1000
assert len([c for c in a.iter('test-case') if c.get('methodname','').startswith('WholeLine_')])>=19
PY
if [ -n "${2:-}" ];then bash "$d/build.sh" "$1" || { rg 'error CS' "$d/$1-build.log"|head -4;exit 1; };fi
