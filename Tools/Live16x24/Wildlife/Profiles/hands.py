"""W20. The near pad closes last.

The far hand keeps its olive underside. The working hand has one
white pad and two pale aqua fingers. The chest pane and the pupils
retain their exact source colors in every drawing.
"""
from throat import _arm, _rows, _pose, _sheet, SAMPLES

# To the side the far hand reaches under the lip and stops before the
# bright one. Two clear rows separate them as the elbow folds.
_SIDE = """
  19:kkk
  18:klyyk
  16:kkmykylk
  15:kwalmylmk
  14:kwallasmkmk
  13:klmwrwrwawmml
  12:klmawrrhwmksl
  11:klaasawhawlsk
  11:klmssmlmssls.lk
  12:kslllmsk.slkwaaww
  13:ksmmk...slllaalk
  12:klmk.....ssslk
  11:klmk
  10:klmk
  10:klk
  8:kmlllak"""
_BRAKE = """
  18:kkk
  17:klyyk
  15:kkmykylk
  14:kwwalmylmk
  13:klallasmkmk
  12:klmlwrwrwawml
  11:klaaawrrhwsmk
  11:klmssawhawlsk
  12:ksllmmsssllk.klaw
  12:ksmmk...sllkwaaww
  11:klmk.....sssllaalk
  10:klmk.......ssslk
  10:klk
  8:kmlllak"""

# Raise the body between the two arms. One knee stays flexed clear
# of the silhouette on the left. Let daylight between the haunches.
_LIFT = """
  12:kkk...kkk
  11:kwylkkklywk
  11:kykylmlykyk
  11:klmkkkkkmlk
  10:klllawwwwalk
  10:klmlwrwrwlmk
  10:klllwrrhwllk
  10:klmlawhawlmk
  10:ksmlawalmkk
  9:klmsmlmsmlmlk
  8:klmkllslmlkkmk
  8:kllmkkmkkklmlmk
  9:klmlmkk.klmmmk
  11:kmlmk..kmmk
  12:kmmlk.kmlk
  11:klmlk..klmk
  10:klmk....klmk
  8:kmlllak..klallk"""
_HIGH = """
  13:mk..lw
  11:kmlk...klawk
  11:kmlk...kllak
  10:klmk......klk
  9:klmk......kllk
  8:klmk........slk
  8:klk.........slk
  8:klk........sllk
  8:kmlk......sllk
  9:kmlk.....sllk
  9:klmlk...sllk
  10:klmlk.sllk
  11:kmlk.sllsk"""
_PINCH = """
  11:klmk.klawk
  10:kmmmlkklalwk
  9:klmkk..kksslsk
  9:kmk.......slsk
  8:kmmk........slk
  8:klmk........slk
  8:klk........sllk
  8:klk.......sllk
  8:klmk.....sllk
  9:klmlk...sllk
  10:kmlk...sllsk
  11:kmlk.sllsk"""
_FOLD = """
  12:mlk.klaw
  10:kmmlk.klalk
  9:klmk....kallk
  9:kmk.......sllk
  8:kmk........sllk
  8:klk.........slk
  8:klmk.......sllk
  9:klmlk....sllsk
  10:kmlk...sllsk
  11:kmlk.sllsk"""
# Look down over the chest. Back feet are splayed behind the elbow.
_DOWN = """
  10:kkk.....kkk
  9:klmlkkkkklmlk
  9:kmklmaaamlkmk
  9:klkkkklkkkklk
  9:klkwylklywklk
  9:kmkykylkykklk
  9:klkmlkkkkmlmk
  10:kkllawwwalkk
  11:kmlwrwrwlmk
  11:kllwrrhwllk
  11:kmlawhawlmk
  10:klmsawalkmmk
  10:klmksmmkklmk
  9:klmlk...klmlk
  8:kmlllk...klallk"""
_PALMS = """
  9:klmk.......klmk
  8:klmk.........slk
  8:klk..........slk
  8:kmk..........slk
  8:kmk..........slk
  9:kmk........slsk
  9:klmk......slsk
  10:klmlk...klalk
  11:klmk..klalwk
  11:kmlk.klawk
  12:lk..klak"""
_PRESS = """
  9:kmmk......ksmk
  8:klmk.........slk
  8:kmk..........slk
  8:kmk..........slk
  8:klk..........slk
  9:klmk.......sllk
  9:kmlk......sllk
  10:klmlk...klalk
  10:kmmmlk.klalwk
  11:kllmkklawlk"""
# One long pushing leg and the other tucked at the hip. A dark divider
# separates the mouth and the red chambers. Nothing crosses the pane.
_ASCENT = """
  17:kkk
  16:klyyk
  13:kkkmykylk
  12:kwalmylmlk
  12:kwallasmkk
  11:klmawrwrwawk
  11:kllawrrhwmlk
  11:klaaawhawlk
  11:klmssmlmsk
  10:kmsllmlmsk
  9:klmmmlkklmk
  9:kmmllmk.kmlk
  10:klmlmk.kllmk
  11:klmmk..klmk
  12:klmk..kmlk
  10:klmlk...klk
  9:klk......klk
  9:kmk.....kmlk
  8:kmlllak..klalk"""
