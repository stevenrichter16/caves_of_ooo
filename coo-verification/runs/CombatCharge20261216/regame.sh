set -eu
d=$(dirname "$0")
tag=$1;p=$2
bash "$d/run-live.sh" "$tag" "$p-paid1:@earned-save" "$p-immune:control:fire:frost:resist" "$p-paid2:@earned-save" "$p-dual:control:shock:acid" "$p-paid3:@earned-save" "$p-reverse:control:frost:fire"
for j in paid1 immune paid2 dual paid3 reverse;do
 if [ -f "$d/$p-$j-save"/*/Quick.json ];then bash "$d/run-live.sh" "$tag" "again-$p-$j:@$p-$j-save";fi
done
bash "$d/run-live.sh" "$tag" traveler
