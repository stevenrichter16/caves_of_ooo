import { mix, point, abs, max, round, sqrt, hypot, sin, PI, dot, box, oval, stroke, path, curve,
  ink, butter, gold, plum, poppy, red, flower, shell } from './pixels.mjs'

const rose = {
  shade: 0x914139, skin: 0xe7824f, lit: 0xffbe77, hair: 0x611f39, glint: 0xa63242,
  fold: 0x791635, sash: red, light: poppy, wrap: shell
}
const tide = {
  shade: 0x612e32, skin: 0xb55e3e, lit: 0xeb9256, hair: 0x23213a, glint: 0x4a4669,
  fold: 0x144451, sash: 0x0d887d, light: 0x55d6af, wrap: 0x8ee4bc
}

// Coordinates for toes, pelvis, shoulders, gaze and both wrists are
// independent. Positive local x points towards the other dancer.
export function figure(second, x, y, t) {
  return {
    second, c: second ? tide : rose, f: second ? -1 : 1, x, y, ground:y,
    walk:0, drop:0, lean:0, nod:0, look:0, turn:0, back:false, fan:0,
    knee:0, wide:0, raise:0, rear:0, kick:0, belly:0, reach:0,
    blink: abs(t - (second ? .72 : .32)) < .022,
    breath: .32 * sin(t * 2 * PI) * (second ? -1 : 1),
    at(dx, dy) { return [this.x + this.f * dx, this.y + dy] },
    get hip() { return this.at(this.walk, 7 - this.drop) },
    get chest() { return this.at(this.walk + this.lean, 12 - this.drop - abs(this.lean) * .34 + this.breath) },
    get face() { return [this.chest[0] + this.f * this.look, this.chest[1] + 4.3 - this.nod] },
    get hand() { return this.near || [this.chest[0] - this.f * 2, this.chest[1] - 5] },
    get other() { return this.far || [this.chest[0] + this.f * 3, this.chest[1] - 4] }
  }
}

export function shadow(a) {
  let span = max(2, 5.8 - (a.y - a.ground) * .27)
  oval(a.x, a.ground - .85, span + 1, 1.35, 0x27112c, 65)
  oval(a.x, a.ground - .85, span, 1, ink, 94)
}

function foot(a, far) {
  let { c, f } = a
  let [px, py] = a.hip
  let end = far ? a.at(2 + a.wide + a.kick, a.raise) : a.at(-2 - a.wide, a.rear)
  let knee = point(a.hip, end, .50)
  knee[0] += f * ((far ? .8 : -.2) + a.knee + a.drop * (far ? .84 : .38) + (far ? a.raise : a.rear) * .52)
  let [x, y] = end
  let leg = [[px,py], knee, [x,y+1], [x+f,y]]
  path(leg, ink, 1.5)
  path(leg, far ? c.shade : c.skin)
  stroke([x,y+1], [x+f,y], c.lit)
  dot(x, y+2, far ? gold : butter)
  dot(knee[0], knee[1], far ? c.skin : c.lit)
}

function arm(a, far) {
  let { f, c } = a
  const wrist = far ? a.other : a.hand
  const start = [a.chest[0] + f * (far ? 1.2 : -1.6), a.chest[1] - .35]
  const mid = point(start, wrist, .5)
  const dx = wrist[0] - start[0], dy = wrist[1] - start[1]
  const d = max(1, hypot(dx, dy))
  const bend = sqrt(max(0, 3.35 ** 2 - .25 * d * d))
  // Choose the elbow on the outside of the rib cage. For a forward
  // reach the bent elbow hangs underneath the two wrists.
  const side = ((far && dx*f < 1) ? 1 : -1) * f
  const elbow = [mid[0] - side * bend * dy/d, mid[1] + side * bend * dx/d]
  const bones = [start, elbow, wrist]
  path(bones, ink, 1.6)
  path(bones, far ? c.shade : c.skin, .97)
  path(bones, far ? c.skin : c.lit, .7)
  stroke(point(start,elbow,.24), point(start,elbow,.48), gold)
  let [x,y] = point(elbow,wrist,.62)
  dot(x, y, butter)
  dot(...wrist, c.lit)
  dot(wrist[0] + f, wrist[1], c.skin)
  dot(elbow[0] - f, elbow[1], c.skin)
}

function cloth(a) {
  let { f, c, fan } = a
  const [x,y] = a.hip
  for (let band = 0; band < 2; band++) {
    const start = [x-2*f,y+.25]
    const tip = [x-f*(5+fan*(band ? 4 : 7)),y-4+fan*(band ? 7 : 3)+band]
    const bend = [x-f*(6+fan*2), y-1+fan*(band ? 1 : 6)]
    curve(start, bend, tip, ink, .99)
    curve(start, [bend[0],bend[1]-1], tip, c.fold, 1)
    curve(start, bend, tip, band ? c.light : c.sash)
    dot(...tip, gold)
  }
}