_DESCENT = """
  10:kkk
  9:kmlmk..kk
  9:klkmlkkmlk
  9:klkkmlmklmk
  10:klkmmmakmk
  10:klmkllaakk
  10:klkklwaalkkk
  10:klklllaaklyyk
  9:kmlkkmwmykyk
  9:klmlklmlymlk
  9:kmmlkmmlskkkk
  10:klmkkwrwrwlk
  10:klkkmwrrhwlk
  9:klmkkmawhawlk
  8:kmlllaksslalk
  16:kkk"""

def attacks(rest, original):
    pal = {k:rest.getpixel(xy) for k,xy in SAMPLES["glasspane_frog"].items()}

    def pose(y, data):
        return _pose(pal, y, data)

    def upper(edge, y):
        out = pose(y,edge)
        _rows(out,pal,12,_LIFT)
        return out

    def low(edge):
        out = pose(11,_DOWN)
        _rows(out,pal,19,edge)
        return out

    def angle(high, tip, y, arm, other):
        out = _sheet()
        # Both elbows frame the same leg. Keep the darker wrist inside
        # the corner on a crowded diagonal and tuck it below the chin
        # on the return.
        if high and y == 2:
            pull = int(arm[1] in ((22,15), (25,16)))
            x = 25 + (pull if arm[1][0] >= 24 else 0)
            other = ((14,16), (12,11), (16,8+pull), (x-3,7), (x,5))
            fingers = f"{x}:kla {x-1}:kmlak {x-2}:kmmlk {x-3}:kmlk"
        elif not high and y == 26:
            x = 23 if arm[1][0] < 24 else 25
            other = ((14,19), (15,23), (20,24), (x-2,25), (x,27))
            fingers = f"{x-2}:kmlk {x-1}:kmlk {x}:kmalk {x+1}:kla"
        else:
            fingers = "10:mlk 9:kmmm 10:mlk" if high else "13:mlk 12:kmmm 13:mlk"
        _arm(out,pal,other,"k","m",(),("m",other[-1][1]-1,fingers))
        _rows(out,pal,11 if high else 10,_ASCENT if high else _DESCENT)
        return _arm(out,pal,arm,"s","l",(),("a",y,tip))

    sky = ((12,16),(9,13),(11,8))
    bank = ((14,20),(11,19),(14,16))
    out = dict(enumerate(original))
    out.update({
        0: pose(12,_SIDE), 1: pose(14,_BRAKE),
        4: rest.copy(), 12: rest.copy(),
        7: upper(_HIGH,2), 9: upper(_PINCH,3),
        8: low(_PALMS), 18: low(_PRESS),
        10: angle(True,"28:awk 26:klalk 25:kalaak 24:klalk 23:klak",2,
                  ((20,17),(21,14),(22,9),(25,5),(28,3)),sky),
        20: angle(True,"27:lawk 26:klalk 25:kalllk 24:kllk 23:klak",2,
                  ((20,17),(22,15),(21,10),(24,6),(28,3)),sky),
        21: angle(True,"28:awk 26:klalk 26:klaak 26:slsk 26:slsk",2,
                  ((20,17),(26,14),(28,9),(27,6),(28,3)),sky),
        23: angle(True,"27:lawk 25:klallk 25:klalk 25:klsk 25:slsk",2,
                  ((20,17),(25,16),(27,10),(26,6),(28,3)),sky),
        11: angle(False,"23:klaak 24:klaaak 25:klalwk 27:lalw 28:kwk",26,
                  ((19,22),(22,23),(22,25),(25,28),(28,29)),bank),
        19: angle(False,"23:klak 24:klalk 24:klaalwk 25:klalwk 28:alk",26,
                  ((19,22),(21,24),(22,26),(25,28),(28,29)),bank),
        22: angle(False,"27:slk 27:klak 26:klawk 26:kalwk 28:alk",26,
                  ((19,22),(24,21),(28,23),(28,28)),bank),
        24: angle(False,"27:slk 26:klalk 25:klalwk 26:kalwk 28:alk",26,
                  ((19,22),(24,23),(27,22),(28,28)),bank),
        13: original[6].copy(),
        14: upper(_FOLD,7), 15: upper(_FOLD,9),
        16: pose(11,_DOWN), 17: pose(10,_DOWN),
        25: upper(_FOLD,6), 26: pose(13,_DOWN),
        27: angle(True,"19:lk 18:klawlk 19:lalk 20:slk",7,
                  ((19,17),(22,15),(21,9)),sky),
        28: angle(False,"20:sk 19:klalk 20:lak 21:lk",23,
                  ((19,22),(21,22),(21,25)),((14,20),(11,19),(14,16))),
    })
    # Tuck the shins on the release instead of moving the body.
    for i in (14,15,25,27):
        im = out[i]
        im.paste((0,0,0,0),(8,24,24,30))
        _rows(im,pal,24,"10:klmlk..klmlk 11:kmlk..kmlk 10:klmk....klmk 8:kmlllak..klallk")
    for i in (13,16,17):
        im = out[i]
        im.paste((0,0,0,0),(8,24,24,28))
        _rows(im,pal,24,"10:klmk....klmk 9:klmlk...klmlk 8:kmlllk....klall")
    return out
