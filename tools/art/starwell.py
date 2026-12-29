"""Starwell visitor: original 2x pixel sprites. Run from the repository root."""
from math import cos, sin, tau
from PIL import Image, ImageDraw
from pxlib import hx, up, save, check

DIR = "Content/Visitors/Ray/"
# Night water through translucent blue, shell to brass, hot and cool pearls.
P = {k: hx(v) for k, v in zip(
    "0123456789abcdefghijklmopqrstuvwxy",
    "11112e 1b1b42 252658 2c3671 2b5286 2c75a4 2dabbf 50dace 96f1de e7ffef "
    "31204f 513973 815e9d c193c3 f9d8e6 683346 ac5842 e39149 f7c268 ffeaa5 fff9e7 "
    "333668 41558a 2b555d 278984 46be94 471933 973444 d75537 ff8740 ffd679 "
    "ffeba3 7085e1 93bcff".split())}
N = 12

def curve(points, n=40):
    result = []
    for i in range(n + 1):
        p = points
        while len(p) > 1:
            t = i / n
            p = [(x * (1-t) + xx * t, y * (1-t) + yy * t)
                 for (x,y), (xx,yy) in zip(p,p[1:])]
        result.append(tuple(round(v) for v in p[0]))
    return result

def render(size):
    img = Image.new("RGBA",size)
    draw = ImageDraw.Draw(img)
    def line(points, color, w=1):
        draw.line(points, fill=P[color], width=w)
    def poly(points, color):
        draw.polygon(points, fill=P[color])
    def oval(x,y,rx,ry,c):
        draw.ellipse((x-rx, y-ry, x+rx, y+ry), fill=P[c])
    def dot(x,y,c): draw.point((x,y), fill=P[c])
    def star(x,y,scale,c,light):
        line([(x-scale,y), (x+scale,y)],c)
        line([(x,y-scale),(x,y+scale)],c)
        dot(x,y,light)
    return img,line,poly,oval,dot,star

