set -eu
d="$(dirname "$0")"
cd "$d"
bash "$d/compare.sh" shift:shift handoff:handoff ordinary:still cancelled:cancel
bash "$d/compare.sh" re-shift:shift:retry
for op in handoff ordinary;do
 pick=adjacent;if [ "$op" = handoff ];then pick=feet;fi
 python3 recover.py "pickup-$op" "$op" "$pick" >"pickup-$op.log" 2>&1 || { tail -7 "pickup-$op.log"|cut -c1-240;continue; }
 bash "$d/compare.sh" "kept-$op:pickup-$op:check"
done
bash "$d/check-traveler.sh"
