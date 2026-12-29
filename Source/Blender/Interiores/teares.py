"""Kit doméstico da ilha. Executar no Blender com uma cena temporária isolada."""
import bpy, math, random, pathlib
from mathutils import Vector
from math import sin, cos, tau
src = pathlib.Path(__file__).resolve().parent
out = src.parents[2] / 'Freyja/Assets/_Project/Art/InterioresVila'
out.mkdir(parents=True, exist_ok=True)
rng = random.Random(125)
scene = bpy.data.scenes.new('Interiores da vila')
layer = scene.view_layers[0]
# Atlas em pixels. Faixas de cerâmica, madeira, folhas, papel e três tecidos.
colors = '442e28 674134 8a5035 ad6940 d18e58 e4bb7d f8e2ae fff3d5 273d42 285a60 43837d 78afa0 862f25 b5482d dc7545 f2ae45 35492e 557133 859742 b7bb56 2e405b 547693 a1bdc1 794253 49372e 736652 9e977a 54342d 945d3b c8a369 eaca97 f1c457'.split()
pigment = [tuple(int(c[j:j+2],16)/255 for j in (0,2,4)) for c in colors]
atlas=bpy.data.images.new('Tecidos e esmaltes',256,256,alpha=False)
pixels=[]
for y in range(256):
    for x in range(256):
        u,v=x%64,y%96
        if y>=192:
            k=(y-192)//16*8+x//32
            grain=rng.uniform(.94,1.04) + (.04 if (x+2*y)%9==0 else 0)
        else:
            base,dark,light,trim=[(9,8,6,14),(13,12,6,15),(20,8,5,11),(17,16,6,5)][x//64]
            a,b=min(u,63-u),min(v,95-v)
            dist=abs((u-1)%21-10)+abs((v-6)%28-14)
            k=base
            if dist in [7,8,10]:k=light
            if dist<5:k=trim if dist>1 else dark
            if a<=5 or b<=6:k=dark if a in (0,1,4) or b in (0,1,5) else light
            if a>5 and b in (7,9,10):k=trim
            if a>5 and b in (11,12,13):k=dark if (u//3+b)%2 else light
            if x//64==3:
                k=[8,9,10,11,22,21,20,6,15,6,11,9][min(11,v//8)]
                if v>51 and (u-45)**2+(v-71)**2<81:k=15
                if 39<v<53+sin(u/8)*5 and u<35:k=16
                if v<41 and (u*17+v*41)%47<3:k=6
                if 30<u<53 and 28<v<32:k=1
                if 32<v<57 and 0<44-u<(57-v)*.45:k=7
                if 32<v<53 and 0<u-44<(53-v)*.32:k=14
            grain=rng.uniform(.92,1.08)*(.93 if (u+v)%2 else 1)
        pixels.extend([min(1,c*grain) for c in pigment[k]]+[1])
atlas.pixels[:]=pixels
atlas.filepath_raw=str(out/'Tramas.png')
atlas.file_format='PNG'
atlas.save()
atlas.pack()
mat=bpy.data.materials.new("Tramas da vila")
mat.use_nodes=True
tree=mat.node_tree
tex=tree.nodes.new('ShaderNodeTexImage')
tex.image=atlas
tex.interpolation='Closest'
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
    obj.location=(len(scene.objects)%4*2,len(scene.objects)//4*2,0)
    scene.collection.objects.link(obj)
    V.clear();F.clear();U.clear()
for i,name in enumerate(['Mare','Barro','Anil']):
    block(0,0,0,1,1.5,.012,1,top=-1-i)
    for s in (-1,1):
        for j in range(24):
            block((j-11.5)*.04,s*.775,.001,.024,.058+rng.random()*.018,.006,6)
    finish('Tapete_'+name)
# Folhagem nervurada e flores sobre vasos de barro.
for flower in (False,True):
    turned(0,0,0,[(0,.088,2),(.15,.12,13),(.155,.132,5),(.18,.132,4),(.18,.11,3),(.16,.11,0)])
    for j in range(17):
        a=j*2.4
        t=Vector((cos(a),sin(a),0))
        right=Vector((-sin(a),cos(a),0))
        start=Vector((0,0,.16))+t*.02
        mid=start+t*.095+Vector((0,0,.13+rng.random()*.09))
        tip=start+t*(.12+rng.random()*.12)+Vector((0,0,.14+rng.random()*.17))
        for side in (-1,1):
            edge=mid+right*.045*side-Vector((0,0,.022))
            pts=[start,mid,tip,edge]
            for k in (0,2):
                tri=[pts[k],mid,edge]
                face(tri,17+j%2);face(tri[::-1],16+j%2)
    if flower:
        for j in range(6):
            x,y=.097*cos(j*2.4),.097*sin(j*2.4)
            z=.43+rng.random()*.14
            block(x,y,.16,.009,.009,z-.16,17)
            for l in range(5):
                turned(x+.029*cos(l*tau/5),y+.029*sin(l*tau/5),z,[(0,.018,14),(.024,.026,15)],5)
            turned(x,y,z+.01,[(0,.021,4),(.02,.016,12)],6)
    finish('Flor_de_sol' if flower else 'Manjericao')
block(0,0,0,.54,.04,.45,1)
block(0,-.022,.032,.48,.01,.386,5,front=-4)
finish('Veleiro')
# Louça esmaltada sobre tábua.
block(0,0,0,.48,.25,.025,3)
turned(-.09,0,.025,[(0,.059,9),(.09,.098,10),(.135,.092,6),(.205,.05,10),(.24,.05,9),(.25,.06,6),(.25,.045,6),(.21,.045,8)])
for x,y in [(.058,-.055),(.16,.038)]:
    turned(x,y,.025,[(0,.035,10),(.076,.048,6),(.08,.038,10),(.064,.038,1)],9)
finish('Moringa')
for i,c in enumerate((9,13,20)):
    block(0,0,i*.052,.36-i*.02,.25,.05,c,.035*i)
    block(-.108,-.002,i*.052+.001,.024,.257,.051,6,.035*i)
finish('Roupa_dobrada')
for x in (-.071,.071):
    block(x,0,0,.142,.185,.02,2)
    block(x,0,.02,.137,.177,.012,7)
    for j in range(5):block(x,.048-j*.019,.032,.092,.005,.001,25)
block(.021,-.025,.034,.17,.013,.013,15,-.63)
block(.102,-.084,.034,.027,.012,.012,0,-.63)
finish('Caderno_e_lapis')
def tray():
    block(0,0,0,.61,.38,.028,2)
    for j in range(2):
        for s in (-1,1):
            block(0,.18*s,.03+j*.064,.6,.023,.053,3+j)
            block(.293*s,0,.03+j*.064,.022,.34,.053,4-j)
    for a in (-.27,.27):
        for b in (-.15,.15):block(a,b,0,.037,.035,.17,2)
tray()
for j in range(3):
    for l in range(2):
        x,y=(j-1)*.165,l*.14-.07
        turned(x,y,.04,[(0,.066,4),(.108,.081,4),(.156,.072,5),(.18,.036,6)],9,.88)
        block(x,y,.218,.068,.012,.006,3,.5)
finish('Paes')
tray()
for j in range(4):
    y=j*.078-.115
    for k in range(8):
        a,b=k*tau/8,(k+1)*tau/8
        def rim(t):return (.14*cos(t)+.04,y+.04*sin(t),.14)
        for sign,c in [(-1,21),(1,22)]:
            p=[(.04,y,.14+sign*.06),rim(a),rim(b)]
            face(p if sign>0 else p[::-1],c)
        face([(-.11,y,.14),(-.21,y-.04,.16),(-.21,y+.04,.16)],9)
    block(.13,y,.158,.014,.014,.014,0)
finish('Pescado')
tray()
for j in range(36):
    turned(rng.uniform(-.25,.25),rng.uniform(-.13,.13),.086,[(0,.034,5),(.045,.026,15)],5)
finish('Milho')
# Lavatório estreito com bacia esmaltada, toalhas e saboneteira.
for x in (-.263,.263):
    for y in (-.177,.177):
        block(x,y,0,.065,.065,.76,2)
        block(x,y,.02,.073,.072,.06,1)
block(0,0,.12,.556,.37,.047,3)
block(0,0,.68,.588,.412,.082,2)
block(0,0,.76,.64,.458,.044,4)
block(0,-.212,.689,.48,.024,.058,3)
for j,c in enumerate([10,6,13]):
    block(-.05,0,.168+.063*j,.32,.27,.06,c)
    block(-.12,-.137,.168+.063*j,.023,.01,.06,7)
turned(-.047,-.023,.804,[(0,.114,8),(.086,.186,10),(.125,.204,6),(.139,.207,9),(.139,.186,9),(.117,.18,7),(.032,.105,6)],16,.87)
turned(-.047,.161,.804,[(0,.042,3),(.025,.042,5),(.029,.024,2),(.264,.024,4),(.279,.019,5)],8)
block(-.047,.094,1.045,.044,.152,.042,4)
block(-.047,.025,1.003,.041,.04,.07,3)
block(-.047,.161,1.083,.113,.024,.022,5)
block(.218,-.095,.804,.133,.087,.02,9)
block(.218,-.095,.824,.094,.063,.037,7)
finish('Lavatorio')
# Pia de cozinha. A frente fica em -Y, com o espelho e os registros do lado da parede.
for x in (-.456,.456):
    for y in (-.231,.231):
        block(x,y,0,.096,.09,.81,2)
        block(x,y,.014,.104,.096,.08,1)
block(0,0,.149,1,.517,.61,8)
block(0,0,.124,1.035,.546,.066,3)
block(0,0,.753,1.043,.548,.023,3)
for s in (-1,1):
    block(s*.246,-.272,.206,.476,.046,.537,9)
    block(s*.246,-.299,.255,.403,.018,.438,10)
    for j in (-1,0,1):
        block(s*.246+j*.099,-.309,.256,.009,.007,.437,9)
    block(s*.079,-.329,.593,.048,.052,.057,5)
    block(s*.079,-.358,.591,.068,.018,.063,15)
# Tampo de louça, escorredor à esquerda e cuba rebaixada.
block(-.399,0,.796,.322,.63,.089,6,top=7)
block(.502,0,.796,.116,.63,.089,6,top=7)
block(.103,-.276,.796,.682,.078,.089,6,top=7)
block(.103,.235,.796,.682,.160,.089,6,top=7)
block(0,.287,.885,1.12,.056,.074,6,top=7)
for j in range(5):
    block(-.499+.05*j,-.035,.885,.015,.349,.005,6)
def rim(w,d,z):
    return [(.103+x*w,-.041+y*d,z) for x,y in [(-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5)]]
outer,inner=rim(.682,.392,.885),rim(.551,.285,.784)
for i in range(4):
    j=(i+1)%4
    face([outer[i],outer[j],inner[j],inner[i]],22 if i%2 else 11)
face(inner,22)
turned(.103,-.041,.784,[(0,.041,8),(.008,.032,25)],8)
# Torneira de latão arqueada com bica vertical e dois registros de porcelana.
turned(.103,.208,.885,[(0,.065,2),(.021,.062,5),(.04,.034,4),(.226,.033,5)],10)
for x in (-.072,.278):
    turned(x,.211,.885,[(0,.047,3),(.023,.042,5),(.067,.021,4),(.076,.029,5)],8)
    block(x,.211,.961,.119,.042,.032,7)
    block(x,.211,.961,.042,.101,.033,7)
prev=None
for j in range(11):
    a=j*tau/20
    ring=[(.103+.031*cos(b),.083+(.125+.031*sin(b))*cos(a),
           1.111+(.125+.031*sin(b))*sin(a)) for b in (k*tau/8 for k in range(8))]
    if prev:
        for k in range(8):
            h=(k+1)%8
            face([prev[k],prev[h],ring[h],ring[k]],5 if k<5 else 4)
    prev=ring
turned(.103,-.042,1.045,[(0,.041,1),(.039,.041,4),(.047,.032,5),(.068,.032,5)],8)
finish('Pia_cozinha')
with bpy.context.temp_override(scene=scene,view_layer=layer):
    layer.update()
    bpy.ops.export_scene.fbx(filepath=str(out/'Casa_e_oficios.fbx'),object_types={'MESH'},use_selection=False,use_mesh_modifiers=False,add_leaf_bones=False,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='RELATIVE')
    bpy.data.libraries.write(str(src/'Casa_e_oficios.blend'),{scene},fake_user=True,compress=True)
result={'pecas':len(scene.objects),'faces':sum(len(o.data.polygons) for o in scene.objects)}
