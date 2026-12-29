set -eu
tmp=$(mktemp -d "$PWD/chromeXXXX")
'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome' --headless --disable-gpu --disable-extensions --disable-background-networking --no-first-run --no-default-browser-check --hide-scrollbars --user-data-dir="$tmp" --window-size=1094,316 --force-device-scale-factor=1 --screenshot="$PWD/Walking.png" "file://$PWD/walk.html" >walk.log 2>&1