def frame(i):
    # The mouth faces the lower border. Wings, tail and cephalic fins move at
    # different rates. The physical core stays fixed through the stroke.
    t=tau*i/N
    img,line,poly,oval,dot,star=render((102,88))
    x0=50
    tail=curve([(x0,41),(x0-12+8*cos(t),25),(x0+14+8*sin(t-.7),18),
                (x0-7+9*sin(t-1.6),7)],65)
    for width,color in ((5,"0"),(3,"3"),(1,"7")):
        line(tail,color,width)
    for j in (20, 33, 47):
        x,y=tail[j]
        oval(x,y,2,2,"0")
        oval(x,y,1,1,"h")
        dot(x,y-1,"j")
    x,y=tail[-1]
    poly([(x,y-6),(x+4,y),(x,y+6),(x-4,y)],"0")
    poly([(x,y-4),(x+3,y),(x,y+4),(x-3,y)],"5")
    poly([(x,y-3),(x+1,y),(x,y+3),(x-2,y)],"7")
    dot(x,y-1,"9")
    # Broad wings have a flexible leading edge, a scalloped rear edge and a
    # slightly asymmetric sweep. A few rivets anchor the charts to the wing bones.
    for sign in (-1,1):
        z=sin(t+.14*sign)
        tipx=48-round(max(0,z)*6+max(0,-z)*3)
        tipy=27+round(z*14)
        def pt(x,y):return (x0+x*sign,y)
        def wing(x,y):
            k=max(0,(x-8)/40)
            return pt(x-round((48-tipx)*k*k),y+round((k**1.5)*(tipy-27)))
        def arc(*points):return curve([wing(x,y) for x,y in points])
        # Body joins the wing at the long top ridge and the little cheek fin below.
        outline=arc((4,37),(24,38),(33,29),(48,27))+arc((48,27),(44,41),(32,53),(10,56))
        poly(outline,"2")
        line(outline,"0",3)
        # Fork behind the leading edge, hooked and crescent-shaped.
        sweep=arc((4,38),(18,34),(24,24),(36,24))+arc((36,24),(30,29),(28,34),(8,46))
        poly(sweep,"0")
        poly(arc((5,38),(20,34),(24,26),(33,25))+arc((33,25),(27,31),(23,33),(9,45)),"3")
        line(arc((9,39),(22,32),(25,26),(34,25)),"5")
        line(arc((13,36),(24,30),(25,27),(32,25)),"7")
        line(arc((18,37),(25,32),(28,30),(31,28)),"l")
        # Pale leading rib with dark trailing channels.
        poly(arc((4,38),(24,39),(34,30),(47,28))+arc((47,28),(39,41),(22,45),(8,45)),"4")
        poly(arc((6,40),(24,40),(30,36),(45,30))+arc((45,30),(30,44),(23,44),(6,46)),"5")
        poly(arc((11,46),(26,45),(36,40),(43,35))+arc((43,35),(36,48),(22,54),(11,54)),"3")
        for (bx,by),(ex,ey) in (((9,47),(40,42)),((11,51),(32,49)),((12,54),(22,54))):
            line(arc((bx,by),((bx+ex)//2,(by+ey)//2+2),(ex,ey)),"2",2)
        line(arc((47,28),(45,39),(31,52),(11,55)),"6")
        line(arc((40,41),(36,47),(28,50),(20,53)),"8" if sign==-1 else "7")
        line(arc((9,39),(26,39),(33,30),(47,28)),"0",3)
        line(arc((9,39),(26,39),(33,30),(47,28)),"6" if sign==1 else "7",2)
        line(arc((16,38),(27,38),(33,30),(46,28)),"8" if sign==-1 else "7")
        line(arc((13,45),(29,44),(37,40),(45,32)),"4")
        # constellation inlay. Stars embedded in the flexing membrane.
        path=[wing(x,y) for x,y in [(15,43),(23,42),(26,46),(33,42),(36,37),(42,33)]]
        line(path,"6")
        for j,(sx,sy) in enumerate(path):
            if j in (1,3,5):star(sx,sy,1,"7","9")
            else:dot(sx,sy,"8")
        for x,y in [(17,50),(20,44),(32,39),(23,33),(38,41),(28,43)]:
            dot(*wing(x,y),"y" if x%2==0 else "6")
        for x,y in [(14,38),(37,31)]:
            u,v=wing(x,y)
            oval(u,v,2,2,"0")
            oval(u,v,1,1,"h")
            dot(u,v-1,"j")
        # trailing tabs
        for dx in (18,26):
            v=54 if dx==18 else 51
            hook=[wing(dx-5,v-1),wing(dx,v+3),wing(dx+5,v-4)]
            poly(hook,"1")
            line([wing(dx-3,v-1),wing(dx,v+1),wing(dx+3,v-3)],"5")
            dot(*wing(dx,v+2),"7")
    # Armoured face and deep gill lines.
    poly([(50,25),(60,35),(68,47),(63,56),(56,60),(50,67),
          (44,60),(37,56),(32,47),(40,35)],"0")
    poly([(50,27),(60,37),(67,47),(62,55),(55,59),(50,64),(44,59),(38,55),(34,47),(41,36)],"3")
    for s in (-1,1):
        def p(x,y):return (50+s*x,y)
        poly([p(0,29),p(9,37),p(15,46),p(7,44),p(4,38)],"4")
        poly([p(8,38),p(14,43),p(13,46),p(6,42)],"5")
        line([p(5,35),p(8,36),p(14,43)],"7" if s<0 else "6")
        for k in range(3):
            line([p(8+k,41+k),p(11+k,40+k)],"2")
        # paired curled feeding fins, fanning apart on the upstroke
        w=round(2*cos(t-.7))
        fl=curve([p(14,49),p(16,54),p(21+w,69),p(13+w,74)])
        fl+=curve([p(13+w,74),p(16+w,64),p(6,61),p(8,51)])
        poly(fl,"0")
        fl=curve([p(13,50),p(15,54),p(19+w,67),p(14+w,71)])
        fl+=curve([p(14+w,71),p(16+w,63),p(8,60),p(9,51)])
        poly(fl,"5")
        line(curve([p(14,52),p(16,58),p(20+w,64),p(14+w,71)]),"7")
        line(curve([p(10,55),p(9,61),p(17+w,61),p(15+w,69)]),"2")
        line([p(10,58),p(12,60),p(16,58)],"h")
        line([p(10,57),p(12,59),p(16,57)],"i")
        # eye, dark lids, scar teeth
        poly([p(6,47),p(15,44),p(14,51),p(10,54),p(7,52)],"0")
        line([p(7,47),p(14,45)],"f")
        line([p(8,48),p(14,46)],"h")
        line([p(9,49),p(13,48)],"j",2)
        dot(*p(11,49),"k")
        dot(*p(11,50),"h")
        dot(*p(10,51),"f")
        line([p(5,53),p(8,54),p(13,52)],"7")
        line([p(4,55),p(9,56)],"5")
    # Chest jewel and the aperture behind the curving jaw.
    poly([(50,30),(57,41),(50,52),(43,41)],"0")
    poly([(50,32),(56,41),(50,50),(44,41)],"f")
    line([(44,41),(50,32),(56,41)],"i")
    poly([(50,34),(55,41),(50,48),(45,41)],"1")
    poly([(50,35),(54,41),(50,46),(46,41)],"6")
    star(50,41,3,"8","9")
    oval(50,41,1,1,"9")
    line([(43,57),(47,55),(53,55),(57,57)],"6")
    oval(50,59,7,3,"0")
    oval(50,59,5,2,"2")
    line([(46,60),(50,61),(54,60)],"5")
    dot(50,61,"7")
    line([(45,63),(50,65),(55,63)],"7")
    # separate translucent wing panels and a fully lit centre; tML draws both over the same frame.
    wing=Image.new("RGBA",img.size)
    for y in range(img.height):
        for x in range(img.width):
            px=img.getpixel((x,y))
            if abs(x-50)>=16 and y<=56 and px in [P[k] for k in '2345l']:
                wing.putpixel((x,y),px)
                img.putpixel((x,y),(0,0,0,0))
    return img,wing

def mouth():
    # The four beats of the returning tide, animated independently of the wing stroke.
    img,line,poly,oval,dot,star=render((20,16*4))
    for j in range(4):
        x,y=10,j*16+8
        w,h=7+j//2,3+j
        oval(x,y,w,h,"0")
        oval(x,y,w-1,h-1,"6")
        oval(x,y,w-2,h-2,"1")
        line([(x-w+2,y),(x-w+3,y-h+2),(x-2,y-h+1),(x+1,y-h+1)],"8")
        line([(x+2,y+h-1),(x+w-2,y+h-3),(x+w-1,y)],"5")
        if j>0:
            line([(x-3,y+1),(x-2,y+2),(x+1,y+2)],"5")
            dot(x-2,y+2,"7")
        if j>=2:
            line([(x+2,y-2),(x+3,y-1),(x+3,y)],"7")
            dot(x+3,y-1,"8")
            dot(x-2,y-1,"6")
        if j==3:
            star(x,y,1,"7","9")
            dot(x-3,y+3,"8")
    return img

def icon():
    img,line,poly,oval,dot,star=render((20,16))
    poly([(0,2),(6,4),(9,1),(13,4),(19,2),(16,9),(14,10),(15,15),(10,13),(6,15),(5,11),(2,9)],"0")
    poly([(2,4),(7,5),(9,2),(12,5),(17,4),(15,9),(13,9),(14,13),(10,11),(6,13),(6,9),(3,8)],"4")
    line([(2,4),(7,6),(9,3),(12,6),(17,4)],"7")
    line([(4,8),(7,9)],"0",3)
    line([(12,9),(15,8)],"0",3)
    line([(5,8),(7,9)],"i")
    line([(12,9),(14,8)],"i")
    oval(9,7,2,3,"1")
    star(9,7,2,"8","9")
    line([(8,11),(11,11)],"0")
    return img

def pearl(variant):
    small=variant in ('StarwellNeedle','TidePulse')
    w=9 if small else 12
    h=12
    img,line,poly,oval,dot,star=render((w,h))
    if small:
        pal=['1','3','6','7','9'] if variant=='TidePulse' else ['r','s','t','u','k']
        poly([(4,0),(8,5),(7,8),(4,11),(1,8),(0,5)],pal[0])
        poly([(4,1),(7,5),(6,8),(4,9),(2,8),(1,5)],pal[1])
        poly([(4,2),(6,5),(5,7),(4,8),(2,5)],pal[2])
        line([(4,2),(3,5),(4,7)],pal[3])
        dot(4,4,pal[4]);dot(3,5,pal[4])
    else:
        oval(5,5,5,5,'1');oval(5,5,4,4,'5');oval(5,5,3,3,'7');oval(5,5,2,2,'4')
        line([(1,4),(3,2),(5,1)],'8')
        star(5,5,2,'8','9')
        dot(3,3,'9');dot(8,8,'8')
    return img

def flask(item):
    img,line,poly,oval,dot,star=render((16,17))
    if item=='TideFlask':
        poly([(5,1),(10,1),(10,5),(14,9),(14,13),(11,16),(4,16),(1,13),(1,9),(5,5)],'0')
        poly([(6,2),(9,2),(9,5),(13,9),(13,13),(10,15),(4,15),(2,12),(2,9),(6,5)],'4')
        poly([(3,10),(6,8),(9,10),(12,8),(12,13),(9,14),(5,14),(3,12)],'7')
        line([(3,9),(6,8),(9,10),(12,8)],'9')
        line([(4,8),(5,7),(6,6)],'8');line([(3,10),(3,12)],'8')
        line([(6,0),(9,0)],'a',2);line([(6,1),(9,1)],'g')
        poly([(4,2),(11,2),(11,4),(4,4)],'0');line([(5,3),(10,3)],'h');line([(5,3),(7,3)],'j')
        star(8,12,2,'5','9')
        dot(10,13,'8')
    else:
        poly([(4,1),(10,3),(13,1),(12,6),(15,10),(12,14),(8,16),(3,14),(1,10),(5,6)],'0')
        poly([(5,3),(9,5),(12,3),(11,7),(14,10),(11,13),(8,15),(3,13),(2,10),(6,6)],'3')
        oval(8,10,5,4,'4');oval(8,10,4,3,'6');oval(8,10,2,2,'7')
        line([(4,8),(7,7),(10,8)],'8');dot(6,8,'9')
        line([(10,11),(12,10)],'5')
        star(8,11,2,'8','9')
        line([(5,5),(8,6),(11,5)],'h');dot(6,5,'i')
        line([(3,12),(6,14)],'7');dot(9,14,'7')
    return img

def emit(img,name):
    tex=up(img)
    assert check(tex,name)
    save(tex,DIR+name+'.png',tex.size)

def main():
    frames=[frame(i) for i in range(N)]
    for j,name in enumerate(('StarwellRay','StarwellMembrane')):
        sheet=Image.new('RGBA',(102,88*N))
        for i,fr in enumerate(frames):sheet.paste(fr[j],(0,88*i))
        emit(sheet,name)
    emit(icon(),'StarwellRay_Head_Boss')
    emit(mouth(),'StarwellMouth')
    for item in ('TideBladder','TideFlask'):emit(flask(item),item)
    for name in ('StarwellNeedle','TidePulse','StarwellDew'):emit(pearl(name),name)

if __name__=='__main__':main()
