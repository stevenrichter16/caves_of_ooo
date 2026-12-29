import { figure, shadow, paint } from './figures.mjs'
import { abs, cos, sin, PI, max, min, round, unit, ease, beat, mix, point, dot, stroke, path,
  box, oval, curve, flower, ink, butter, gold, red, plum, shell, poppy, moss, leaf } from './pixels.mjs'

const tau = PI * 2
const reach = (a, hand, k) => { a.near = point(a.hand, hand, k) }
const support = (a, hand, k) => { a.far = point(a.other, hand, k) }
const kneel = (a, amount) => { a.drop = 4 * amount; a.lean = 1.5 * amount; a.wide = amount; a.nod = amount }

function petals(x, y, n, t, distance, high) {
  for (let i = 0; i < n; ++i) {
    let u = unit(t - (i % 3) * .056)
    if (u === 0 || u === 1) continue
    let phase = i * 2.4 + 5 * u
    let px = x + distance * (sin(i*13+1) * u + .14*sin(phase))
    let py = y + high * (1 - (i % 4) * .15) * 4 * u * (1-u) - (y - 4) * u * u
    dot(px,py, i%3 ? red : gold)
    if (u < .83) dot(px + sin(phase), py + cos(phase), i%3 ? 0xff9370 : butter)
  }
}

function pair(a,b) {
  shadow(a); shadow(b)
  if (a.ground > b.ground) { paint(a); paint(b) }
  else { paint(b); paint(a) }
}

// A courtship charm from the history of everyday magic. The flowers
// remember the exact heel which left them behind.
function petalStep(a,b,t) {
  for (let dancer of [a,b]) {
    let delay = dancer.second ? .128 : 0
    let p = unit((t - delay) / .85)
    let left = beat(p,.02,.14,.21,.32), right = beat(p,.32,.45,.5,.62)
    let stretch = beat(p,.57,.71,.83,.99)
    let jump = sin(PI * unit((p-.64)/.26))
    dancer.x += dancer.f * (left-right)
    dancer.drop = beat(p,0,.07,.08,.15) + 1.2*beat(p,.55,.61,.64,.69) + beat(p,.84,.9,.91,.97)
    dancer.y += 3 * jump
    dancer.lean = 1.3*right - 1.2*left
    dancer.raise = left*4 + jump
    dancer.kick = left*3
    dancer.rear = right*4 + jump*2
    dancer.fan = .55*(left+right)+.8*stretch
    reach(dancer,dancer.at(-7,16),left+stretch)
    support(dancer,dancer.at(5,17),right+stretch)
    dancer.turn = stretch > .4
    if (p > .185 && t < .96) flower(dancer.x + dancer.f * 6,4)
    if (p > .5 && t < .92) flower(dancer.x - dancer.f * 5,4,true)
  }
  pair(a,b)
  for (let x of [12,20,28,36]) petals(x,5,6,(t-.57-(x>24?.1:0))*3.6,8,9+x%5)
}

function fruitHalf(x,y,s) {
  oval(x,y,3,3.7,ink)
  oval(x,y,2.2,2.85,red)
  stroke([x+s,y-2],[x+2*s,y+1],0x962132)
  stroke([x-s,y-2],[x-s,y+2],shell)
  for(let j of [-1,1]) { dot(x,y+j,poppy); dot(x-s,y+j,0x921238) }
  dot(x,y+2,gold)
  dot(x+s,y+3,leaf)
}

// Both hands must pull before the rind opens.
function halves(a,b,t) {
  let offer = beat(t,.035,.27,.77,.965), open = ease(t,.415,.54)
  let strain = beat(t,.24,.37,.41,.5)
  for (let p of [a,b]) {
    let yieldBack = beat(t,.42,.49,.53,.72)
    p.x += p.f*(offer*1.6-yieldBack)
    p.lean = offer*1.4-yieldBack*2.5
    p.drop = .8*strain + .7*yieldBack
    p.nod = beat(t,.25,.38,.43,.56)
    const x = mix(17,24,ease(t,.04,.28)) - p.f*open*4.1
    const y = 13 + 2*offer + 2*beat(t,.49,.62,.68,.82) - 3*ease(t,.82,.97)
    let take = p.second ? beat(t,.17,.35,.8,.96) : beat(t,.005,.09,.8,.96)
    reach(p,[x-p.f,y-2],take)
    support(p,[x+p.f*2,y-1],take)
    p.fruit = [x,y]
  }
  pair(a,b)
  if (t > .045 && t < .9) {
    let [x,y] = a.fruit
    if (open < .24) {
      oval(x,y,4.25,4,ink); oval(x,y,3.4,3.15,red)
      stroke([x-2,y],[x-1,y+2],poppy); dot(x-2,y+1,butter)
      stroke([x-1,y+4],[x-2,y+5],moss); stroke([x,y+4],[x+2,y+5],leaf)
      stroke([x,y+2],[x,y-2],strain>.8?gold:plum)
    } else {
      fruitHalf(x,y,-1); fruitHalf(...b.fruit,1)
      petals(24,16,8,(t-.455)*2.65,7,6)
    }
  }
}

