"""Private W11 contrast test. Never changes the resting sprite or a field form."""
import coils

def _pigment(v):
    return (*bytes.fromhex(v), 255)


def frames(name, body, take=0):
    cels = coils.frames(name, body, take)
    if name != "Viper":
        return cels
    source = coils._inks("grass", body)
    # Keep the olive midtone on the outside of the hook. Separate the
    # lit side of the throat from the skyward brow and shadowed jaw.
    shade = _pigment("263932")
    leaf = _pigment("92a656")
    throat = _pigment("c9c572")
    amber = _pigment("ffab3f")
    tooth = _pigment("ffedb0")
    for i, cel in enumerate(cels):
        floor = {7: 24, 8: 18, 10: 25, 11: 17}.get(i, 21)
        source_cel = cel.copy()
        for y in range(1, 31):
            for x in range(1, 31):
                value = source_cel.getpixel((x,y))
                if not value[3]:
                    continue
                if value == source["e"]:
                    # Split the warm eye from the exposed tooth by its
                    # position along the head. The two front eyes stay amber.
                    neighbors = [source_cel.getpixel((x+u, y+v))
                                 for u in (-1,0,1) for v in (-1,0,1) if u or v]
                    fang = source["e"] in neighbors and i != 12
                    cel.putpixel((x, y), tooth if fang else amber)
                elif value == source["b"]:
                    cel.putpixel((x, y), shade)
                elif value == source["d"] and y < floor:
                    interior = source_cel.getpixel((x-1, y))[3] == 0
                    cel.putpixel((x, y), throat if interior else leaf)
                elif value == source["c"] and source_cel.getpixel((x, y+1))[3] == 0:
                    cel.putpixel((x, y), shade)
    return cels
