set -eu
m=$HOME/coo-verification/runs/HousingWorkroom20261217
while [ ! -s "$m/titlered.xml" ] || [ -e "$HOME/coo-verification/clone4/Temp/UnityLockfile" ];do sleep 2;done
python3 - "$m/titlered.xml" <<'PY'
from xml.etree import ElementTree as ET
import sys
root=ET.parse(sys.argv[1]).getroot()
assert root.get("failed")=="1" and root.find('.//test-case[@result="Failed"]').get('name').startswith('ReturningToTheMarkedBox')
PY
python3 "$m/title.py"
sed -i '' 's/WorksiteBoxProcessing|MaterialProcess|/WorksiteBoxProcessing|HealthOnScreen|StorageLabel|CampFireQol|WorldActionMenu|LiquidSettling|BrineDistillation|MaterialProcess|/' "$m/suite.sh"
bash "$m/mirror.sh" "$m"
bash "$m/build.sh" marked
bash "$m/suite.sh" focusmarked
