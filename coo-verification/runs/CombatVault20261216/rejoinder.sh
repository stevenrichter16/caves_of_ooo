set -eu
d=$(dirname "$0")
for i in 4 5 6 7 8 9 10 11;do
 j="end-paid$i"
 bash "$d/run-live.sh" finalpass "$j:@earned-save"
 if grep -q 'Rejoinder) hit sari-snake (south).*for 4 damage!' "$d/$j/result.txt" && grep -q 'sari-snake (south) is killed by you' "$d/$j/result.txt";then
  echo "$j" >"$d/first-reply"
  grep '^log: ' "$d/$j/result.txt"|tail -12
  if [ -d "$d/$j-save" ];then bash "$d/run-live.sh" finalpass "again-$j:@$j-save";fi
  exit 0
 fi
done
echo 'No first-reply lethal counter in the additional waits.'
