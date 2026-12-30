#!/bin/bash
# Input must be normal, 1280 by 800, single-native-pixel gameplay captures
# with COO_READ=1. Crop only the HUD, never rescale the world.
set -euo pipefail
dir=$1
out=$2
mkdir -p "$out"
test -f "$dir/done"
take() {
    local src="$dir/$2.png"
    test "$(magick identify -ping -format '%wx%h' "$src")" = "1280x800"
    magick "$src" -crop 940x600+0+40 +repage -colorspace Gray "$out/$1.png"
}
take A view05
take B view04
take C close
take D view06
take E view02
take F view01
take G night
take H view08
take I view09
take J view10
take K shade
take L vault