// A loop with no knot. Either hand can open it.
function looseEnd(a,b,t) {
  const meet = beat(t,.025,.22,.38,.56)
  let swing = beat(t,.36,.63,.75,.98)
  for(let p of [a,b]) {
    p.x += p.f * (meet * 1.45 - swing)
    p.lean = meet - 1.6*swing
    p.fan = swing
    p.turn = swing > .45
    p.wide = 1.5*swing
    p.drop = beat(t,.31,.4,.45,.54)
    reach(p,p.at(5-12*swing,10+9*swing),unit(meet+swing*.98))
    support(p,p.at(4,14+4*swing),unit(meet+swing*.98))
  }
  pair(a,b)
  let open = ease(t,.49,.67)
  if(t>.085 && t<.95) {
    for (let p of [a,b]) {
      let [x,y] = p.hand
      let length = beat(t,.07,.24,.68,.95)
      let tail = point([24,13 - meet*5],[x+p.f*(1+6*sin(16*t)), y-13], open)
      let end = point([x,y],tail,length)
      let mid = point([x,y],end,.5)
      mid[1] += mix(3,10,open) * sin(17*t)
      mid[0] += p.f * 4*open
      curve([x,y],mid,end,plum,1)
      curve([x,y],mid,end,poppy)
      dot(...end,butter)
      dot(x,y,gold)
    }
  }
  petals(24,14,7,(t-.49)*3,12,9)
}

function answer(a,b,t) {
  let ask = beat(t,.03,.23,.78,.965), yes = beat(t,.21,.4,.76,.93)
  let close = beat(t,.34,.52,.68,.83)
  for(let p of [a,b]) {
    let near = p.second ? yes : ask
    p.x += p.f*(1.30*near+.96*close)
    p.lean = near*.8 + close*.8
    p.look = close*.5
    p.rear = close * (p.second ? 1 : 2)
    p.nod = (p.second ? .15 : .9)*close
    p.blink = close>.6
    p.fan = close*.35
    reach(p, point([24-p.f,15],[24+p.f*2,19],close),near)
    support(p,[24,14],yes)
  }
  pair(a,b)
  // Thumb at the cheek, forearm rising from the outer shoulder.
  if(close>.1) {
    let end = point([23,15],[26,19],close)
    let start = point(a.chest,a.hand,.47)
    stroke(start,end,ink,1.1);stroke(start,end,a.c.lit)
    dot(...point(start,end,.7),gold)
  }
}

function roundDance(a,b,t) {
  let turn = ease(t,.065,.935)
  let angle = tau * turn
  let gather = beat(t,.015,.16,.83,.99)
  for (let p of [a,b]) {
    let side = p.second ? -1 : 1
    p.x = 24 - side * (8 - .6*gather) * cos(angle)
    p.ground += side * 2 * sin(angle)
    p.y = p.ground + abs(sin(2*angle))*1.6
    p.f = cos(angle) < 0 ? -side : side
    p.back = p.ground>6
    p.turn = p.ground<4
    p.raise = 3*max(0,sin(2*angle))
    p.rear = 3*max(0,-sin(2*angle))
    p.lean = -.6*gather
    p.wide = 1.3*gather
    p.fan = gather * (1+sin(angle*2)*.3)
    reach(p,p.at(-6,14 + sin(angle)*3),gather)
    support(p,[24,16 + cos(angle)*2],gather)
  }
  pair(a,b)
  if (gather>.45) {
    let hands = [a.other,b.other]
    path(hands,plum,1);path(hands,gold);dot(...point(...hands,.5),butter)
  }
}

function bloom(x,y,size,open,pale) {
  let color = pale ? 0xd66972 : 0xb62e44
  for(let i=0;i<5;i++) {
    let turn = tau*(i/5+.05)
    const base = [x,y]
    const tip = [x + cos(turn)*4.3*size*open, y + (sin(turn)*open*4+2*(1-open))*size]
    stroke(base,tip,plum,2.1*size)
    stroke(base,tip,color,1.65*size)
    stroke(point(base,tip,.4),tip,pale?shell:poppy,1.03*size)
  }
  oval(x,y,2.3*size,2.15*size,0x783023)
  oval(x,y,1.65*size,1.65*size,gold)
  dot(x,y+size,butter)
}

