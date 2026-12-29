set -eu
cd "$(dirname "$0")"
check(){
 echo "Running $2"
 python3 -u proof.py "$@" >"$2.log" 2>&1 || { tail -6 "$2.log" |cut -c1-230;return 1; }
 grep '^PROFILE' "$2.log"|tail -1|cut -c1-182
}
if test "$1" = hearth;then
 check blaze "$2-blaze" && check continue "$2-back" "$2-blaze-after" -58 || :
 check cook "$2-cook" && check continue "$2-safe" "$2-cook-after" -18 || :
 check pack "$2-pack" || :
 check other "$2-outside" || :
elif test "$1" = save;then
 sed "s/last-/$2-/g" last-copy.py >"$2-copy.py"
 python3 -u "$2-copy.py" >"$2-compat.log" 2>&1 || { tail -6 "$2-compat.log" |cut -c1-161;exit 1; }
 tail -1 "$2-compat.log"
fi
