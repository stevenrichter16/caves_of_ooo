"""Optional local patch for the horizontal Reedfrog contact.

Pass the existing waders module and its ordinary frame inputs to frames().
Take zero only. No overrides or mutations to the original stamp tables.
"""
FOLD = (
    '....#glmmgglg#/....#lgg#gggls#/..#llggglgggg#/#lggg#####ggg#/..#ghhwwhclg#/.....#hwhclg#/.....#cclg#/......###',
    '....#glmmgglg#/....#lgg#ggggs#/#llgllgglgggg#/..#g######lg#/....#hhwwclg#/.....#cclg#/.....####',
    '...#glmmgglg#/.#lgg#gggggs#/#llggggglggg#/#lg######gg#/.#hwwhhclg#/..#hwclg#/...#clg#/....###',
    '...#glmmgglg#/.#lgg#gggggs#/#llggglggggg#/#lg######gg#/.#hhwwhclg#/..#cclg##',
)
# Rounded shoulders on the same lip contour. The pressure cel keeps a
# larger warm patch behind the pack. Both misses retain the first drawing.
GUARD = (
    '....#glmmgglg#/....#lgg#gggls#/.#llgggglgggg#/#lggg#####ggg#/.#g#hhwwhclg#/...#chwhclg#/.....#cclg#/......###',
    '....#glmmgglg#/..##llgg#ggggs#/#llgllgglgggg#/.#gg######lg#/...#hhwwcclg#/....#hcclg#/.....####',
    FOLD[2],
    FOLD[3],
)
POSES = {
    0: (3, 15, 5, 10, 'lunge', 'push', 'reach'),
    1: (3, 17, 5, 9, 'roll', 'bunch', 'land'),
    5: (9, 14, 2, 6, 'sit', 'fold', 'draw'),
    6: (9, 17, 2, 6, 'tight', 'hug', 'wrist'),
}


def frames(art, name, rest, take=0, cheeks=FOLD):
    output = art.frames(name, rest, take)
    if take or not name.startswith('Reedfrog'):
        return output
    local = rest.getpixel((11, 15))[3] == 255
    ink = art._palette(rest, art._SODDEN if local else art._COMMON)
    for (cell, pose), cheek in zip(POSES.items(), cheeks, strict=True):
        x, y, far, near, flank, knee, wrist = pose
        cel = art._paint(
            ink, art._HAUNCH[knee], art._FLANK[flank], art._WRIST[wrist],
            (x, y, cheek),
            (x+far, y-3, art._EYES['far'][int(not local)]),
            (x+near, y-3, art._EYES['bank'][int(not local)]),
        )
        output[cell] = art._short(cel) if cell in (5, 6) else cel
    return output
