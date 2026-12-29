set -eu
d="$HOME/coo-verification/runs/CombatLanding20261216"
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 "$d/recheck.py"
bash "$d/check.sh" final 'SpringTrapTests;SpringTrapRecoveryTests;LiquidSlipTests;MultiCellSlipTests;LiquidSlipAdversarialTests;HydromancyJetBlastTests;TriggerOnStepPartTests;TripWireTests;SkillPushHelperTests;ZoneTileStateTests;TileReactionTests;ThrowTrajectoryTests;VaultCursorInputTests;GroundStateLookTests;CombatMessageTests;CombatLogTests;FrozenEffectTests;MultiCellMovementTests;SpellTerrainCastContractTests' > "$d/final-summary.txt" 2>&1 || { tail -8 "$d/final-summary.txt"|cut -c1-156;rg 'error CS' "$d/final.log"|head -4;exit 1; }
python3 "$d/out.py" final
python3 - "$d/final.xml" <<'PY'
import sys,xml.etree.ElementTree as et
a=et.parse(sys.argv[1]).getroot()
assert a.get("total")==a.get("passed") and int(a.get("passed"))>90
PY
bash "$d/build.sh" final || { rg 'error CS' "$d/final-build.log"|head -5; exit 1; }
python3 "$d/landplay.py" live- pull around step blocked > "$d/proof.log" 2>&1 || { tail -7 "$d/proof.log"|cut -c1-294;exit 2; }
tail -4 "$d/proof.log"|cut -c1-286
