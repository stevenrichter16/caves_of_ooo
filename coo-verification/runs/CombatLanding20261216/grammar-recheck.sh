set -eu
d="$HOME/coo-verification/runs/CombatLanding20261216"
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 "$d/recheck.py"
bash "$d/mirror.sh" "$d"
bash "$d/check.sh" release 'LiquidSlipTests;MultiCellSlipTests;LiquidSlipAdversarialTests;SpringTrapTests;SpringTrapRecoveryTests;RootedEffectTests;DensityEverydayGrammarTests;HydromancyJetBlastTests;TriggerOnStepPartTests;SkillPushHelperTests;TileReactionTests' > "$d/release-summary.txt" 2>&1 || { tail -5 "$d/release-summary.txt"|cut -c1-164;exit 1; }
python3 "$d/out.py" release
python3 - "$d/release.xml" <<'PY'
import sys,xml.etree.ElementTree as et
a=et.parse(sys.argv[1]).getroot()
assert a.get("total")==a.get("passed") and int(a.get("passed"))>90
assert any(t.get('methodname','').startswith("LandingAfterAnUnseenStep") for t in a.iter('test-case'))
PY
bash "$d/build.sh" release || { rg 'error CS' "$d/release-build.log"|head -3;exit 1; }
python3 "$d/replay-ice.py" > "$d/replay-ice.log" 2>&1 || { tail -7 "$d/replay-ice.log"|cut -c1-283;exit 2; }
tail -5 "$d/replay-ice.log"|cut -c1-180
