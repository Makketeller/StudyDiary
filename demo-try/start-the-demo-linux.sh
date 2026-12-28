#!/usr/bin/env bash
# Opens Inse with a made-up diary. It never reads or changes your own:
# this one Inse is told to keep its data in a folder of the demo's.
# Everything in that folder is made anew each time, with dates counted from today.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd)
demo=${TMPDIR:-/tmp}/inse-demo-$(id -u)
data=$demo/studydiary

say() { echo "$1"; if command -v notify-send >/dev/null; then notify-send "Inse demo" "$1" || true; fi; }
is_new_enough() { [ -f "$1" ] && grep -aqE '(^|[^0-9.])[1-9][0-9]*\.[0-9]+\.[0-9]+\+[0-9a-f]{40}' "$1"; }

find_inse() {
  local menu=${XDG_DATA_HOME:-$HOME/.local/share}/applications/studydiary.desktop place
  {
    [ $# -gt 0 ] && echo "$1"
    echo "$here/Inse"
    for running in $(pgrep -x Inse || true); do readlink "/proc/$running/exe" || true; done
    [ -f "$menu" ] && sed -n 's/^TryExec=//p' "$menu"
    find "$HOME/.local/bin" "$HOME/Applications" "$HOME/Downloads" -maxdepth 3 -type f -name 'Inse*' 2>/dev/null || true
  } | while IFS= read -r place; do
    if is_new_enough "$place"; then echo "$place"; break; fi
  done
}

inse=$(find_inse "$@" || true)
if [ -z "$inse" ]; then
  say 'I could not find Inse 1.0 or newer. Put the file Inse in the same folder as this one, and try again.'
  exit 1
fi
if pgrep -x Inse >/dev/null && for running in $(pgrep -x Inse); do
     tr '\0' '\n' 2>/dev/null < "/proc/$running/environ" | grep -qxF "XDG_DATA_HOME=$demo" && break; false; done; then
  say 'The demo is already open. Close that window first, and try again.'
  exit 1
fi

rm -rf -- "$demo"
mkdir -p "$demo"
cp -r "$here/files/diary" "$data"
paste -d' ' <(seq 0 800) <(seq 0 800 | sed 's/.*/12:00 today - & days/' | date -f - +%F) \
  | sed 's|\(.*\) \(.*\)|s/@D-\1@/\2/g|' > "$demo/dates.sed"
sed -i -f "$demo/dates.sed" "$data/profiles/default/payload.json"
rm "$demo/dates.sed"
[ -x "$inse" ] || chmod +x "$inse"
XDG_DATA_HOME=$demo nohup "$inse" >/dev/null 2>&1 &