function trunk(a) {
  let { f, c, belly } = a
  let [x,y] = a.hip
  let [sx,sy] = a.chest
  stroke(a.hip, a.chest, ink, 3.2)
  stroke(a.hip, a.chest, c.shade, 2.45)
  stroke([x+f,y],[sx+f,sy],c.skin,1.72)
  oval(sx,sy,3.4,1.8,c.skin)
  stroke([sx-f,sy],[sx+2*f,sy],c.lit)
  // Cross-wrapped linen, a single bronze sun at the sternum.
  stroke([sx-f,sy+.4],[sx+f,sy-2],c.fold,1)
  stroke([sx-2*f,sy],[sx+2*f,sy-1],c.wrap,1)
  stroke([sx-2*f,sy-1],[sx+f,sy-2],c.sash)
  dot(sx+f,sy-1,butter)
  if (belly > 0) {
    let cx = x + f * (1.2 + belly*1.55), cy = y + .8
    oval(cx,cy,1.7+belly*2.05,2.1+belly,ink)
    oval(cx,cy,1+belly*2.05,1.1+belly,c.skin)
    stroke([cx,cy+1],[cx+belly*f*1.8,cy],c.lit)
    dot(cx + belly*f*2,cy-.8,c.shade)
    dot(cx + belly*f,cy+1.5,0xffd299)
  }
  // Two skirt panels over the knees. Let the high knee clear its hem.
  let hem = 3 - a.drop*.46
  for (let row = 0; row <= hem; ++row) {
    let span = 2 + round(row*.46)
    let cut = round(a.raise * row * .23)
    stroke([x-f*span,y-row],[x+f*(span-cut),y-row],ink,1)
    stroke([x-f*span,y-row],[x+f*(span-cut),y-row],c.fold)
    stroke([x-f,y-row],[x+f*(span-cut-1),y-row],c.sash)
    dot(x-f*(span-1),y-row,c.light)
    dot(x+f*(1-cut),y-row,c.light)
  }
  stroke([x-2*f,y],[x+f*2,y],gold)
  dot(x+f,y,butter)
  dot(x+f,y-1,plum)
  dot(x+f,y-2,c.wrap)
}

function head(a) {
  let { f, c, second } = a
  let [x,y] = a.face.map(round)
  const P = (dx,dy) => [x + f*dx, y + dy]
  const D = (dx,dy,k) => dot(...P(dx,dy),k)
  // The poppy crown sits low on the temple. A split seed husk forms
  // the other dancer's two horns. Both leave the face uncovered.
  oval(x,y+.1,4.13,4.05,ink)
  oval(x,y+.42,3.46,3.53,c.hair)
  stroke(P(-2,2),P(1,3),c.glint)
  if (!a.back) {
    let face = a.turn ? 0 : 1
    oval(...P(face,-.55),2.7,2.64,c.shade)
    oval(...P(face,-.38),2.38,2.22,c.skin)
    stroke(P(face-1,1),P(face+1,1),c.lit)
    for (let i of a.turn ? [-1,1] : [1]) {
      let eye = face+i
      D(eye,0,ink)
      D(eye,-1,a.blink ? c.lit : ink)
    }
    if (!a.turn) {
      D(3,0,c.skin); D(3,-1,c.lit)
      D(1,-1,c.lit); D(0,-1,second ? c.skin : 0xcf4238)
    }
    D(face,-2,c.shade)
    D(face-1,-2,c.lit)
  } else {
    stroke(P(-1,1),P(1,2),c.glint)
    stroke(P(-2,-2),P(2,-2),c.glint)
  }
  stroke(P(-3,1),P(2,2),gold)
  D(0,2,butter); D(2,2,butter)
  D(-2,0,c.skin); D(-2,-1,gold); D(-2,-2,butter)
  if (!second) {
    oval(...P(-3,2),2.65,2.54,ink)
    oval(...P(-3,2),1.95,1.95,red)
    flower(...P(-3,2))
    stroke(P(-2,3),P(-1,5),red,1)
    stroke(P(-2,3),P(-1,5),poppy)
    D(0,4,gold); D(1,4,red); D(2,3,poppy)
    D(-4,0,0x618238); D(-5,0,0xaac94e)
    D(-3,-2,c.glint); D(-3,-3,gold)
  } else {
    for (let i of [-1,1]) {
      let horn = [P(i,3),P(i*3,4),P(i*3,6)]
      path(horn,ink,1)
      path(horn,gold)
      D(i*3,6,shell); D(i*3,5,butter)
    }
    D(0,3,c.light); D(0,4,c.sash)
    stroke(P(-3,-1),P(-4,-4),ink,1)
    stroke(P(-3,-1),P(-4,-4),c.glint)
    D(-4,-3,gold); D(-4,-5,c.light)
  }
}

export function paint(a) {
  cloth(a)
  foot(a,true)
  foot(a,false)
  arm(a,true)
  trunk(a)
  head(a)
  arm(a,false)
}
