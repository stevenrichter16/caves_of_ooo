#!/usr/bin/env bash
# release_candidate_status.sh — read-only idempotency guard for the release-candidate branch.
#
# Purpose
#   Unattended (scheduled) agent runs against this checkout have fired concurrently and
#   re-derived the same state several times. Run this FIRST, before any git write, to learn:
#     1. whether another run is still active in this checkout (recent reflog writes, lock files);
#     2. how `release-candidate` relates to `main` (ahead / equal / behind / diverged) and
#        whether it is already on `origin`, with the exact remedy for each state;
#     3. whether the branch tip still carries the 99-file R1 candidate from
#        Docs/ReleaseHandoff/R1-candidate-manifest.json (content SHA-256 of the committed blobs;
#        a file that differs from the manifest but is byte-identical to main's copy counts as an
#        accepted later edit, since R1 was promoted to main on 18 September);
#     4. which tracked files are modified in the working tree, plus stray git temp objects.
#
#   It never writes to the repository and never touches the remote except for a read
#   (`git ls-remote`), so it is safe to run from any host, including a VM with no credential.
#
# Usage
#   Tools/Release/release_candidate_status.sh [--repo DIR] [--quiet-minutes N] [--no-remote] [--no-manifest]
#
#   Read the exit code directly (`bash …/release_candidate_status.sh; echo $?`). Piping the
#   output through `tail`/`head` reports the pipe's exit code, not the guard's.
#
# Exit codes
#   0  quiet and consistent — safe to proceed with explicit-path writes
#   2  another run appears to be ACTIVE in this checkout — stand down, re-run later
#   3  branch/manifest inconsistency — read the [2]/[3] lines: BEHIND means fast-forward the
#      branch (no checkout needed), DIVERGED means merge main in, MISMATCH means investigate
#   4  usage / environment error
set -u

QUIET_MINUTES=10
CHECK_REMOTE=1
CHECK_MANIFEST=1
REPO=""
while [ $# -gt 0 ]; do
  case "$1" in
    --repo) REPO="${2:-}"; shift 2 ;;
    --quiet-minutes) QUIET_MINUTES="${2:-}"; shift 2 ;;
    --no-remote) CHECK_REMOTE=0; shift ;;
    --no-manifest) CHECK_MANIFEST=0; shift ;;
    -h|--help) sed -n '2,30p' "$0"; exit 0 ;;
    *) echo "unknown argument: $1" >&2; exit 4 ;;
  esac
done

if [ -n "$REPO" ]; then
  ROOT="$(git -C "$REPO" rev-parse --show-toplevel 2>/dev/null)" || { echo "--repo $REPO is not inside a git repository" >&2; exit 4; }
else
  ROOT="$(git -C "$(dirname "$0")" rev-parse --show-toplevel 2>/dev/null)" || { echo "not inside a git repository (use --repo DIR)" >&2; exit 4; }
fi
SELF="$(cd "$(dirname "$0")" 2>/dev/null && pwd)/$(basename "$0")"   # resolve before cd, for the self-copy check
cd "$ROOT" || exit 4
BRANCH=release-candidate
MANIFEST=Docs/ReleaseHandoff/R1-candidate-manifest.json
STATUS=0
TOPOLOGY=unknown
REMOTE=unchecked
now_epoch=$(date -u +%s)

say()  { printf '%s\n' "$*"; }
warn() { printf 'WARN  %s\n' "$*"; }
bad()  { printf 'FAIL  %s\n' "$*"; }

say "release-candidate status — $(date -u +%Y-%m-%dT%H:%M:%SZ)"
say "repo: $ROOT"
say "HEAD: $(git rev-parse --abbrev-ref HEAD) @ $(git rev-parse --short HEAD)"
# The guard is maintained on release-candidate. A checkout of main (or an older tip) carries an
# older copy that lacks later checks (e.g. CHANGED-ON-MAIN) and can print a spurious FAIL.
if git show-ref --verify --quiet "refs/heads/$BRANCH"; then
  branch_copy=$(git rev-parse --verify --quiet "$BRANCH:Tools/Release/release_candidate_status.sh" 2>/dev/null || echo "")
  if [ -n "$branch_copy" ] && [ -f "$SELF" ]; then
    this_copy=$(git hash-object "$SELF" 2>/dev/null || echo "")
    if [ -n "$this_copy" ] && [ "$this_copy" != "$branch_copy" ]; then
      warn "this copy of the guard (${this_copy:0:8}) differs from the one at $BRANCH tip (${branch_copy:0:8})"
      say "      run the branch copy instead:  git show $BRANCH:Tools/Release/release_candidate_status.sh > \$HOME/rc_status.sh && bash \$HOME/rc_status.sh --repo ."
    fi
  fi
