"""Silver spaces between the clouds, in four spare bits of the sky atlas.
The independent star field lies still while the lit edge passes over it.
"""
from ink import np, proof, color, palette

MOON = palette('091523 142d49 294867 476981 7b9bab a1c7cc d5e3dd')

def sketches(folder):
    # Try a crescent, descending fragments, an oblique opening, sparse
    # knots, a low ragged lip and an uneven arch. Develop three in values.
    y,x = np.indices((62,124))
    rim = np.hypot(x-59,y-26)
    c = np.maximum(0,1-abs(x-60)/50)
    arc = 10+.006*(x-56)**2
    shapes = [
        (rim < 23) & (np.hypot(x-65,y-19)>25),
        ((abs(x-67-5*np.sin(.9*y)) < y*.34+1) & (y%7<3) & (y>8) & (y<59)),
        ((abs(y-47+x*.32)<np.clip(5*np.sin(x*.15)+3*np.cos(x*.062)+8,3,17))),
        ((np.hypot(x-45,y-33)<9)|(np.hypot(x-71,y-20)<6)|(np.hypot(x-84,y-28)<4)),
        (abs(y-34+np.sin(.12*x)*5)<1+9*c) & (y%6!=4),
        (abs(y-arc)<1+c*9+2*np.cos(x*.4))
    ]
    ink = palette('0b1a23 d6e6dc')
    proof(folder/'Six.png',ink[np.vstack([np.hstack([np.pad(a,2) for a in row])
                for row in (shapes[:3],shapes[3:])]).astype(int)],3)
    rng = np.random.default_rng(404)
    plates=[]
    for index in (1,2,3):
        m = shapes[index]
        faint = np.roll(m,6,0)|np.roll(m,-3,0)
        f = rng.random(m.shape)
        value = .03+.21*faint+.37*m+.19*(m&(f>.95))
        depth = .06+.05*np.cos(.31*y+.19*x)+faint*.08
        strength = np.where(f>.95,.95,.23*f)
        brush = depth + strength*m + (f>.994)*.34
        if index == 1:
            brush += m*(.21+.29*np.cos(1.03*y))
        else:
            brush += .12*(np.roll(m,1,0)&m)*np.cos(.2*x)
            brush += np.roll(strength*m,-1,1)*.36
        plates.append(np.vstack((color(value,MOON),color(brush,MOON))))
    proof(folder/'Three.png',np.hstack(plates),3)

def stars(sky, folder):
    sketches(folder)
    w,h = sky.x.shape[1],sky.y.shape[0]
    rng = np.random.default_rng(32770)
    # A torn stream with long stretches of near black. Wind moves these
    # pixels horizontally in play. Never outline the edge of the field.
    axis = 313+57*np.sin((sky.x-622)*np.pi*2/w) - 17*np.sin((sky.x-594)*np.pi*6/w)
    axis = axis + 17*sky.noise(86,60)+6*sky.noise(34,17)
    v = (sky.y-axis+h*.5)%h-h*.5
    t = (1.12+.21*sky.noise(140,75)+.60*sky.noise(47,23)+
         .41*sky.noise(18,7)+.33*sky.noise(7,3)+.22*sky.noise(3,1))
    gloom = sky.noise(111,48)
    d = np.exp(-np.square(v*.023)) * np.maximum(.2,1+.44*gloom)
    gaps = np.exp(-np.square((v-11*sky.noise(33,9)-6)*.088))
    field = d*np.maximum(0,t-.69*gaps)
    light = np.minimum(6.4,field*3.75)
    # No cross-shaped points, isolated circles or other collectible signs.
    # Hand-build differing combinations of tiny horizontal clusters.
    for i in range(4350):
        x,y = rng.integers(w),rng.integers(h)
        if i>=980 and field[y,x] < rng.uniform(.02,1.6):continue
        power = rng.choice((4,5,7,10,14),p=(.24,.31,.26,.13,.06))
        for dx,dy,scale in ((0,0,1),(-1,0,.70),(1,0,.47),(-2,0,.21),(2,0,.13),
                            (0,-1,.16),(0,1,.14),(-1,2,.19)):
            if scale<.56 and power<6:continue
            at = ((y+dy)%h,(x+dx)%w)
            light[at] = max(light[at],power*scale)
    plane = np.rint(np.clip(light,0,15)).astype(np.uint8)
    proof(folder/'Still.png',color(plane[::-1]/15,MOON))
    return plane
