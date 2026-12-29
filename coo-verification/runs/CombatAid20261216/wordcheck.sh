set -eu
d=$(dirname "$0")
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 "$d/recheck.py"
bash "$d/mirror.sh" "$d"
bash "$d/check.sh" "$1" '(ElementalPortTests|GalvanismGroundSurgeTests|HydromancyJetBlastTests|PyromancyFlameJetTests|PyromancyPortTests|CryomancyRimeGripTests|GalvanismOverloadTests|SpellTerrainCastContractTests|SidebarRendererTests|SidebarStateBuilderTests|SidebarTextFormatterTests|PlayerMessageGrammar|DensityEverydayGrammarTests|SkillPushHelperTests|SpellFxSequenceTests|VaultCursorInputTests|MultiCellAbilityTests|SpringTrapTests|ThrowTrajectoryTests|ActivatedAbilitiesTests|SpellDamageTests|HudHotbarPresentation|HotbarStateBuilderTests|LiquidSlipTests|AbilityTargetingTests|ElementalTargetingTests)' > "$d/$1-summary.txt" 2>&1 || true
rg 'error CS' "$d/$1.log" |head -6
python3 "$d/out.py" "$1"
python3 - "$d/$1.xml" <<'PY'
import sys,xml.etree.ElementTree as et
a=et.parse(sys.argv[1]).getroot()
assert a.get("total")==a.get("passed") and int(a.get("passed"))>200
assert len([c for c in a.iter('test-case') if c.get('methodname','').startswith('WholeLine_')])>=19
PY
if [ -n "${2:-}" ];then bash "$d/build.sh" "$1" || { rg 'error CS' "$d/$1-build.log"|head -4;exit 1; };fi
