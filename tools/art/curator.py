"""Original art for the Curator. Draw directly on a two-screen-pixel grid."""
from math import cos, sin, tau
from PIL import Image, ImageDraw
from pxlib import ROOT, up, save, check

OUT = 'Content/Visitors/Curator/'
INK = ['150f29', '2b1945', '4b2b66', '7b4e93', 'ad79b3']
BRASS = ['39182a', '79323a', 'ba5836', 'ed953f', 'ffc95b', 'fff09e']
PAGE = ['472733', '895048', 'c8875b', 'edb874', 'f8d69c', 'fff1cd']
LAVA = ['401436', '902048', 'd02d4e', 'fb5659', 'ff9c6d', 'ffe394']
LIGHT = ['12354b','187376','22b6a7','79ffe0','e1fff4']
for row in [INK,BRASS,PAGE,LAVA,LIGHT]:
    for k,color in enumerate(row):
        row[k] = '#'+color

def new(w,h):
    global im,d
    im=Image.new("RGBA",(w,h))
    d=ImageDraw.Draw(im)

def line(c,*pts,w=1):
    d.line(pts,fill=c,width=w)

def poly(c,*pts):
    d.polygon(pts,fill=c)

def gem(x,y,r,h,row):
    for i,(rx,ry) in enumerate([(r+1,h+1),(r,h),(r-1,h-2)]):
        if rx>0 and ry>0:
            poly(row[i],(x,y-ry),(x+rx,y),(x,y+ry),(x-rx,y))
    poly(row[-2],(x,y-h+1),(x,y),(x-r+1,y))
    line(row[-1],(x-1,y-h+2),(x-r+1,y-1))

