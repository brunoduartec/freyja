"""Fachadas de Freyja. Execute no Blender em modo Objeto. Unidade em metros.
O eixo -Y aponta para a rua. Origem no apoio da peça contra a parede.
"""
import bpy, math, random
from pathlib import Path
from mathutils import Vector
from math import sin, cos, tau
src = Path(__file__).resolve().parent
out = src.parents[2] / 'Freyja/Assets/_Project/Art/ExterioresVila'
out.mkdir(parents=True, exist_ok=True)
scene = bpy.data.scenes.new("Vila à beira-mar")
layer = scene.view_layers[0]
rng = random.Random(42)
atlas = bpy.data.images.load(str(out.parent/'InterioresVila/Tramas.png'),check_existing=False)
atlas.pack()
mat = bpy.data.materials.new("Esmaltes e madeira")
mat.use_nodes = True
tree = mat.node_tree
tex = tree.nodes.new('ShaderNodeTexImage')
tex.image = atlas
tex.interpolation = 'Closest'
tree.links.new(tex.outputs['Color'],tree.nodes.get('Principled BSDF').inputs['Base Color'])
V,F,U=[],[],[]
def face(pts,c):
    F.append(tuple(range(len(V),len(V)+len(pts))))
    V.extend(pts)
    if c<0:
        u,v=(-1-c)*64+.5,.5
        w,h=63,95
    else:
        u,v=c%8*32+2,194+c//8*16
        w,h=27,11
    U.extend([((u+w*a)/256,(v+h*b)/256) for a,b in [(0,0),(1,0),(1,1),(0,1)][:len(pts)]])
def block(x,y,z,w,d,h,c,r=0,top=None,front=None):
    p=[(x+a*w*cos(r)-b*d*sin(r),y+a*w*sin(r)+b*d*cos(r),z+l*h) for l in (0,1) for a,b in [(-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5)]]
    for i in range(4):
        j=(i+1)%4
        face([p[i],p[j],p[j+4],p[i+4]],front if i==0 and front is not None else c)
    face(p[4:],top if top is not None else c)
    face(p[3::-1],c)
def turned(x,y,z,rings,n=12,ratio=1):
    last=None
    for ht,rad,col in rings:
        pts=[(x+rad*cos(i*tau/n),y+ratio*rad*sin(i*tau/n),z+ht) for i in range(n)]
        for i in range(n):
            j=(i+1)%n
            if last:
                face([last[i],last[j],pts[j],pts[i]],col)
            else:
                face([(x,y,z+ht),pts[j],pts[i]],col)
        last=pts
    for i in range(n):face([(x,y,z+ht),pts[i],pts[(i+1)%n]],col)