// Grow a cross by brushing pollen between two flowers with different crowns.
// A closed bud sets fruit on the pale stalk.
function pollen(a,b,t) {
  let hold = beat(t,.04,.25,.76,.96)
  let cross = beat(t,.26,.415,.49,.64)
  let fruit = beat(t,.5,.69,.8,.94)
  for(let p of [a,b]) {
    p.x -= p.f*hold*2.35
    p.lean = 1.4*hold
    p.nod = -hold*.55
    let hand = p.at(5,11)
    reach(p,hand,hold)
    support(p,p.at(5,14),hold)
    p.tip = p.at(5.4+cross*1.85, 16 + hold*7 + cross*(p.second?-.5:.9))
  }
  pair(a,b)
  if (hold<.1) return
  for(let p of [a,b]) {
    let tip = point(p.hand,p.tip,hold)
    let root = point(p.hand,p.at(5,3),hold)
    curve(root,p.hand,tip,ink,1.1)
    curve(root,p.hand,tip,leaf)
    stroke(root,point(root,p.hand,.55),moss)
    stroke(p.other,point(p.other,[p.other[0]-p.f*4,p.other[1]+4],hold),moss,1)
    dot(...p.hand,p.c.lit)
    let k=p.second ? 1-fruit : 1
    if(k>.05) bloom(...tip,hold*k,hold*k,!p.second)
    if(p.second && fruit>.1) {
      let [x,y] = tip
      oval(x,y,4*fruit,4.9*fruit,plum);oval(x,y,3.2*fruit,4*fruit,red)
      oval(x-1,y+1,2*fruit,2.25*fruit,poppy)
      dot(x-1,y+2,butter)
      stroke([x-2,y+4],[x+2,y+4],leaf)
    }
  }
  for(let i=0;i<14;i++) {
    let u = unit((t-.245-i*.012)*4)
    if(u>0 && u<1) {
      let [x,y] = point(a.tip,b.tip,u)
      dot(x+sin(8*i),y + sin(PI*u)*(3 + i%6),i%2?butter:gold)
    }
  }
}

function stirring(a,b,t) {
  let wait = beat(t,.035,.21,.82,.965)
  let listen = beat(t,.21,.38,.64,.84)
  let kick = beat(t,.4,.455,.49,.59) + .85*beat(t,.6,.64,.66,.78)
  a.x -= wait*.65
  a.belly = 1.34*wait+.48*kick
  a.nod = 1.3*wait-kick*2
  a.lean = -wait - kick
  let palm = [a.hip[0]+3,a.hip[1]+3.55]
  reach(a,palm,wait)
  support(a,[palm[0]+1,palm[1]-5],wait)
  kneel(b,listen)
  b.drop += listen*.87
  b.x -= listen*2.8
  b.lean += listen*2 - kick*2.5
  b.nod += listen*1.7 - kick
  b.blink = listen>.8 && kick<.5
  reach(b,[palm[0]+2.5,palm[1]-5.4],listen)
  support(b,b.at(3,4),listen)
  pair(a,b)
  if(kick>.25) {
    let [x,y] = [palm[0]+3,palm[1]-2.4]
    dot(x+2,y,butter)
    dot(x+2+kick*2,y+2+kick,gold)
    dot(x+2+kick*2,y-2-kick,gold)
  }
}

function bundle(x,y,dir,blink=false) {
  // A quiet swaddled infant. Expose only the face above the striped wrap.
  oval(x,y,4.15,3.05,ink)
  oval(x,y,3.48,2.26,shell)
  for(let i of [-1,1]) stroke([x+dir*i,y+1],[x+dir*(i+1),y-1],0xd69754)
  let head = x+dir*2.25
  oval(head,y+1.9,3.45,3.44,ink)
  oval(head,y+2,2.6,2.48,shell)
  box(head-1,y+1,3,3,0xffb16d)
  dot(head-1,y+2,blink ? 0x915042 : ink); dot(head+1,y+2,blink ? 0x915042 : ink)
  dot(head,y+1,0xb55c47)
  dot(x-dir*2,y,0x24a491)
  dot(x-dir*3,y+1,gold)
  dot(head+1,y+4,butter)
}

