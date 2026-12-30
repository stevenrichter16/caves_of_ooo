"""Standalone W19 Peat Works proposal. D5 palette, native size, existing take 0.
No project, image or file operations on import. See README.md for source studies.
"""
MARSH_ROWS = ("................",) * 8 + (
    "......####.###..",
    ".....#gyfy#gyy#.",
    "....#ooy#ogoy#o#",
    "..##grry#oroy#r#",
    ".#ygooorrroyyog#",
    ".#gorrogyyffyyg#",
    "#oggooyf######f#",
    "#orbyo#f##kk##..",
    "#or#go#kk#####..",
    ".#r#go#kddk###.#",
    ".#g#ro#rroygyyf#",
    ".#o#rrogyyfffy#.",
    "..#ro##orr####..",
    ".#go#.#gr#.#r#..",
    "#gyo#.#gy#.#gy#.",
    "................",
)
MARSH_MARKS = {
    "pupil": (8,10), "far_pupil": (13,10), "snout": (15,12),
    "jaw": (6,15), "upper_lip": (14,14), "lower_lip": (13,19),
    "shoulder": (5,15), "wrist": (8,21), "near_web": (8,22),
    "far_web": (12,22), "hock": (3,21), "rear_web": (2,22),
    "dorsal_plate": (5,11),
}

# The strike palette in maw.py maps g to regional y and s to regional g.
# Each run below uses that strike palette and top-left 16×24 coordinates.
# Only affect take 0 of maw_toad_marsh. Do not call for the brown body.
MARSH_INK = (
    ((7,8,'gs'),(5,11,'gs'),(11,18,'ddoosg')),   # SHEAR
    ((7,9,'gs'),(5,11,'gs'),(13,18,'gg')),       # CLAMP
    ((11,18,'gf'),),                              # DRAW
    ((10,18,'gg'),),                              # RECOIL
    ((9,19,'gffgs'),),                            # SETTLE
    ((8,11,'s'),(11,19,'gf')),                    # SHORT
    ((11,18,'g'),),                               # CLOSE
    ((10,6,'gs'),(5,11,'gs'),(15,16,'gg')),      # REAR
    ((8,9,'gs'),(5,12,'gs'),(11,19,'ddroosg')),  # FALL
    ((7,9,'gs'),(5,13,'gs'),(13,17,'gg')),       # UP
)

def marsh_ink(cels, rest, ink):
    """Pass the selected list of ten cels, centered 32px rest and COLORS[1]."""
    def place(index, left, top, inks):
        for x,key in enumerate(inks,left):
            assert cels[index].getpixel((8+x,4+top))[3]
            cels[index].putpixel((8+x,4+top),(*ink[key],255))

    # The old settle paints over A4's chin at y=20. Carry the glint on y=19.
    cels[4] = rest.copy()
    for i, marks in enumerate(MARSH_INK):
        for left,top,keys in marks:
            place(i,left,top,keys)
        place(i,2,22,'g')
        place(i,8,22,'g')
    # Fold each tall highlight down to a single glint. Color the old lower
    # pupil as cheek, so the vertical dark slit stays two pixels tall.
    for i,x1,x2,y in ((2,8,12,10),(3,7,11,10),(5,7,12,10),(6,8,12,11)):
        for x in (x1,x2):
            place(i,x,y,'#')
            place(i,x,y+1,'#')
            old_x = x - int(i == 5 and x == x1)
            place(i,old_x,y+2,'o')
            place(i,old_x,y+3,'r')
    return cels
