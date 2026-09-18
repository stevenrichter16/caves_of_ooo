#!/usr/bin/env bash
# cloud_push_probe.sh — cheap, read-only probe: can THIS host push to origin?
#
# Why
#   The 07:51 UTC run carried a 1.09 GB bundle to the cloud sandbox only to learn that the
#   sandbox's git proxy refuses to push to this repository (HTTP 403, "not in this session's
#   authorized repository set"). This probe answers the same question in seconds and ~9 MB,
#   without transferring the branch: a blobless, depth-1, no-checkout clone plus a push
#   --dry-run. A dry run negotiates with the receive-pack service (so it exercises the
#   credential) but sends no objects and changes nothing on origin.
#
# Usage (from any host with network to github.com; the cloud sandbox's Bash is the target)
#   Tools/Release/cloud_push_probe.sh [REMOTE_URL]
#
# Exit codes
#   0  push authorized — proceed with the bundle-in-300-MB-pieces route (T075137Z report §2)
#   3  push refused (403 / credential missing) — push remains manual; do not transfer the bundle
#   4  environment error (no git, clone failed)
set -u
URL="${1:-https://github.com/stevenrichter16/caves_of_ooo.git}"
command -v git >/dev/null 2>&1 || { echo "git not found" >&2; exit 4; }
tmp="$(mktemp -d 2>/dev/null || mktemp -d -t rcprobe)"
trap 'rm -rf "$tmp"' EXIT
echo "cloud push probe — $(date -u +%Y-%m-%dT%H:%M:%SZ) — $URL"
if ! GIT_TERMINAL_PROMPT=0 git clone --quiet --depth=1 --filter=blob:none --no-checkout "$URL" "$tmp/probe" 2>"$tmp/clone.err"; then
  echo "clone failed (read access?):"; sed 's/^/  /' "$tmp/clone.err"; exit 4
fi
out="$(cd "$tmp/probe" && GIT_TERMINAL_PROMPT=0 git push --dry-run origin HEAD:refs/heads/release-candidate-probe 2>&1)"
rc=$?
printf '%s\n' "$out" | sed 's/^/  /'
if [ $rc -eq 0 ]; then
  echo "RESULT: push AUTHORIZED from this host (dry run only; nothing was pushed) — exit 0"
  exit 0
fi
if printf '%s' "$out" | grep -qiE '403|not in this session|authorized repository|could not read Username|Authentication failed'; then
  echo "RESULT: push REFUSED from this host — leave the push manual; do not transfer the bundle — exit 3"
  exit 3
fi
echo "RESULT: push failed for another reason (see above) — exit 3"
exit 3
