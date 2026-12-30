"""Freyja 255. Run with Python 3 + numpy + Pillow, Sculta 0.6.0 on PATH."""
from math import sin,cos,tau,pi
from pathlib import Path
import numpy as np
from PIL import Image
import os,subprocess,json
os.chdir(Path(__file__).resolve().parent)
out=Path('build')
out.mkdir(exist_ok=True)
palette=dict(teal='246063',sea='204e53',red='993e2e',cream='e0c295',oak='925531',wood='70402b',dark='41291f',deck='a16c46',pine='bb8758',ivory='d6be97',canvas='b07a34',seam='79502a',iron='37393b',rubber='232329',brass='bc8342',glass='2a3f47',light='ffb439',rope='bd8a4c',blue='405476',green='768149',rust='b0543a',linen='e1cca6',black='161820',silver='8f8473')
rng=np.random.default_rng(255)
atlas=np.zeros((2048,2048,3),np.uint8)
for i,(k,h) in enumerate(palette.items()):
    def noise(x,y):
        return rng.normal(size=(256//y,512//x)).repeat(y,0).repeat(x,1)
    grain=k in 'teal sea red cream oak wood dark deck pine ivory'
    f=noise(1,1)*.041+noise(4,4)*.045+noise(16,16)*.045
    if grain:f+=noise(32,2)*.07+noise(64,1)*.036+noise(8,2)*.042
    else:f*=.66
    c=np.array(list(bytes.fromhex(h)))
    pixels=c*(1+f[:,:,None])
    if k in ['teal','sea','cream','ivory','red','iron','oak','deck','canvas','rust','blue','green']:
        chips=noise(16,8)+noise(4,2)*.95+noise(1,1)*.55
        pixels[chips>2.95]=np.array([168,119,79])*(1+f[chips>2.95,None])
    atlas[i//4*256:i//4*256+256,i%4*512:i%4*512+512]=pixels.clip(0,255)
Image.fromarray(atlas).save('Madeira.png')
lines=['units("m")','flat()']
parts={}
def fmt(v):return '('+','.join(str(round(float(x),6)) for x in v)+')'
def add(g,m,geo,pos=(0,0,0),rot=None):
    name=g+'_'+str(len(parts))
    parts[name]=[g,m]
    if rot:geo+=' | rot'+fmt(rot)
    color=fmt([x/255 for x in bytes.fromhex(palette[m])])
    lines.append(f'{name} = {geo} | move{fmt(pos)} | mat("{m}",color={color})')
def box(g,m,pos,size,b=.006,rot=None):
    geo='box'+fmt(size)
    if b:geo+=f' | bevel(all,{min(b,min(size)*.38):.6f},segs=1)'
    add(g,m,geo,pos,rot)
def cyl(g,m,pos,r,l,a='z',n=10):
    add(g,m,f'cyl({r},{l},segs={n},axis={a})',pos)
def ring(g,m,pos,r,w,rot=(90,0,0),n=16):
    add(g,m,f'torus({r},{w},segs={n},rings=8)',pos,rot)
def cord(g,m,pts,r=.014):
    add(g,m,'tube(['+','.join(map(fmt,pts))+f'],r={r})')
# Loft corresponding loops, triangulate non-planar strips before Sculta import.
def loft(g,m,loops):
    n=len(loops[0])
    verts=np.array(loops).reshape(-1,3)
    faces=[]
    for j in range(len(loops)-1):
        for i in range(n):
            a=j*n+i;b=j*n+(i+1)%n
            faces.extend([(a,b,b+n),(a,b+n,a+n)])
    for i in range(1,n-1):
        end=len(verts)-n
        faces.extend([(0,i+1,i),(end,end+i,end+i+1)])
    tri=verts[np.array(faces)]
    if (tri[:,0]*np.cross(tri[:,1],tri[:,2])).sum()<0:faces=[f[::-1] for f in faces]
    path=Path('.')/f'frame{len(parts)}.obj'
    path.write_text(''.join('v %.6f %.6f %.6f\n'%tuple(v) for v in verts)+''.join('f %d %d %d\n'%(a+1,b+1,c+1) for a,b,c in faces))
    add(g,m,f'load("{path}",yup=false)')
# Bow to transom. The raised stem rakes forward at the gunwale.
stations=[(-3,.055,.31),(-2.76,.42,.24),(-2.4,.77,.16),(-2.05,.951,.105),(-1.52,1.07,.058),(-.95,1.12,.026),(-.2,1.14,0),(.65,1.13,-.02),(1.5,1.09,-.03),(2.35,1.01,-.02),(3,.925,.015)]
levels=[(-.28,.065),(-.13,.56),(.005,.79),(.15,.88),(.285,.924),(.42,.95),(.555,.973),(.67,.986),(.742,.996),(.81,1),(.87,1)]
for s in [-1,1]:
    for j,m in enumerate('red red red sea teal sea teal cream teal oak'.split()):
        loops=[]
        for x,w,rise in stations:
            def point(k,off,dz):
                z,t=levels[k]
                return (x+max(0,-x-2.05)*(.87-z)*.38,s*(w*t+off),z+rise+dz)
            d=.022 if j==9 else 0
            loops.append([point(j,d,.001),point(j+1,d,-.001),point(j+1,-.069 if d else -.035,-.001),point(j,-.069 if d else -.035,.001)])
        loft('Hull',m,loops)
    for x,w,h in stations[4:-1]:
        box('Hull','wood',(x,s*(w-.105),.526+h),(.075,.078,.6),.009,(-s*7,0,0))
for j,m in enumerate('red red red sea teal sea teal cream teal oak'.split()):
    z,w=levels[j];z2,w2=levels[j+1]
    loft('Hull',m,[[(x,-.925*w,z+.015),(x,.925*w,z+.015),(x,.925*w2,z2+.014),(x,-.925*w2,z2+.014)] for x in (2.925,3)])
box('Hull','dark',(.24,0,-.266),(5.49,.105,.108),.026)
cord('Hull','oak',[(-2.59,0,-.01),(-2.78,0,.55),(-3,0,1.21)],.056)
def width(x):return np.interp(x,*np.array(stations).T[:2])
for i in range(16,31):
    x=-2.93+i*.192
    w=max(.05,width(x+.095)*.88-.023)
    box('Deck',['deck','oak','deck','pine'][i%4],(x,0,.179),(.19,2*w,.062),.004)
box('Deck','deck',(.075,0,.174),(.202,1.87,.062))
for i in range(6):
    x=-2.91+i*.164
    loft('Deck','deck', [[(u,-width(u)+.03,.866),(u,width(u)-.03,.866),(u,width(u)-.03,.91),(u,-width(u)+.03,.91)] for u in (x-.08,x+.08)])
box('Hull','wood',(2.981,0,.853),(.098,1.876,.073))
for x in (-2.57,2.72):
    z=.91 if x<0 else .21
    cyl('Cleat','brass',(x,0,z+.07),.06,.14)
    box('Cleat','brass',(x,0,z+.144),(.29,.067,.05),.015)
for x in (1.01,1.96):
    w=width(x)-.08
    for i in (-1,1):
        box('Seats','oak',(x+i*.073,0,.568),(.144,2*w,.063),.009)
        box('Seats','wood',(x,i*(w-.21),.377),(.21,.075,.34))
        for dx in (-.073,.073):cyl('Seats','brass',(x+dx,i*(w-.21),.602),.013,.008)
# Cabin: separate side panels leave actual openings for recessed glass.
for s in (-1,1):
    y=s*.88
    for i in range(16):
        x=-1.97+.15*i
        for a,b in ([(.69 if i<3 else .29,1.046),(1.37,1.59)] if i in [2,3,4,5,6,9,10,11,12,13] else [(.69 if i<3 else .29,1.59)]):
            box('Cabin','ivory',(x,y,(a+b)/2),(.15,.052,b-a),.003)
    for x in (-1.37,-.32):
        box('Windows','glass',(x,y,1.208),(.764,.023,.334),.01)
        for side in (-1,1):
            yy=y+side*.032
            for t in (-1,1):
                box('Windows','dark',(x,yy,1.208+t*.173),(.83,.04,.054),.012)
                box('Windows','dark',(x+t*.385,yy,1.208),(.06,.04,.334),.01)
                for u in (-1,1):
                    cyl('Windows','brass',(x+t*.38,yy+side*.021,1.208+u*.17),.013,.012,'y',8)
    box('Cabin','oak',(-.845,y,1.551),(2.49,.088,.091))
    for x in (-2.025,.325):box('Cabin','oak',(x,y,1.152),(.085,.093,.832))
    box('Cabin','ivory',(.33,s*.658,.892),(.066,.444,1.36))
    box('Cabin','wood',(.357,s*.458,.866),(.106,.065,1.32))
    g='DoorL' if s<0 else 'DoorR'
    for i in range(4):
        box(g,'oak',(.38,s*(.057+.105*i),.695),(.042,.105,.902),.004)
    for z in (.306,1.111,1.461):
        box(g,'wood',(.404,s*.213,z),(.05,.425,.072))
    for i in (.035,.212,.39):box(g,'wood',(.388,s*i,1.292),(.05,.052,.34))
    box(g,'glass',(.38,s*.21,1.29),(.02,.39,.294))
    for z in (.412,1.04):
        box(g,'iron',(.411,s*.36,z),(.02,.134,.046))
        cyl(g,'brass',(.425,s*.426,z),.018,.078)
    cyl(g,'brass',(.431,s*.067,.885),.029,.055,'x')
box('Cabin','wood',(.332,0,1.548),(.096,1.81,.097))
box('Cabin','ivory',(-2.013,0,1.112),(.056,1.745,.94))
for x in (-2.014,.33):
    box('Cabin','oak',(x,0,1.61),(.07,1.74,.098))
# Rolled canvas, shallow camber with stitched bands.
def canopy(x):
    return [[(x,y,1.744-.158*y*y+dz) for y,dz in [(a,-.066),(b,-.066),(b,0),(a,0)]] for a,b in zip(np.linspace(-.978,.978,9),np.linspace(-.978,.978,9)[1:])]
for a,b in zip(canopy(-2.135),canopy(.448)):loft('Roof','canvas',[a,b])
for x in [-2.108,-1.77,-.848,.077,.421]:
    cord('Roof','seam',[(x,y,1.742-.158*y*y) for y in np.linspace(-.982,.982,9)],.013)
for s in (-1,1):
    box('Roof','canvas',(-.844,s*.963,1.547),(2.586,.051,.107),.016)
    for x in [-1.77,-.848,.077]:
        ring('Roof','brass',(x,s*.985,1.52),.034,.009)
        cord('Roof','rope',[(x,s*.993,1.52),(x,s*.934,1.428),(x,s*.904,1.427)],.009)
# Berths
box('Cabin','wood',(-.91,0,.36),(2.14,1.61,.132))
for j,m in enumerate(('blue','rust','green')):
    y=(j-1)*.557
    box('Beds','linen',(-.919,y,.478),(2.064,.55,.103),.043)
    box('Beds',m,(-1.103,y,.56),(1.724,.552,.143),.064)
    box('Beds','linen',(-.052,y,.614),(.329,.477,.179),.076,(0,-6,j*4-4))
    for x in (-1.82,-1.774,-.359):
        box('Beds','cream',(x,y,.632),(.021,.47,.005),.001)
    box('Beds',m,(-.299,y,.627),(.122,.54,.053),.021)
# Tires and mooring lines
for s in (-1,1):
    for x in (-1.32,1.61):
        y=s*(width(x)+.07)
        ring('Fenders','rubber',(x,y,.523),.225,.072)
        ring('Fenders','iron',(x,y+s*.065,.523),.216,.009)
        for dx in (-.021,.021):
            cord('Fenders','rope',[(x+dx,y,.681),(x+dx,y+s*.087,.717),(x+dx,y+s*.07,.83),(x+dx,y,.925 if x<0 else .867),(x+dx,y-s*.16,.925 if x<0 else .867),(x+dx,y-s*.225,.732)],.019)
for i in range(5):ring('Mooring','rope',(2.53,-.486,.236+i*.039),.231,.023,(0,0,0),24)
cord('Mooring','rope',[(2.31,-.49,.393),(2.277,-.334,.37),(2.31,-.192,.243),(2.46,-.123,.236),(2.68,-.109,.237),(2.747,-.013,.265)],.021)
box('Locker','oak',(2.567,.529,.39),(.46,.426,.354),.023)
box('Locker','deck',(2.567,.529,.591),(.487,.449,.061),.015)
for x in (2.409,2.725):box('Locker','iron',(x,.529,.598),(.049,.456,.063))
# Oil lamp
cord('Lamp','iron',[(.379,-.65,1.396),(.553,-.65,1.396),(.553,-.65,1.34)],.015)
ring('Lamp','brass',(.553,-.65,1.286),.061,.009,(0,90,0))
for z,r,h,m in [(1.048,.094,.038,'iron'),(1.081,.083,.03,'brass'),(1.151,.066,.122,'light'),(1.216,.091,.022,'iron'),(1.24,.06,.035,'brass')]:
    cyl('Lamp',m,(.553,-.65,z),r,h)
for i in range(4):cyl('Lamp','iron',(.553+.071*cos(i*pi/2),-.65+.071*sin(i*pi/2),1.152),.006,.144,'z',6)
# Outboard and tiller
box('Motor','iron',(3.061,0,.721),(.12,.389,.258),.022)
box('Motor','silver',(3.169,0,.787),(.236,.2,.133),.017)
box('Motor','iron',(3.314,0,.861),(.553,.419,.14),.052)
box('Motor','red',(3.314,0,.944),(.548,.415,.076),.026)
box('Motor','iron',(3.314,0,1.075),(.55,.418,.217),.079)
for i in range(4):box('Motor','black',(3.59,0,1.004+i*.025),(.012,.21,.012),.003)
cord('Motor','iron',[(3.24,.16,.836),(3.067,.274,.961),(2.707,.294,.94)],.029)
cyl('Motor','rubber',(2.705,.294,.941),.042,.261,'x')
box('Motor','iron',(3.315,0,.312),(.217,.177,1.038),.046)
box('Motor','iron',(3.369,0,-.059),(.425,.269,.041),.014)
cyl('Motor','iron',(3.343,0,-.194),.081,.322,'x')
cyl('Prop','brass',(3.55,0,-.194),.052,.146,'x')
for a in [0,120,240]:
    box('Prop','brass',(3.547,-.105*sin(a*pi/180),-.194+.105*cos(a*pi/180)),(.039,.09,.165),.019,(a,0,24))
# Switchable details for the hit and the subsequent repair
cyl('Hit','oak',(3.4,-.21,1.046),.058,.009,'y',9)
cyl('Hit','black',(3.4,-.217,1.046),.038,.009,'y',7)
cord('Hit','dark',[(-2.014,-.956,.732),(-1.902,-.987,.657),(-1.885,-.977,.58),(-1.744,-.98,.504)],.015)
box('Repair','silver',(3.4,-.214,1.045),(.156,.017,.108))
for x in (3.35,3.45):cyl('Repair','brass',(x,-.224,1.049),.012,.013,'y')
box('Repair','pine',(-1.876,-.992,.613),(.45,.039,.192),.009,(-8,0,-13))
Path('Barco.pipe').write_text('\n'.join(lines)+'\n')
Path('build/data.json').write_text(json.dumps([parts,list(palette)]))
groups=[lines[2:12],lines[12:22],lines[22:32],lines[32:95],lines[95:222],lines[222:]]
with open('build/sculta.log','w') as log, open('build/boat.obj','w') as combined:
    count=0
    for i,group in enumerate(groups):
        stem=f'build/part{i}'
        Path(stem+'.pipe').write_text('\n'.join(lines[:2]+group)+'\n')
        subprocess.run(['sculta','eval','--scene','--pivot','origin','-o',stem+'.obj',stem+'.pipe'],stdout=log,check=True)
        offset=count
        for line in Path(stem+'.obj').read_text().splitlines():
            if line.startswith('v '):count+=1
            if line.startswith('f '):line='f '+' '.join(str(int(p.split('/')[0])+offset) for p in line.split()[1:])
            if line.startswith(('v ','o ','f ')):print(line,file=combined)
