"""Passing wings in the *image* of the sky. This plate has no body, equipment,
gameplay marker, world object, sound or implied spawn. Author in reflection
coordinates (a lifted wing points down). No sprite or image inputs."""
from math import cos, sin, tau, floor
from random import Random
from strand import strand
from sod import sod
from ink import ART, np, png, proof, palette, Path
import argparse

W,H=144,64
FRAMES=48
def line(a,x,y,u,v,ink):
    n=max(1,abs(round(u)-round(x)),abs(round(v)-round(y)))
    for j in range(n+1):
        p,q=round(x+(u-x)*j/n),round(y+(v-y)*j/n)
        if 0<=p<W and 0<=q<H:a[q,p]=max(a[q,p],ink)

# A two-stage wing. The wrist rises first. On the downstroke the outer
# primaries trail it and open. At the catch, the tips pass the wrist.
def wing(a,x,y,span,ink,phase,active,roll=0):
    power=active*cos(phase*tau)
    wrist=active*cos((phase+.08)*tau)
    tip=active*cos((phase-.12)*tau)
    y=round(y+.68*power)
    x=round(x)
    line(a,x-1,y,x+1,y,ink)
    if span>5:line(a,x,y+1,x+2,y,ink*.85)
    for side in (-1,1):
        high=1.75*wrist+side*roll
        across=.88-.34*abs(power)
        u=x+side*round(span*.53*across)
        v=y+round(-1-high*span/5)
        hand=span*(1-.47*abs(power))*(1-.12*roll*side)
        end=y+round(-.73-3.88*tip*span/5-side*roll)
        line(a,x,y,u,v,ink)
        line(a,u,v,x+round(side*hand),end,ink)
        if span>5 and abs(power)<.86:
            line(a,x,y+1,u,v+1,ink*.56)

def ease(t):
    q=min(1,max(0,t))
    return q*q*(3-2*q)

def flock(style,frame,passage=None):
    p=frame/FRAMES
    a=np.zeros((H,W))
    r=Random(230+style)
    if style==0: # Unequal skein. An answering wave of movement down each arm.
        for j,(x,y) in enumerate(((127,30),(113,39),(95,43),(79,51),(67,56),
                                    (117,21),(99,17),(85,9),(63,8),(36,11),(19,17))):
            z=(p-.018*j)%1
            amp=ease((z-.04)*14)*ease((.64-z)*8)
            phase=7*z+.15*r.random()
            wing(a,x+2*sin(tau*z),y+2*cos(tau*z),r.choice((3.8,4,5)),.72+r.random()*.28,phase,amp)
    elif style==1: # Level crossing in file
        for j in range(8):
            wing(a,13+j*17,32+(j%2)*7,4,.72,p*5+j*.21,.8)
    elif style==2: # A fast, folding murmuration recedes, then opens into a fan.
        for j in range(110):
            u=r.uniform(-1,1)
            spread=(.4+.6*(1-u*u))
            z=tau*(p+.18*u)
            distance=.5+.5*cos(z)
            x=74+56*u*(1-.22*sin(z))+r.uniform(-4,4)
            y=31+(6+14*distance)*sin(z+2.8*u)+r.uniform(-1,1)*(2+13*distance)*spread
            mask=r.uniform(.54,1.)*(.72+.28*distance)
            line(a,x,y,x+distance*1.3,y+round(sin(8*z+j*.73)*distance),mask)
    elif style==3: # Two arcs in opposition
        for j in range(14):
            wing(a,12+(j%7)*19,32+(-1 if j<7 else 1)*(7+14*sin(.55*j)),4,.7,j*.3,.6)
    elif style==4: # Three weighty strokes, long held glide, a low bank and catch.
        for j,(x,y,span) in enumerate(((111,24,7),(85,36,5),(49,46,4),(27,50,3),(17,41,3))):
            z=(p-.039*j)%1
            amp=ease(17*z)*ease((.48-z)*11)
            roll=.75*sin(tau*z)*ease(10*(z-.4))*ease((1-z)*7)
            phase=7*z
            if passage is not None:
                # Make one last catch in the wake, a little after the lead.
                # The broad silhouette stays out flat. The trailing silhouette
                # stays readable as the group crosses a long horizontal ripple.
                window=sin(p*3.14159265)**2
                if j==2 and .46<z<.69:
                    amp=.98*ease((z-.46)*20)*ease((.69-z)*17)
                    phase=(z-.49)*6+.35
                elif j==4 and .64<z<.91:
                    amp=.66*ease((z-.64)*16)*ease((.91-z)*13)
                    phase=(z-.65)*5-.2
                if passage==0:
                    x+=window*(j*1.6-4)
                    y+=window*(3-j)
                    amp*=1-.62*window
                if passage==2:
                    x-=window*(j*1.3-2)
                    y-=window*j*2
                    roll+=.76*window
                    amp*=1-.46*window
            wing(a,x+5*cos(tau*z),y+5*sin(tau*z),span,1.-.091*j,phase,amp,roll)
    else: # A wheeling knot, blank centre
        for j in range(19):
            u=tau*(p+j/19)
            wing(a,68+51*cos(u),31+19*sin(u),3,.5+.4*r.random(),j*.2,.8)
    return np.rint(a*255).astype(np.uint8)

def sheet(output,write):
    colors=palette('ffd899 b77151 161723')
    def ink(m):return colors[(m>0).astype(int)+(m>148).astype(int)]
    sketch=np.vstack([np.hstack([flock(i+3*j,13) for i in range(3)]) for j in range(2)])
    proof(output/'Flight-shapes.png',ink(sketch[::-1]),3)
    frames=np.array([[flock(j,t) for j in (0,2,4)] for t in range(FRAMES)])
    pose=np.hstack([np.vstack([frames[t,j] for t in (0,5,9,13,19,25,33,42)]) for j in range(3)])
    proof(output/'Flight-beats.png',ink(pose[::-1]),2)
    proof(output/'Flight-1x.png',ink(pose[::-1]))
    # Three consecutive four-second phrases of the selected slow flight.
    # There is only one flock on the plate. Capture comparisons retain all
    # three preliminary performances in the studies above.
    frames=np.array([[flock(4,t,cycle) for cycle in range(3)] for t in range(FRAMES)])
    proof(output/'Flight-selected.png',ink(np.vstack([
        np.hstack([frames[t,j] for j in range(3)]) for t in range(0,48,4)])[::-1]),2)
    # Positive y is up on the playable board. Store from the foot of the texture.
    v=frames.reshape(6,8,3,H,W).transpose(0,3,1,4,2).reshape(H*6,W*8,3)
    # The rough shore and the working face are independent pixel plates.
    # Store them in the low five and high three bits of the fourth channel.
    edge,soil=strand(output),sod(output)
    assert edge.max()<32 and soil.max()<8 and edge.shape==soil.shape==v.shape[:2]
    sheet=np.dstack([v,edge+soil*32])
    if write:png(ART/'SoddenFlight.png',sheet[::-1])

if __name__=='__main__':
    arg=argparse.ArgumentParser()
    arg.add_argument('output',type=Path);arg.add_argument('--write',action='store_true')
    options=arg.parse_args()
    options.output.mkdir(exist_ok=True)
    sheet(options.output,options.write)