def finish(name):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(V,[],F)
    mesh.materials.append(mat)
    mesh.update()
    assert not mesh.validate() and len(U)==len(mesh.loops)
    uv=mesh.uv_layers.new()
    for loop,xy in zip(uv.data,U):loop.uv=xy
    obj=bpy.data.objects.new(name,mesh)
    obj.location=(len(scene.objects)%4*3,len(scene.objects)//4*3,0)
    scene.collection.objects.link(obj)
    V.clear();F.clear();U.clear()

def rod(a,b,r,c,n=6,r2=None,end=None):
    a,b=Vector(a),Vector(b)
    k=(b-a).normalized()
    u=k.orthogonal().normalized()
    v=k.cross(u)
    ring=[u*cos(tau*i/n)+v*sin(tau*i/n) for i in range(n)]
    for i,m in enumerate(ring):
        p=ring[i-1]
        d=r if r2 is None else r2
        face([a+r*p,a+r*m,b+d*m,b+d*p],c)
        face([a,a+r*m,a+r*p],c)
        face([b,b+d*p,b+d*m],c if end is None else end)

def leaf(x,y,z,angle,l,h,c,w):
    p=Vector((x,y,z))
    a=Vector((cos(angle),sin(angle),0))
    b=Vector((-sin(angle),cos(angle),0))*w
    mid=p+a*l*.56+Vector((0,0,h*.58+.045))
    tip=p+a*l+Vector((0,0,h))
    for quad in [[p,mid-b,tip],[p,tip,mid+b]]:
        face(quad,17 if c==16 else c)
        face(quad[::-1],c)

def blossom(x,y,z,r,c,n=(0,-.84,.55),spin=0):
    # Cinco pétalas largas e um miolo, voltados para n (por padrão, a rua e um pouco para cima).
    center=Vector((x,y,z))
    n=Vector(n).normalized()
    u=n.orthogonal().normalized()
    v=n.cross(u)
    def pt(a,k,h=0):
        return center+(u*cos(a)+v*sin(a))*r*k+n*r*h
    for j in range(5):
        a=j*tau/5+spin
        petal=[pt(a,.1),pt(a-.55,.7,.16),pt(a,1,.05),pt(a+.55,.7,.16)]
        face(petal,c)
        face(petal[::-1],c)
    rod(center,center+n*r*.3,r*.3,31,5,r*.2)

def bush(x,y,z,w,c,n=15):
    # Moita redonda: folhas largas do pé à borda e flores por cima, viradas para fora.
    size=[rng.uniform(.53,1.08) for j in range(n)]
    for j in range(n):
        a=j*2.4
        q=math.sqrt((j+.5)/n)
        leaf(x+w*.4*q*cos(a),y+w*.4*q*sin(a),z,a,w*(.35+.45*size[j]),w*(1.25-.95*q),18 if j%3==1 else 17,w*.3)
    if not c:return
    count=7 if w<.2 else 15
    for k in range(count):
        a=k*2.4+.7
        q=math.sqrt((k+.4)/count)
        p=(x+w*.95*q*cos(a),y+w*.85*q*sin(a),z+w*(1.5-.85*q*q))
        blossom(*p,min(w*.4,.072)*(.85+.3*size[k%n]),c if k%3 else {14:13,7:6}.get(c,c),(cos(a)*q,sin(a)*q-.35,.95),k)

def pot(x,y,z,r,c,n=9):
    turned(x,y,z,[(0,r*.66,1),(r*1.1,r*.95,3),(r*1.12,r,5),(r*1.3,r,13),(r*1.3,r*.85,4),(r*1.17,r*.83,0)],n)
    bush(x,y,z+r*1.2,r*1.07,c,20)

for name,color,wood in [('Geranios',14,9),('Margaridas',7,3),('Temperos',None,10)]:
    for x in [-.36,.36]:
        block(x,-.155,0,.075,.34,.065,1)
        rod((x,0,-.136),(x,-.28,.04),.042,2,4)
    block(0,-.165,.063,1.08,.29,.20,wood,top=0)
    block(0,-.17,.24,1.14,.33,.043,4,top=1)
    for x in [-.44,.44]:
        block(x,-.321,.07,.057,.024,.17,5)
    for j in range(5):
        bush(.21*(j-2),-.17,.277,.164,color,12)
    for x in [-.32,.22]:
        for k in range(6):
            leaf(x,-.32,.26-.037*k,k*3,.095,-.12,17+k%2,.035)
    finish(name)

pot(-.13,-.303,0,.26,14)
pot(.204,-.48,0,.123,7)
finish('Vasos')
pot(0,-.3,0,.255,None)
for j in range(11):
    leaf(0,-.3,.32,j*2.4,.33,.76-j*.055,16+j%4,.064)
finish('Babosa')

for s in (-1,1):
    for y in (-.1,-.415):
        block(.59*s,y,-.075,.085,.085,.5,2)
    block(.59*s,-.26,.335,.11,.45,.075,1)
    block(.59*s,-.081,.4,.085,.081,.48,2)
for j in range(3):
    block(0,-.13-.14*j,.412,1.47,.132,.063,3+j%2)
for j in range(2):
    block(0,-.082,.55+j*.169,1.46,.082,.14,9+j)
    for x in [-.59,.59]:rod((x,-.123,.62+j*.169),(x,-.14,.62+j*.169),.021,5)
block(.36,-.263,.477,.55,.37,.043,21,top=-3)
block(.36,-.462,.355,.55,.025,.165,21,front=-3)
finish("Banco")

# Lenha cortada e coberta, com as pontas voltadas para a rua.
for s in [-1,1]:
    block(.67*s,-.279,-.061,.076,.42,.82,2)
block(0,-.28,.05,1.45,.46,.08,1)
for j in range(4):
    for i in range(8-j%2):
        x=(i-3.5+j%2*.5)*.157
        z=.202+j*.132
        rod((x,-.07,z),(x,-rng.uniform(.46,.56),z),rng.uniform(.07,.079),1+i%2,7,end=[5,4,29][(i+j)%3])
for j in range(3):
    block(0,-.14-.18*j,.699,1.56,.173,.056,2+j%2)
finish("Lenha")

# Mãos francesas, varal arqueado e tecidos presos em dois pontos.
for x in [-1.17,1.17]:
    block(x,-.31,.83,.06,.66,.062,2)
    rod((x,0,.49),(x,-.49,.85),.035,3,4)
def line(x):return .73+.14*(x/1.17)**2
for j in range(8):
    x=-1.17+j*.2925
    rod((x,-.57,line(x)),(x+.2925,-.57,line(x+.2925)),.014,5,5)
for x,w,h,c in [(-.81,.52,.62,-2),(-.316,.31,.39,6),(.186,.532,.73,-1),(.84,.54,.54,22)]:
    for i in [-1,1]:block(x+i*w*.39,-.573,line(x+i*w*.39)-.04,.035,.052,.105,4)
    for j in range(4):
        v=[((j+k)*.25)*w+x-w*.5 for k in [0,1]]
        a,b=v
        bottom=lambda u:(u+.06,-.64+.046*sin(27*u),line(u)-h)
        q=[bottom(a),bottom(b),(b,-.57,line(b)),(a,-.57,line(a))]
        face(q,c if c>=0 else (9 if c==-1 else 13))
        face(q[::-1],c if c>=0 else 9)
        if c<0:
            for k in [-.09,-.045]:
                face([(u+.06,-.645+.046*sin(27*u),line(u)-h-k-d) for u,d in [(a,0),(b,0),(b,-.021),(a,-.021)]],6)
finish('Varal')

for j in range(3):
    block(0,-.07,.17+.52*j,1.24,.082,.072,3)
for j in range(5):
    block(-.53+.265*j,-.13,.025,.055,.063,1.52,4)
for i in range(4):
    last=None
    for k in range(13):
        x=-.45+.305*i+.078*sin(k*.83+i)
        z=.12+.113*k
        if last:rod(last,(x,-.168,z),.018,17,4)
        last=(x,-.168,z)
        leaf(x,-.17,z,-.65 if k%2 else 3.73,.19,.1,17+(k+i)%3,.082)
        if (k+i*2)%4==0:blossom(x,-.246,z,.089,14 if i%2 else 15)
finish('Trepadeira')

# Toldo de lona com barrado. A viga frontal fica acima da passagem.
for s in (-1,1):
    rod((s*1.54,0,.02),(s*1.54,-.94,.09),.035,2)
    rod((s*1.54,-.02,-.26),(s*1.54,-.80,.1),.026,3)
block(0,-.94,.084,3.35,.065,.068,1)
for j in range(11):
    x=(j-5)*.30
    c=13 if j%2 else 6
    for a,b in zip([(0,.66),(-.42,.48),(-.79,.27)],[(-.42,.48),(-.79,.27),(-1.01,.12)]):
        q=[(x-.15,*a),(x-.15,*b),(x+.15,*b),(x+.15,*a)]
        face(q,c)
        face(q[::-1],12 if j%2 else 5)
    block(x,-1.018,-.05,.3,.025,.175,c)
    q=[(x-.15,-1.022,-.05),(x-.09,-1.022,-.112),(x+.09,-1.022,-.112),(x+.15,-1.022,-.05)]
    face(q,c)
    face(q[::-1],c)
finish('Toldo')

def board(w,h):
    block(0,-.074,.026,w,.112,h,2,front=8)
    for s in [-1,1]:
        block((w*.5-.03)*s,-.135,0,.065,.052,h+.043,4)
    for z in [0,h]:
        block(0,-.134,z,w+.045,.058,.051,4)
board(1.37,.80)
for x,z,w,h,c in [(-.404,.48,.32,.45,6),(0,.43,.31,.55,22),(.399,.51,.326,.40,5),(.32,.22,.245,.192,7)]:
    block(x,-.15,z-h*.5,w,.022,h,c)
    for k in range(3):
        block(x,-.167,z+h*.19-k*h*.19,w*(.67-.13*k),.017,.021,2 if k else 12)
    block(x,-.177,z+.38*h,.043,.02,.033,13)
block(0,-.13,.852,1.56,.31,.085,9)
finish('Mural')

# Pão em relevo na placa e fornada sobre cavaletes.
def loaf(x,y,z,l,r):
    rod((x-l,y,z),(x+l,y,z),r,4,9)
    for s in [-1,1]:
        rod((x+s*l,y,z),(x+s*(l+.063),y,z),r,4,9,.52*r,3)
    for i in [-1,0,1]:
        rod((x+l*i*.58-.032,y-r*.97,z),(x+l*i*.58+.035,y-r*.35,z+r*.93),.016,6,5)
board(1.07,.52)
loaf(0,-.204,.272,.298,.147)
finish('Padaria')
for x in [-.56,.56]:
    for y in [-.1,-.53]:
        block(x,y,-.08,.076,.075,.9,2)
    block(x,-.312,.25,.063,.48,.056,3)
block(0,-.32,.715,1.36,.56,.1,3,top=5)
for x in [-.324,.324]:
    for j in range(2):
        loaf(x,-.215-j*.205,.903,.182,.09)
    loaf(x,-.32,1.05,.178,.092)
block(0,-.604,.773,1.4,.045,.116,3)
finish('Fornada')

def ring(x,y,z,r,c,n=16,t=.025):
    for j in range(n):
        a,b=tau*j/n,tau*(j+1)/n
        rod((x+r*cos(a),y,z+r*sin(a)),(x+r*cos(b),y,z+r*sin(b)),t,c if isinstance(c,int) else c[j//2%2],5)
ring(0,-.128,.4,.32,[6,13],16,.081)
for j in [-1,1]:
    block(.27*j,-.049,.28,.07,.11,.28,2)
finish('Boia')
for z in [.45,1.29]:
    block(0,-.067,z,1.263,.136,.086,2)
for j,x in enumerate([-.41,-.114,.19]):
    rod((x,-.17,.095),(x,-.17,1.84-j*.087),.037,4,7)
    block(x,-.17,.04,.194,.075,.55,9+j,top=4)
    block(x,-.172,.166,.198,.081,.062,6)
    block(x,-.17,1.798-j*.087,.143,.069,.075,2)
for j in range(3):
    ring(.40,-.184-j*.045,1.057,.19,3+j,10,.031)
finish('Remos')
for x in [-.81,.81]:block(x,-.08,.962,.058,.192,.078,2)
for j in range(8):
    x=(j-4)*.202
    bottom=.81+.19*(x/.81)**2
    rod((x,-.164,bottom),(x+.202,-.164,.81+.19*((x+.202)/.81)**2),.018,4,5)
    if j==0:continue
    z=bottom-.18-(j%3)*.143
    rod((x,-.164,bottom),(x,-.164,z),.012,4,4)
    turned(x,-.164,z-.221,[(0,.042,8),(.045,.079,6),(.17,.076,13 if j%2 else 10),(.2,.044,6),(.234,.027,2)],7)
finish('Flutuadores')

board(1.27,.84)
ring(-.279,-.194,.425,.256,25,12,.031)
for j in range(4):
    a=j*tau/8
    rod((-.279+.26*cos(a),-.194,.425+.26*sin(a)),(-.279-.26*cos(a),-.194,.425-.26*sin(a)),.017,4)
rod((-.279,-.18,.425),(-.279,-.255,.425),.066,5)
for j in range(3):
    x=.143+j*.155
    block(x,-.19,.164+.073*j,.052,.054,.338,4)
    block(x,-.19,.47+.073*j,.122,.078,.083,26)
finish('Oficina')

# Uma luz de latão sobre braço de ferro. Sem ponto de luz adicional.
block(0,-.043,.31,.168,.095,.312,8)
rod((0,-.055,.574),(0,-.417,.574),.029,8,5)
rod((0,-.055,.34),(0,-.334,.574),.023,8,5)
turned(0,-.38,0,[(0,.058,8),(.056,.164,9),(.104,.131,8),(.308,.15,6),(.33,.191,8),(.452,.052,9),(.52,.026,5),(.587,.022,8)],6)
for i in range(6):
    a=tau*i/6
    rod((.131*cos(a),-.38+.131*sin(a),.09),(.151*cos(a),-.38+.151*sin(a),.328),.014,8,4)
finish('Arandela')

# Feixes no beiral.
block(0,-.053,.52,1.16,.14,.063,3)
for i in range(5):
    x=(i-2)*.223
    z=.516-(i%2)*.077
    rod((x,-.138,.57),(x,-.173,z-.314),.018,5,5)
    for j in range(6):
        a=j*2.4
        p=(x+.07*cos(a),-.173+.06*sin(a),z-.19-.037*j)
        rod(p,(p[0]+.04*cos(a),p[1],p[2]-.133),.048,(13,14,12)[j%3] if i%2 else (17,18)[j%2],5,.009)
finish('Colheita')

with bpy.context.temp_override(scene=scene,view_layer=layer):
    layer.update()
    bpy.ops.export_scene.fbx(filepath=str(out/'Fachadas.fbx'),object_types={'MESH'},use_selection=False,use_mesh_modifiers=False,add_leaf_bones=False,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='RELATIVE')
    bpy.data.libraries.write(str(src/'Fachadas.blend'),{scene},fake_user=True,compress=True)
result={'pecas':len(scene.objects),'faces':sum(len(o.data.polygons) for o in scene.objects)}

