#!/bin/sh
# Fixed review commands only. Keep each exit code even after an earlier failure.
set -u
umask 077
cd "$(dirname "$0")/.." || exit 2
case "$#:${1-}" in
    0:) scope=fixtures ;;
    1:--recordings) scope=recordings ;;
    *) echo "Usage: sh Review/offline.sh [--recordings]" >&2; exit 2 ;;
esac
failed=0
check_simulator() {
    python3 -I -B -c '
import os, runpy, sys
scope = sys.argv.pop(1)
sys.argv.pop(0)
sys.path.insert(0, os.getcwd())

def guard(event, args):
    if event.startswith("socket.") or event in ("os.system", "os.posix_spawn", "subprocess.Popen"):
        raise RuntimeError("unexpected network or process operation", event)
    if scope == "recordings":
        if event == "open" and args[2] & (os.O_WRONLY | os.O_RDWR | os.O_APPEND | os.O_CREAT | os.O_TRUNC):
            raise RuntimeError("unexpected write", event)
        if event in ("os.link", "os.mkdir", "os.remove", "os.rename", "os.rmdir",
                     "os.chmod", "os.truncate", "os.utime", "os.symlink"):
            raise RuntimeError("unexpected file change", event)

sys.addaudithook(guard)
runpy.run_module(sys.argv[0], run_name="__main__", alter_sys=True)
' "$scope" "$@"
    code=$?
    printf 'exit %s   %s\n' "$code" "$*" >&2
    if [ "$code" -ne 0 ]; then failed=1; fi
}
if [ "$scope" = recordings ]; then
    check_simulator player_sim audit-well --legacy guided-97538dc561df476294a19e3aa2ec6065 --offline
    check_simulator player_sim audit-pilot --offline --check
else
    check_simulator unittest discover -s tests
    check_simulator player_sim doctor --config configs/local.json
    check_simulator player_sim fixtures verify --suite caves
    check_simulator player_sim run --scenario opening --profile curious --mode silent --max-decisions 80 --dry-run
    check_simulator player_sim replay --run r07 --offline
    check_simulator player_sim probe --run r07 --before-step 31 --offline
    check_simulator player_sim compare --plan plans/tally.json --dry-run
    check_simulator player_sim report --campaign fixture-demo --offline
    check_simulator player_sim validate --plan plans/heldout.json --fixtures-only
    check_simulator player_sim compare --plan plans/pilot-v15.json --dry-run
    check_simulator player_sim pilot fixture --offline
fi
exit "$failed"
