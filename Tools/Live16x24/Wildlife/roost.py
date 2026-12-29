"""Cave bat, from the first heel reaching the roof to the push away.

Whole pixels for the folding membranes and the suspended face. The toes
stay planted from frame 11 until frame 25. The old rotating silver tips
looked like a second pair of eyes when the real ones closed.
"""

from PIL import Image

PALETTE = {
    "#": (25, 29, 28),
    "x": (46, 46, 51),
    "-": (78, 78, 86),
    "^": (107, 96, 118),
    "p": (158, 112, 130),
    "v": (192, 134, 133),
    "*": (204, 169, 149),
    "R": (238, 91, 58),
    "r": (205, 66, 46),
}

# The nearer foot hooks first. Bank out of the pose over the same wing.
REACH = (
    "........##......",
    ".........#..##..",
    "........#-##-#..",
    ".......#-xx-#...",
    ".....##-xx-x##..",
    "....#^-xxx-xx#..",
    "...#-xx####x-#..",
    "..#-###pv##-^#..",
    ".#^-#r#**#-##...",
    ".####-##R##.....",
    "...#pp#x-x#.....",
    "..#vp####pv#....",
    "..##....#pp#....",
    "..#......#p#....",
    ".........##.....",
)
HOOKS = (
    ".....##.##......",
    "......#..#......",
    "......#--#......",
)
OPEN = (
    "....##-xx-##....",
    "..##-xxxxxx-##..",
    ".#^-x#----#x-^#.",
    "#-xx##xxxx##xx-#",
    "####.######.####",
)
FOLD = (
    ".....#-xx-#.....",
    "....#^-xxx-#....",
    "...#-xxxxxx-#...",
    "..#-xx####xx-#..",
    "..#^-#xxxx#-^#..",
    "...##########...",
)
WRAP = (
    ".....#-xx-#.....",
    ".....#^xx-#.....",
    "....#-x^xx-#....",
    "....#xxx^x^#....",
    "....#-x##^-#....",
    ".....######.....",
)
ALERT = (
    ".....#p**p#.....",
    "....##r##R##....",
    "....##-xx-##....",
)
ASLEEP = (
    ".....#p**p#.....",
    "....########....",
    "....##-xx-##....",
)
EARS = (
    "....#^####^#....",
    "...#pv#..#vp#...",
    "...#p#....#p#...",
    "...##......##...",
    "...#........#...",
)
EASE = (
    "....#^####^#....",
    "...#pv#..#vp#...",
    "..#pp#....#p#...",
    "..###......##...",
    "..#.........#...",
)
REST = (
    "....#^####^#....",
    "...#pv#..#vp#...",
    "..#pp#....#pp#..",
    "..###......#p#..",
    "..#.........##..",
)


def hanging(frame):
    if frame in (10, 26):
        pose = REACH
    else:
        wings = OPEN if frame in (11, 25) else FOLD if frame in (12, 24) else WRAP
        face = ASLEEP if 16 <= frame <= 23 else ALERT
        ears = REST if 18 <= frame <= 21 else EASE if 17 <= frame <= 22 else EARS
        pose = HOOKS + wings + face + ears
    image = Image.new("RGBA", (32, 32))
    for y, row in enumerate(pose, 6):
        for x, mark in enumerate(row, 8):
            if mark != ".":
                image.putpixel((x, y), PALETTE[mark])
    return image
