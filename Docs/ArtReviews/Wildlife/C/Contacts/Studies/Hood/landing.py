"""Joined contact and release for the three native W15 bodies, CR5 take 0."""
# All coordinates are 32 × 32 source pixels before the gameplay transform.
# The final row stays clear. The dark bottom edge closes under both cheeks.
SOUTH = (7, 17,
    "...........###./"
    "..###.....#glg#/"
    ".#glg#####g#sg#/"
    "#lgs#glfflg#gs#/"
    "#gs#glmllmlggg#/"
    "#gg#glgggglg#g#/"
    "#sg#lggllggl#l#/"
    "#llggglggglgl#./"
    "m#lgggggggggg#m/"
    "..#glggggglg#../"
    "..#lg######gl#./"
    "..#ghhwwwwhhg#./"
    "...#gchhhhcg#../"
    "....########...")

# The web folds back behind the forward eye. Turn the chin under the eyes.
# The two blank corners leave room for actors on the intervening squares.
DIAGONAL = (2, 16,
    "..............###/"
    "............##lmg#/"
    "...........#glggg#/"
    "...........#gg#lg#/"
    "..........#lg#ggs#/"
    ".........#glggs#m#m/"
    "........#fgs#/"
    "..####ggmffg/"
    ".#lgg#ggllg/"
    "#gglg#glmgg/"
    "#lggggggg#/"
    "m#gggg###g/"
    ".#lg##hhcg/"
    ".#ghwwhc#/"
    "..######")
TURN = (".###/#mhg/##wh/#o#o", ".###/#ww#/#w##/#ggg")

# Bend the knees again as the chin lifts. The mouth stays closed.
LIFT = (8, 15,
    ".........####../"
    "..####..#glfg#./"
    ".#glgg##gl#gs#./"
    "#gg#lglffgglg#./"
    "#lg#sggllgs#g#./"
    "#sggggggggg#lg#/"
    "#lgggglggggggl#/"
    "m#lgggggggglg#m/"
    ".#sgl######lg#./"
    "..#ghhwwwhhg#../"
    "...#gchhhcg#.../"
    "....#######....")
FOLD = (8, 14,
    ".........####../"
    ".......##glmg#./"
    "......#gllgglg#/"
    ".....#ggg#glgs#/"
    "...##ggglgg#lg#/"
    "..#lggffgg#gl#./"
    ".#llgggggsg#m#m/"
    "#lgmgggggggs#../"
    "#gglggg###lg#../"
    "#lgg###hhcg#.../"
    ".#ghwwhhg##..../"
    "..#######......")

def frames(art, name, body, take=0):
    """Pass the project's waders module and an unmodified centered 32 × 32 body."""
    result = art.frames(name, body, take)
    if take or name not in ("Reedfrog", "Reedfrog-Marsh", "Reedfrog-Marsh-Night"):
        return result
    local = body.getpixel((11, 15))[3] == 255
    ink = art._palette(body, art._SODDEN if local else art._COMMON)
    eye = art._EYES["bank"][int(not local)]
    near = TURN[int(not local)]
    result[8] = art._paint(ink, SOUTH, (9, 22, eye), (15, 22, eye))
    result[11] = art._paint(ink, DIAGONAL, (9, 22, near), (3, 23, eye))
    result[18] = art._paint(ink, LIFT, (10, 18, eye), (16, 18, eye))
    result[19] = art._paint(ink, FOLD, (8, 18, eye), (14, 16, eye))
    return result