fi

# ---- 1. concurrency ------------------------------------------------------------------------
say ""
say "[1] concurrent-run check (quiet window: ${QUIET_MINUTES} min)"
# A lock younger than the quiet window means another run may be mid-write: stand down. An older
# one is stale — on this host git cannot unlink its own lock, so any aborted checkout/switch/reset
# leaves .git/index.lock behind for good and blocks every index operation (the user's terminal and
# the attended session included). The 17:40 UTC run cleared one that way. The remedy needs no
# delete permission: rename the lock out of .git (mv is allowed), e.g.
#   mkdir -p _to_delete/git-stale-locks && mv -n .git/index.lock _to_delete/git-stale-locks/index.lock.$(date -u +%Y%m%dT%H%M%SZ)
locks=$(ls .git/*.lock .git/refs/heads/*.lock 2>/dev/null)
if [ -n "$locks" ]; then
  for l in $locks; do
    l_epoch=$(stat -c %Y "$l" 2>/dev/null || stat -f %m "$l" 2>/dev/null || echo "$now_epoch")
    l_age=$(( (now_epoch - l_epoch) / 60 ))
    if [ "$l_age" -lt "$QUIET_MINUTES" ]; then
      warn "git lock file present and only ${l_age} min old — another run may be writing: $l"
      STATUS=2
    else
      warn "STALE git lock file (${l_age} min old, $(stat -c %s "$l" 2>/dev/null || echo '?') bytes): $l — blocks git on the Mac until moved out; never run checkout/switch/reset in this checkout"
      say "      remedy without delete permission:  mkdir -p _to_delete/git-stale-locks && mv -n $l _to_delete/git-stale-locks/$(basename "$l").\$(date -u +%Y%m%dT%H%M%SZ)"
      [ "$STATUS" -eq 0 ] && STATUS=3
    fi
  done
fi
# Consider every ref's reflog, not only HEAD: unattended runs move release-candidate with
# update-ref/commit-tree without ever checking it out, which leaves HEAD's reflog silent.
last_reflog_epoch=0; last_reflog_line=""
for ref in HEAD "refs/heads/$BRANCH" refs/heads/main; do
  e=$(git reflog --format='%ct' -1 "$ref" 2>/dev/null || true)
  [ -n "$e" ] || continue
  if [ "$e" -gt "$last_reflog_epoch" ]; then
    last_reflog_epoch=$e
    last_reflog_line="$ref: $(git reflog --format='%h %gd %gs' --date=iso -1 "$ref" 2>/dev/null)"
  fi
done
age_min=$(( (now_epoch - last_reflog_epoch) / 60 ))
say "      last reflog write: ${age_min} min ago — ${last_reflog_line}"
if [ "$age_min" -lt "$QUIET_MINUTES" ]; then
  warn "a ref was written less than ${QUIET_MINUTES} minutes ago; another run may still be active"
  STATUS=2
fi
if [ "$STATUS" -eq 2 ]; then
  say "      => STAND DOWN: do not commit, amend, checkout or reset in this checkout right now."
else
  say "      ok: no locks, reflogs quiet"
fi

# ---- 2. branch topology --------------------------------------------------------------------
say ""
say "[2] branch topology"
if ! git show-ref --verify --quiet "refs/heads/$BRANCH"; then
  bad "local branch $BRANCH does not exist"
  say "      remedy:  git branch $BRANCH main      (no checkout needed)"
  [ "$STATUS" -eq 0 ] && STATUS=3
else
  rc_sha=$(git rev-parse "$BRANCH")
  main_sha=$(git rev-parse --verify --quiet refs/heads/main || echo "")
  say "      $BRANCH: ${rc_sha:0:8}   main: ${main_sha:0:8}"
  if [ -z "$main_sha" ]; then
    bad "main missing"
    [ "$STATUS" -eq 0 ] && STATUS=3
  elif [ "$rc_sha" = "$main_sha" ]; then
    TOPOLOGY=EQUAL
    say "      EQUAL: $BRANCH and main point at the same commit"
  elif git merge-base --is-ancestor main "$BRANCH"; then
    ahead=$(git rev-list --count "main..$BRANCH")
    TOPOLOGY=AHEAD
    say "      AHEAD: main is an ancestor of $BRANCH (${ahead} commit(s) ahead)"
    git log --format='        %h %s' "main..$BRANCH"
  elif git merge-base --is-ancestor "$BRANCH" main; then
    behind=$(git rev-list --count "$BRANCH..main")
    TOPOLOGY=BEHIND
    bad "BEHIND: $BRANCH is an ancestor of main (${behind} commit(s) behind) — main moved first; not a conflict"
    git log --format='        %h %s' "$BRANCH..main"
    say "      remedy (fast-forward, no checkout):  git update-ref refs/heads/$BRANCH main $rc_sha"
    [ "$STATUS" -eq 0 ] && STATUS=3
  else
    base=$(git merge-base main "$BRANCH")
    ahead=$(git rev-list --count "main..$BRANCH"); behind=$(git rev-list --count "$BRANCH..main")
    TOPOLOGY=DIVERGED
    bad "DIVERGED: merge-base ${base:0:8}; $BRANCH is ${ahead} ahead / ${behind} behind main"
    say "      only on $BRANCH:"; git log --format='        %h %s' "main..$BRANCH"
    say "      only on main:";    git log --format='        %h %s' "$BRANCH..main"
    say "      remedy: merge main into $BRANCH (never the reverse from an unattended run);"
    say "              from a normal terminal: git checkout $BRANCH && git merge main"
    say "              without a checkout: build the merged tree with a temporary GIT_INDEX_FILE,"
    say "              git commit-tree TREE -p $BRANCH -p main, then git update-ref refs/heads/$BRANCH NEW OLD"
    [ "$STATUS" -eq 0 ] && STATUS=3
  fi
  if [ "$CHECK_REMOTE" -eq 1 ]; then
    remote_line=$(GIT_TERMINAL_PROMPT=0 timeout 45 git ls-remote --heads origin "$BRANCH" 2>/dev/null)
    if [ -z "$remote_line" ]; then
      REMOTE=missing
      warn "origin has no $BRANCH — push pending:  git push -u origin $BRANCH"
    else
      remote_sha=${remote_line%%[[:space:]]*}
      if [ "$remote_sha" = "$rc_sha" ]; then
        REMOTE=uptodate
        say "      origin/$BRANCH is up to date (${remote_sha:0:8})"
      elif git merge-base --is-ancestor "$remote_sha" "$rc_sha" 2>/dev/null; then
        REMOTE=behind
        warn "origin/$BRANCH = ${remote_sha:0:8} is behind local ${rc_sha:0:8} — push:  git push origin $BRANCH"
      else
        REMOTE=unrelated
        warn "origin/$BRANCH = ${remote_sha:0:8} is not an ancestor of local ${rc_sha:0:8} — fetch and reconcile before pushing"
      fi
    fi
  fi
fi

# ---- 3. manifest ---------------------------------------------------------------------------
if [ "$CHECK_MANIFEST" -eq 1 ] && git show-ref --verify --quiet "refs/heads/$BRANCH"; then
  say ""
  say "[3] R1 candidate manifest vs blobs at $BRANCH tip"
  if ! git cat-file -e "$BRANCH:$MANIFEST" 2>/dev/null; then
    warn "manifest $MANIFEST not committed on $BRANCH; skipping"
  elif ! command -v python3 >/dev/null 2>&1; then
    warn "python3 unavailable; skipping manifest check"
  else
    python3 - "$BRANCH" "$MANIFEST" <<'PY'
import hashlib, json, subprocess, sys
branch, manifest = sys.argv[1], sys.argv[2]
def blob(ref, path):
    r = subprocess.run(["git", "cat-file", "blob", f"{ref}:{path}"], capture_output=True)
    return r.stdout if r.returncode == 0 else None
m = blob(branch, manifest)
if m is None:
    print(f"      cannot read {manifest} at {branch}"); sys.exit(3)
files = json.loads(m)["files"]
ok = same_as_main = missing = mismatch = 0
for f in files:
    path, want = f["path"], f["candidate"]
    b = blob(branch, path)
    if b is None:
        missing += 1; print(f"      MISSING   {path}"); continue
    if hashlib.sha256(b).hexdigest() == want:
        ok += 1; continue
    # R1 was accepted onto main on 18 Sep; later accepted work (R2, UI, opt-in, ...) may
    # legitimately edit R1 files. A blob that differs from the manifest but equals main's
    # is an accepted later change, not a corruption of the candidate.
    if blob("main", path) == b:
        same_as_main += 1; print(f"      CHANGED-ON-MAIN  {path}  (identical to main; accepted later edit)")
    else:
        mismatch += 1; print(f"      MISMATCH  {path}  (differs from both the manifest and main)")
print(f"      {ok}/{len(files)} match candidate hashes; {same_as_main} changed on main since R1; {missing} missing; {mismatch} mismatched")
sys.exit(0 if (missing == 0 and mismatch == 0) else 3)
PY
    rc=$?
    if [ "$rc" -ne 0 ]; then
      bad "MISMATCH: candidate content at $BRANCH tip differs from both the manifest and main — investigate before writing"
      [ "$STATUS" -eq 0 ] && STATUS=3
    fi
  fi
fi

# ---- 4. working tree -----------------------------------------------------------------------
say ""
say "[4] tracked files modified in working tree (untracked files not listed)"
mods=$(git status --porcelain --untracked-files=no)
if [ -z "$mods" ]; then
  say "      none"
else
  printf '      %s\n' "$mods"
fi
untracked_n=$(git status --porcelain --untracked-files=all | grep -c '^??' || true)
say "      untracked files: ${untracked_n} (reports/caches/logs are expected; never stage by wildcard)"
stray=$(find .git/objects -maxdepth 2 -name 'tmp_obj_*' 2>/dev/null | wc -l)
if [ "$stray" -gt 0 ]; then
  warn "${stray} stray .git/objects/*/tmp_obj_* file(s) — one per object an unattended run wrote: git hard-links the temp file to the object and this host cannot unlink the temp name (same inode, no extra space)"
  say "      remedy without delete permission (verified 17:40 UTC, fsck 0 missing afterwards): mv each into _to_delete/git-stale-locks/tmp_obj/, then  git fsck --connectivity-only"
fi
# A fetch on a host that cannot unlink leaves git's auto-maintenance lock behind (the 10:40 UTC run
# did exactly this). It is not a concurrency signal — git only skips `maintenance run --auto` while
# it exists — but it silently stops automatic gc for the user until deleted from a normal terminal.
if [ -e .git/objects/maintenance.lock ]; then
  warn ".git/objects/maintenance.lock present — auto-maintenance is skipped until it is removed (rm from a terminal, or on this host:  mv -n .git/objects/maintenance.lock _to_delete/git-stale-locks/)"
  say "      on this host, run fetch/hash-object/commit-tree as:  git -c maintenance.auto=false -c gc.auto=0 ...  (prevents the lock; tmp_obj_* leftovers are unavoidable here)"
fi

say ""
case "$STATUS" in
  0) say "RESULT: quiet and consistent (exit 0)";;
  2) say "RESULT: another run may be active — stand down (exit 2)";;
  3) say "RESULT: inconsistency detected — see the FAIL line(s) above for the remedy (exit 3)";;
esac
# One-line verdict for an unattended run, so it can decide whether a report is even warranted.
if [ "$STATUS" -eq 0 ]; then
  case "$TOPOLOGY/$REMOTE" in
    EQUAL/uptodate|AHEAD/uptodate)
      say "NEXT: IDLE — branch carries main and origin matches; an unattended run has nothing to do and may stop without a report" ;;
    EQUAL/missing|AHEAD/missing|EQUAL/behind|AHEAD/behind)
      say "NEXT: PUSH-ONLY — branch carries main; the only outstanding step is the push. Either run"
      say "      git push -u origin $BRANCH from a credentialed terminal, or authorize this repository for the"
      say "      cloud session's git proxy (its 'sources') and push a bundle from there — the VM has no credential"
      say "      and the cloud proxy returns 403 for unauthorized repositories (see the T075137Z report)." ;;
    */unchecked)
      say "NEXT: remote not checked (--no-remote); topology $TOPOLOGY" ;;
    *)
      say "NEXT: topology $TOPOLOGY, origin $REMOTE — read the lines above" ;;
  esac
fi
exit "$STATUS"
