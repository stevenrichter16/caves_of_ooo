set -eu
cmp clone-before-release-build.asset "$HOME/coo-verification/clone4/ProjectSettings/ProjectSettings.asset"
test ! -e "$HOME/coo-verification/clone4/Assets/Editor/PlayHarnessBuild.cs"
test ! -e "$HOME/coo-verification/clone4/Temp/UnityLockfile"
grep 'COO_BUILD_RESULT:' release-build.log|tail -1
python3 -u finalfield.py coat water again marked >release-play.log 2>&1 || { tail -7 release-play.log |cut -c1-200;exit 1; }
bash playchecks.sh save release
python3 recheck.py
python3 -u recipecommit.py recipe-paid >release-recipe.log 2>&1 || tail -5 release-recipe.log |cut -c1-170
python3 -u wear.py final-cap bottle-caught >final-wear.log 2>&1 || { tail -7 final-wear.log|cut -c1-165;exit 1; }
python3 recheck.py
