set -e
d="$HOME/coo-verification/runs/CombatTarget20261215"
for i in {1..110};do if [ -s "$d/legend-red.xml" ] && [ ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile" ];then break;fi;sleep 1;done
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
python3 - "$d/legend-red.xml" <<'PY'
import xml.etree.ElementTree as et,sys
from pathlib import Path
s=et.parse(sys.argv[1]).getroot()
err=s.findtext('.//test-case/failure/message','');print(err[:160]);assert int(s.get('failed'))==1 and 'cancel' in err
p=Path('Assets/Scripts/Presentation/Input/InputHandler.Throwing.cs')
s=p.read_text();i=s.index('            details.Add(ThrowActionHint');j=s.index('            var focus = new LookSnapshot',i)
s=s[:i]+'''            // The overlay carries the color key. Leave a complete cancel hint
            // in Focus instead of clipping a second copy on short sidebars.
            details.Add(NativeGamepadInput.IsConnected ? "A / RT: confirm | B: cancel" : "Enter: confirm | Esc: cancel");
'''+s[j:]
p.write_text(s)
PY
bash "$d/mirror.sh" "$d"
bash "$d/check.sh" release "$(cat "$d/final-filter")" >"$d/release-summary" 2>&1 || :
python3 "$d/fails.py" "$d/release.xml"|head -6
SERIES=release bash "$d/postflight.sh" release