// Ritual pageant. An opening red seed case becomes the cradle.
function firstBreath(a,b,t) {
  let down = beat(t,.03,.17,.34,.53) + beat(t,.72,.83,.87,.98)
  let open = beat(t,.23,.43,.81,.92)
  let lift = beat(t,.35,.62,.70,.87)
  let join = beat(t,.015,.15,.84,.99)
  let y = 8 + 18*lift
  for (let p of [a,b]) {
    kneel(p,down)
    p.x -= p.f * .15 * join
    p.lean += join*.42
    p.nod -= lift*2
    reach(p,[24-p.f*3,y-1],join)
    support(p,[24-p.f,y],join)
  }
  if(join>.15) {
    let spread=beat(t,0,.14,.88,.99)
    for(let i of [-1,1]) {
      let tip=[24+i*(3+6*open)*spread,5+(9-6*open)*spread]
      let edge=[24+7*i*spread,6+4*spread]
      curve([24,5],edge,tip,ink,2.8*spread)
      curve([24,5],edge,tip,red,2*spread)
      curve([24,5],edge,tip,poppy)
      dot(...tip,butter)
    }
  }
  pair(a,b)
  if (open>.55) {
    bundle(24,y,1,t<.5)
    for(let p of [a,b]) {
      stroke([24-p.f*4,y-1],[24-p.f,y-2],p.c.lit)
      dot(24-p.f*4,y-1,butter)
    }
  }
  petals(24,10,15,(t-.32)*2,16,17)
}

function manyArms(a,b,t) {
  let pass = ease(t,.33,.65)
  let rock = sin(PI*7*t)
  let drift = beat(t,0,.13,.84,1)
  let share = beat(t,.2,.4,.57,.81)
  let x = 21+6*pass + rock*(1-share)
  let y = 12.5 + 1.8*share + rock - 5*(1-drift)
  for(let p of [a,b]) {
    let hold = p.second ? beat(t,.27,.49,.89,1) : beat(t,0,.1,.49,.73)
    p.x += p.f*share*.65
    p.lean = share*.95 + hold*.7*rock
    p.nod = hold*1.2
    p.drop = beat(t,0,.045,.062,.158) + beat(t,.84,.925,.95,1) + hold*max(0,rock)
    p.blink = p.blink || hold>.9 && rock>.85
    reach(p,[x-p.f*2, y-1],hold)
    support(p,[x+p.f*2,y-1],hold)
  }
  pair(a,b)
  if (drift>.32) {
    bundle(x,y,-1,rock>.45)
    for(let p of [a,b]) {
      if (abs(p.hand[0]-x)<3) {
        stroke(p.hand,[x,y-2],p.c.lit)
        dot(...p.hand,gold)
      }
    }
  }
}

function freeLeap(a,b,t) {
  let wind = beat(t,.014,.20,.235,.35)
  let fly = unit((t-.23)/.5)
  let height = 4*fly*(1-fly)
  let land = beat(t,.67,.768,.785,.94)
  let high = beat(t,.18,.34,.615,.775)
  a.x += 2.9*height - wind
  a.y += 10*height
  a.drop = 3*(wind+land)
  a.lean = wind + land - 2*height
  a.rear = height*4
  a.raise = 2*height
  a.kick = 3*height
  a.fan = height*1.26
  a.turn = height>.68
  reach(a,a.at(-8,13+3*high),high)
  support(a,[24,15+height*8],beat(t,.16,.31,.66,.805))
  kneel(b,.52*(wind+land))
  b.wide = height*1.8
  b.nod = -height
  b.x -= 2.25*high
  b.lean += high*1.75
  reach(b,[24,15+height*8],beat(t,.16,.31,.66,.805))
  support(b,[23,12+height*8],high)
  pair(a,b)
  if (height>.1) {
    // Long trailing waist ribbon describes the rise and fall.
    let [x,y]=a.hip
    const end=[x-5-10*height, y-4-height*5-4*sin(t*tau*2)]
    curve([x-2,y],[x-13,y+6*sin(t*tau)],end,plum,1)
    curve([x-2,y],[x-13,y+6*sin(t*tau)],end,poppy)
    dot(...end,gold)
  }
  petals(15,6,10,(t-.68)*3.65,11,7)
}

export const dances = [petalStep, halves, looseEnd, answer, roundDance, pollen, stirring, firstBreath, manyArms, freeLeap]
export function draw(index, t) {
  const a = figure(false,16,5,t), b = figure(true,32,5,t)
  // Hold the common resting stance on both sides of every transition.
  if (t === 0 || t === 1) pair(a,b)
  else dances[index](a,b,t)
}
