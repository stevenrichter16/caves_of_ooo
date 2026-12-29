set -eu
cd "$(dirname "$0")"
run(){
 python3 -u packlight.py "$@" > "$2.log" 2>&1 || { tail -6 "$2.log"|cut -c1-205;return 1; }
 grep -E '^PAID|^MEAL|^RETURNED' "$2.log"|cut -c1-168
}
run moss "$1-moss" || :
run torch "$1-torch" && run continued "$1-return" "$1-torch-lit" || :
run flint "$1-flint" || :
run mixed "$1-mixed" || :
bash playchecks.sh save "$1"
