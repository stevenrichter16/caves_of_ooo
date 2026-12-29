set -eu
r=$(dirname "$0")
while ps -p 2827 -o command= |grep -Fq "$r/tests.sh green";do sleep 2;done
test ! -f "$HOME/coo-verification/clone4/Temp/UnityLockfile"
bash "$r/tests.sh" edge 'MaterialReactionResolverPhaseBTests'