def sheet(t,fold=0,open_book=False):
    new(120,92)
    h=round(2*sin(t))
    # Antique broken halo. Leave cuts where pieces of the frame have floated off.
    for s in (-1,1):
        for k in range(3):
            r=29+(2 if k==1 else 0)+round(sin(t+2*k))+(3 if open_book else 0)
            a=k*.6+.09
            for j,c in [(-2,INK[0]),(2,INK[0]),(1,BRASS[1]),(0,BRASS[3]),(-1,BRASS[5])]:
                pts=[]
                for b in range(16):
                    angle=a+b*.03
                    pts.append((60+s*round((r+j)*sin(angle)),40+h-round((r+j)*cos(angle))))
                line(c,*pts)
        x=60+s*(34+round(2*sin(t+s)))
        y=17+round(2*cos(t+s))
        gem(x,y,3,6,BRASS)
        line(LIGHT[3],(x,y-1),(x,y+1))
        # Two curling streams of ink taper under the covers.
        for n in range(2):
            pts=[]
            for j in range(25):
                dx=12+8*n+j*.82+4*sin(t+j*.22+n*2)
                dy=45+j*1.35-7*n+3*cos(t+j*.25)
                pts.append((60+s*round(dx),round(dy)))
            for j in range(24):
                w=7-j//4
                line(INK[0],pts[j],pts[j+1],w=w+2)
            for j in range(24):
                w=6-j//4
                line(INK[2 if n==0 else 1],pts[j],pts[j+1],w=w)
            line(INK[3],*[(x-1,y-1) for x,y in pts[4:]])
            line(LIGHT[2],*[(x,y) for x,y in pts[-8:]])
            gem(pts[-1][0],pts[-1][1]+4,1,2,INK)
        # Bookmarks split into two flickering tails.
        x0=60+s*9
        y0=49
        r=[(x0+s*round(2*sin(t+j*.3)+j*.16),y0+j) for j in range(36)]
        line(LAVA[0],*r,w=8)
        line(LAVA[2],*r,w=6)
        line(LAVA[4],*[(x-2,y) for x,y in r],w=1)
        line(BRASS[3],(r[30][0],y0+30),(r[30][0]+2,y0+30))
        x,y=r[-1]
        poly(INK[0],(x-3,y),(x+3,y),(x-3,y+5))
        poly(LAVA[2],(x-2,y-1),(x+2,y-1),(x-2,y+3))

    # Each wing is a book half. The attached hinge stays fixed through all frames.
    for s in (-1,1):
        span=40-5*fold+(2 if open_book else 0)
        rise=round(3*sin(t+s)) - 6*fold + (6 if open_book else 0)
        def pt(u,v):
            x=60+s*(2+round(u*span/40))
            y=round(34+v+rise*u/40-8*sin(tau*u/85))
            return x,y
        def P(c,*uv):poly(c,*[pt(u,v) for u,v in uv])
        def L(c,*uv,w=1):line(c,*[pt(u,v) for u,v in uv],w=w)
        # Outer binding and bevel.
        P(INK[0],(-1,-3),(10,-5),(31,-4),(44,0),(47,36),(40,39),(19,38),(-1,34))
        P(INK[3],(1,-2),(10,-3),(33,-2),(42,1),(45,35),(38,37),(19,36),(1,32))
        P(INK[1],(4,1),(40,3),(44,34),(37,36),(23,34),(4,31))
        L(BRASS[3],(3,31),(21,33),(40,35),(44,34))
        L(BRASS[1],(40,4),(43,32))
        # Pages, one surface per curled leaf.
        curl=round(max(0,6*cos(t+s)))
        for k in range(4):
            x=40-k
            y=4-k*2
            bend=curl if k==3 else 0
            P(PAGE[0],(0,y),(11,y),(29,y),(x,y+1-bend),(x+1,y+27-bend),(29,y+27),(10,y+28),(0,y+29))
            P(PAGE[min(k+1,4)],(1,y),(11,y),(28,y-1),(x-1,y+1-bend),(x,y+26-bend),(29,y+26),(10,y+27),(1,y+28))
        # Gutter and parchment glow.
        P(PAGE[2],(1,-2),(8,-2),(10,24),(1,27))
        L(PAGE[5],(9,-2),(18,-3),(30,-3),(36,-2-curl))
        L(PAGE[3],(10,24),(31,22),(35,22-curl))
        # Inscription with drop cap and lettering.
        P(BRASS[2],(11,2),(15,2),(15,8),(11,8))
        L(BRASS[5],(12,6),(13,3),(14,6))
        for j in range(7):
            y=3+j*3
            start=18 if j<2 else 11
            n=24+(j*7+(s+1)*3)%9
            L(PAGE[1],(start,y),(20,y-1),(n,y))
            if n<30:L(PAGE[2],(n+2,y),(33,y-curl//2))
        L(LAVA[2],(18,9),(24,8),(33,9-curl//2))
        # Animated leaf that lifts to the spine.
        theta=(t/tau+(.5 if s>0 else 0))%1
        if theta<.72:
            n=round(32*(1-theta/.72))
            uu=round(6*sin(theta*4))
            P(PAGE[1],(0,-1),(n,-3-uu),(n+1,22-uu),(1,26))
            P(PAGE[5],(2,-1),(n-1,-3-uu),(n,21-uu),(3,25))
            for j in range(6):
                L(PAGE[2],(4,2+3*j),(max(4,n-3),1+3*j-uu))
        # Ancient brass clasps.
        P(BRASS[0],(33,-5-curl),(44,-2),(45,12),(37,10),(39,4),(31,1-curl))
        P(BRASS[3],(34,-4-curl),(43,-1),(44,10),(39,8),(40,3),(33,0-curl))
        L(BRASS[5],(34,-4-curl),(42,-1),(42,4))
        L(BRASS[1],(35,-2-curl),(42,1),(43,9))
        P(BRASS[0],(33,38),(46,36),(45,21),(40,23),(39,30),(32,34))
        P(BRASS[3],(34,37),(45,35),(44,23),(41,24),(40,31),(33,35))
        L(BRASS[5],(34,35),(40,32),(42,25))
        gem(*pt(42,32),2,3,LAVA)
        # Independent metal pegs.
        for j in range(3):
            x,y=pt(46,8+8*j)
            x+=s*(2+round(1.5*sin(t+2*j)))
            line(INK[0],(x,y),(x+s,y+5),w=4)
            line(BRASS[3],(x,y),(x+s,y+4),w=2)
            d.point((x-1,y),BRASS[5])
    # Ink spills down from the lock.
    for j in range(-4,5):
        x=60+3*j
        y=78-abs(j)*3+round(3*cos(j+t))
        line(INK[0],(x,48),(x,y),w=4)
        line(INK[1],(x,48),(x,y-1),w=2)
        d.point((x,y),LIGHT[2])
    # Ribbed spine with a crimson clasp and a second golden page inside.
    for c,w in [(INK[0],17),(BRASS[2],14),(INK[1],10),(LAVA[1],6)]:
        line(c,(60,25),(60,65),w=w)
    for y in [25,31,59,64]:
        line(BRASS[0],(47,y),(65,y),w=5)
        line(BRASS[3],(48,y),(64,y),w=3)
        line(BRASS[5],(49,y-1),(61,y-1))
    row=BRASS if open_book else LIGHT
    gem(60,43,15,20,BRASS)
    gem(60,43,12,16,INK)
    gem(60,43,10,12,row)
    poly(row[-1],(60,34),(61,43),(60,52),(51,43))
    poly(INK[0],(60,37),(58,42),(60,49),(54,42))
    line(row[-2],(60,40),(60,43))
    d.point((54,39),'#ffffff')
    # Quill-shaped crown.
    gem(60,17+h,5,12,BRASS)
    gem(60,16+h,3,8,row)
    for s in (-1,1):
        x=60+7*s
        line(BRASS[0],(x,28),(x+6*s,16+h),w=6)
        line(BRASS[3],(x,28),(x+6*s,16+h),w=3)
        gem(x+6*s,16+h,2,3,LAVA)
    return im

def icons():
    new(18,18)
    poly(INK[0],(0,4),(7,5),(9,2),(11,5),(17,4),(17,14),(10,16),(8,16),(0,14))
    for s in (-1,1):
        poly(BRASS[3],(9,7),(9+s*7,5),(9+s*7,13),(9,15))
        poly(PAGE[4],(9,8),(9+s*6,6),(9+s*6,11),(9,14))
        line(PAGE[1],(9+s*4,9),(9+s*6,8))
    gem(9,10,4,6,BRASS)
    gem(9,10,3,4,LIGHT)
    gem(9,3,1,2,LAVA)
    yield im,'MisboundCurator_Head_Boss'

    new(15,16)
    poly(INK[0],(2,0),(12,0),(13,4),(11,13),(8,15),(0,14),(3,5))
    poly(INK[3],(3,1),(11,1),(12,4),(10,12),(8,14),(1,13),(4,6))
    poly(INK[2],(4,2),(10,2),(11,5),(9,12),(2,12),(5,5))
    line(PAGE[5],(3,1),(10,1),(12,3))
    line(LIGHT[2],(5,3),(9,3))
    line(LIGHT[2],(5,5),(8,5))
    line(LIGHT[2],(4,7),(7,7))
    gem(10,9,3,4,BRASS)
    d.point((10,8),PAGE[5])
    line(INK[4],(3,11),(6,11))
    yield im,'CarbonLeaf'

    new(14,17)
    poly(INK[0],(4,3),(12,3),(9,15),(8,16),(5,13),(0,16))
    poly(LAVA[3],(5,4),(11,4),(8,14),(5,11),(2,14))
    line(LAVA[1],(8,7),(7,13),w=2)
    line(LAVA[4],(4,8),(3,11))
    line(BRASS[5],(5,9),(8,9))
    line(BRASS[5],(5,11),(7,11))
    line(BRASS[0],(2,4),(13,4),w=5)
    line(BRASS[3],(3,4),(12,4),w=3)
    line(BRASS[5],(3,3),(12,3))
    gem(8,4,4,4,BRASS)
    gem(8,4,2,3,LIGHT)
    yield im,'BackleafBookmark'

    new(8,16)
    poly(INK[0],(3,0),(6,4),(7,7),(4,15),(0,7),(1,4))
    poly(BRASS[4],(3,1),(6,6),(4,13),(1,6))
    poly(LAVA[4],(3,3),(5,5),(4,12),(2,6))
    line(LAVA[1],(3,4),(4,11))
    line(PAGE[5],(2,6),(4,13))
    d.point((4,5),LIGHT[-1])
    yield im,'InkQuill'

def main():
    frames=[sheet(i*tau/8) for i in range(8)]
    frames += [sheet(i*tau/8,i+1) for i in range(4)]
    frames += [sheet(i*tau/4,0,True) for i in range(4)]
    anim=Image.new('RGBA',(120,92*len(frames)))
    for i,frame in enumerate(frames): anim.paste(frame,(0,92*i))
    for art,name in [(anim,'MisboundCurator'),*icons()]:
        sprite=up(art)
        assert check(sprite,name)
        save(sprite,OUT+name+'.png',sprite.size)

if __name__=='__main__':main()
