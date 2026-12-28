#!/bin/bash
set -euo pipefail
export PATH=/usr/bin:/bin
cd /opt/baybay/releases
umask 022
exec 9>.lock
flock -w 60 9
[[ ${SSH_ORIGINAL_COMMAND:-} =~ ^deploy\ ([a-f0-9]{40})\ ([a-f0-9]{64})$ ]] || exit 2
rev=${BASH_REMATCH[1]}
sha=${BASH_REMATCH[2]}
tmp=$(mktemp -d ./incoming.XXXXXXXX)
trap 'rm -f "$tmp/server" "$tmp/revision.env"; rmdir "$tmp" 2>/dev/null || true' EXIT
timeout 90 head -c 33554433 >"$tmp/server"
test "$(stat -c%s "$tmp/server")" -le 33554432
echo "$sha  $tmp/server" | sha256sum --check --status
test "$(timeout 20 git ls-remote https://github.com/HGKhanhVy/bay-bay.git refs/heads/main | cut -f1)" = "$rev"
chmod 755 "$tmp" "$tmp/server"
printf 'BAYBAY_REVISION=%s\n' "$rev" >"$tmp/revision.env"
prev=$(readlink live)
[[ "$prev" =~ ^release-[a-zA-Z0-9.]+$ ]]
new="release-${rev}.$(date +%s)"
mv -T "$tmp" "$new"
switch_release() {
    ln -sfn "$1" next
    mv -Tf next live
    sudo -n /usr/bin/systemctl restart baybay.service
}
if switch_release "$new"; then
  for i in {1..40}; do
    if curl -fs --max-time 2 http://127.0.0.1:18080/api/health | python3 -c 'import json,sys; d=json.load(sys.stdin);sys.exit(not(d["ok"] and d["db"]=="mongodb" and d["revision"]==sys.argv[1]))' "$rev" 2>/dev/null; then
      echo "Bay Bay API healthy $rev"
      for old in release-*; do
        [[ "$old" == "$prev" || "$old" == "$new" || ! -d "$old" ]] && continue
        rm -f -- "$old/server" "$old/revision.env"
        rmdir -- "$old" || true
      done
      exit 0
    fi
    sleep 1
  done
fi
echo "Health check failed, restoring previous release" >&2
switch_release "$prev"
exit 1
