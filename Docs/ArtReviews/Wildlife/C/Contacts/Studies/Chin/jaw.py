"""Optional CR2 side and downward jaw poses. The caller supplies waders."""
CHEEK = {
    'seal': ('....#glmmgglg#/....#lgg#gggls#/.#llgggglg##gg#/#lgg######clg#/'
             'chhhcchwwhhlg#/.#chhwwwccglg#/...#gcccglg#/.....####'),
    'bite': ('....#glmmgglg#/..##llgg#ggggs#/#lgg######clg#/chhhcchwwhhg#/'
             '..#hhwwcclg#/....#cclg#/.....####'),
}
LOW = ('..#lmmffggg#/#llggggggll#/#gggggglggs#/#lggg##ggg#/#lg######g#/'
       '#ghhwwwwhg#/.#lhhwwhc#/..#hchcl#/...cchh#')
DROP = ('......#gllgggg/...#llgggggg#/..#lggggggg#/..#lgggg##/'
        '.#lggg###/.#gg#chwh/#gg#hwwc/gl#hwhc/chhwc#')
PLUCK = ('..#lffgggg#/.#lggggglg#/#ggggggggs#/#lggg##ggs#/#lg######g#/'
         '#ghhwwwhg#/.#hhwwhc#/.#hhccl#/..#chh#')
ANGLE = ('.....#mggggg#/....#glg#glg#/...#llggggg#/..#gggg##/.#lgg###/#gg##hc#/'
         '#g#hww#/#lhwhh#/..hh#')


def frames(art, name, body, take=0, side=True, south=True, diagonal=True):
    """Preserve all other poses. Disable any pair independently for review."""
    out = art.frames(name, body, take)
    if take or not name.startswith('Reedfrog'):
        return out
    local = body.getpixel((11, 15))[3] == 255
    ink = art._palette(body, art._SODDEN if local else art._COMMON)
    eye = art._EYES['bank'][int(not local)]
    far = art._EYES['far'][int(not local)]
    leg, trunk, hand = art._HAUNCH, art._FLANK, art._WRIST

    if side:
        for k, (y, b, jaw, knee, flank, arm) in enumerate((
                (15, 13, 'seal', 'push', 'lunge', 'reach'),
                (17, 12, 'bite', 'bunch', 'roll', 'land'))):
            out[k] = art._paint(ink, leg[knee], trunk[flank], hand[arm],
                                (3, y, CHEEK[jaw]), (8, y-3, far), (b, y-3, eye))
            if not local:
                # Join the cream glints to a brow without moving either eye.
                for x, v, c in ((8, y-1, '#'), (10, y-1, 'g'), (11, y-1, '#'),
                                (b, y-2, '#'), (b+3, y-2, '#')):
                    out[k].putpixel((x, v), ink[c])
    if south:
        out[8] = art._paint(ink, leg['lower'], trunk['descend'], (9, 21, LOW),
                            (9, 18, eye), (15, 18, eye))
        out[18] = art._short(art._paint(ink, leg['lower'], trunk['descend'],
                                       hand['knot'], (9, 17, PLUCK),
                                       (9, 14, eye), (15, 14, eye)), 8)
    if diagonal:
        # Cover the old cheek highlight when both ridges turn toward the hood.
        out[11] = art._paint(ink, leg['knee'], trunk['slope'], hand['knot'],
                             (11, 19, '#glggg#/#gggggs#'), (4, 21, DROP),
                             (10, 21, eye), (14, 18, eye))
        out[19] = art._short(art._paint(ink, leg['knee'], trunk['slope'],
                                       hand['knot'], (8, 17, ANGLE),
                                       (10, 14, eye), (15, 12, eye)), 8)
    return out
