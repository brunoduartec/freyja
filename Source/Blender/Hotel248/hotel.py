"""Blender -b --factory-startup -P hotel.py. Cenário em metros (coordenadas Unity)."""
from pathlib import Path
from math import sin, cos, tau, pi
from random import Random
import bpy
from mathutils import Vector

src = Path(__file__).resolve().parent
dest = src.parents[2] / 'Freyja/Assets/_Project/Resources/Hotel248'
rng = Random(248)
pick, rand = rng.choice, rng.uniform
assert bpy.app.background
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene = bpy.context.scene
scene.name = 'Continente'
scene.unit_settings.system = 'METRIC'

colors = dict(
    Ferro='222432', Bronze='855233', Ouro='e9a355', Chama='ffd681', Vidro='ffb054',
    Cal='e4d1b2', Areia='c9b49a', Sombra='88796f', Cantaria='a9978f', Junta='554a51',
    Marfim='eee4c7', Esmalte='c1d1d0', Cobalto='225080', Azul='4885a0',
    Pinho='235255', Verde='327475', Sulco='182e39', Noz='473038', Cedro='764736',
    Couro='a56135', Lona='c4832f', Alca='ebae4c', Corda='ba926a', Linho='dfdcd3',
    Laje1='79818b', Laje2='6b7482', Laje3='827e7d', Laje4='897469',
    Tabua1='56484a', Tabua2='6e5652', Tabua3='66504b', Tabua4='77605b',
    Folha='386148', Lima='7d944b', Musgo='25504a', Rosa='c23364', Flor='ef5682',
    Vaso='ad5337', Telha='874436', Costa='40536a', Monte='32455b', Nuvem='52677c'
)
materials = {}
for name, color in colors.items():
    m = bpy.data.materials.new(name)
    rgb = tuple((v / 255) ** 2.2 for v in bytes.fromhex(color)) + (1,)
    m.diffuse_color = rgb
    if bpy.app.version < (5, 0):
        m.use_nodes = True
    bsdf = m.node_tree.nodes.get('Principled BSDF')
    bsdf.inputs['Base Color'].default_value = rgb
    bsdf.inputs['Roughness'].default_value = .36 if name.startswith(('Laje', 'Tabua')) else .84
    materials[name] = m

verts, faces, slots = [], [], []


def finish(name, origin=(0, 0, 0)):
    # FBX -Z/Y, Unity espelha X.
    x, y, z = origin
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([(x-i, z-k, j-y) for i, j, k in verts], [], faces)
    obj = bpy.data.objects.new(name, mesh)
    obj.location = (-x, -z, y)
    scene.collection.objects.link(obj)
    palette = list(dict.fromkeys(slots))
    for mat in palette:
        mesh.materials.append(materials[mat])
    mesh.polygons.foreach_set('material_index', [palette.index(mat) for mat in slots])
    assert not mesh.validate(), name
    mesh.update()
    verts.clear()
    faces.clear()
    slots.clear()


def poly(mat, points, double=False):
    n = len(verts)
    verts.extend(points)
    faces.append(tuple(range(n, len(verts))))
    slots.append(mat)
    if double:
        verts.extend(reversed(points))
        faces.append(tuple(range(n+len(points), len(verts))))
        slots.append(mat)


def loft(mat, rings):
    # Anéis ordenados no plano XZ. O mapeamento para Blender inverte a orientação.
    size = len(rings[0])
    first = len(verts)
    verts.extend(p for ring in rings for p in ring)
    end = len(verts)
    faces.extend([tuple(range(first+size-1, first-1, -1)), tuple(range(end-size, end))])
    slots.extend([mat, mat])
    for i in range(first, end-size, size):
        for j in range(size):
            a, b = i+j, i+(j+1) % size
            faces.append((a, b, b+size, a+size))
            slots.append(mat)


def box(mat, x, y, z, w, h, d):
    loft(mat, [[(x+a*w/2, y+dy, z+b*d/2) for a, b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
               for dy in (-h/2, h/2)])


def lathe(mat, x, z, profile, n=8, depth=1):
    loft(mat, [[(x+r*cos(i*tau/n), y, z+depth*r*sin(i*tau/n)) for i in range(n)]
               for y, r in profile])


def rod(mat, a, b, radius, n=6):
    axis = (Vector(b)-Vector(a)).normalized()
    u = axis.orthogonal().normalized() * radius
    v = u.cross(axis)
    loft(mat, [[Vector(p)+cos(i*tau/n)*u+sin(i*tau/n)*v for i in range(n)] for p in (a,b)])


def lamp(x, y, z, scale=1):
    def body(mat, *outline):
        lathe(mat, x, z, [(y+h*scale, r*scale) for h, r in outline])
    body('Ferro', (-.29,.04), (-.21,.12), (-.18,.12))
    body('Chama', (-.18,.105), (.14,.156))
    body('Ferro', (.14,.19), (.18,.20), (.30,.064), (.36,.064), (.38,.032))
    body('Bronze', (.14,.194), (.157,.201))
    for a,b in [(1,0),(-1,0),(0,1),(0,-1)]:
        rod('Ferro', (x+a*.11*scale,y-.19*scale,z+b*.11*scale),
            (x+a*.16*scale,y+.15*scale,z+b*.16*scale), .012*scale)


def door():
    box('Pinho',0,1.205,0,.078,2.31,1.26)
    for sign in (-1,1):
        for z in (-.28,.28):
            for y,h in ((.582,.78),(1.72,.96)):
                for x,w,dh,mat in [(.043,.45,0,'Sulco'),(.052,.42,.032,'Verde'),(.06,.368,.092,'Pinho')]:
                    box(mat,sign*x,y,z,.013,h-dh,w)
        box('Bronze',sign*.055,1.02,.51,.035,.27,.092)
        rod('Ouro',(sign*.06,1.065,.51),(sign*.124,1.065,.51),.024)
        lathe('Ouro',sign*.128,.51,[(1.015,.022),(1.065,.054),(1.115,.022)])
        box('Ferro',sign*.076,.96,.51,.01,.045,.012)
        for _ in range(46):
            z = pick([-.592,.592,0])+rand(-.028,.028)
            box('Areia',sign*.04,rand(.09,2.32),z,.003,rand(.007,.084),rand(.002,.008))
    for y in (.26,1.23,2.14):
        lathe('Bronze',0,-.627,[(y,.023),(y+.14,.023)])
    finish('Porta',(0,0,-.64))


def bedroom():
    # Estrado, cama de ferro, travesseiro de linho e dobra da manta.
    box('Noz',-3.1,.329,0,2.13,.084,1.02)
    for z in (-.515,.515):
        for x, h in [(-4.16,1.17),(-2.036,.57)]:
            lathe('Ferro',x,z,[(0,.035),(.08,.042),(.12,.026),(h,.026),(h+.04,.049),(h+.09,.015)])
            lathe('Bronze',x,z,[(h-.05,.034),(h-.023,.034)])
        rod('Ferro',(-4.16,.35,z),(-2.036,.35,z),.032)
    for i in range(-4,5):
        rod('Ferro',(-4.16,.35,i*.105),(-4.16,1.095,i*.105),.016)
    for y in (.82,1.1):
        rod('Ferro',(-4.16,y,-.51),(-4.16,y,.51),.024)
    for x,y,w,h,d in [(-3.1,.45,1.028,.08,.496),(-3.8,.59,.282,.06,.428)]:
        loft('Linho',[[(x+w*s*a,y+h*t,z*d*s) for a,z in
                        [(-1,-.8),(-.85,-1),(.85,-1),(1,-.8),(1,.8),(.85,1),(-.85,1),(-1,.8)]]
                      for s,t in [(.84,-1),(1,-.1),(.84,1)]])
    coords = [-3.42,-3.36,-3.32,-3.30,-3.25,-3.21,-3.19,-3.15,-2.98,-2.8,-2.68,
              -2.63,-2.61,-2.56,-2.54,-2.48,-2.3,-2.17,-2.07,-2.04]
    folds = []
    for x in coords:
        folds.append([(x+rand(-.012,.012),.554+dy+rand(-.008,.008),z) for z,dy in
                      [(-.553,-.34),(-.546,-.15),(-.527,-.048),(-.455,0),(-.32,.226),
                       (-.17,.339),(.21,.352),(.4,.024),(.51,-.04),(.539,-.29)]])
    for i, (a,b) in enumerate(zip(folds,folds[1:])):
        for j in range(len(a)-1):
            poly('Cobalto' if i in (1,3,5,10,12,14) else 'Esmalte',[a[j],b[j],b[j+1],a[j+1]],True)
    # A dobra fecha o pé da manta e encobre o calçado no plano do leito.
    for a,b in zip(folds[-1],folds[-1][1:]):
        poly('Esmalte',[a,b,(b[0],.43,b[2]),(a[0],.43,a[2])],True)
    finish('Cama')
    # Mochila de lona, com bolsos, alças e fivelas.
    x,z = -1.52,.92
    lathe('Lona',x,z,[(.009,.162),(.073,.205),(.427,.191),(.536,.119)],10,.72)
    lathe('Alca',x,z,[(.34,.207),(.446,.20),(.544,.125)],10,.76)
    box('Couro',x,.181,z-.125,.303,.228,.119)
    box('Lona',x,.26,z-.145,.323,.087,.105)
    for sign in (-1,1):
        u = x+.107*sign
        for a,b in [((u,.16,z-.195),(u,.319,z-.202)),((u,.319,z-.202),(u,.53,z-.081)),
                    ((u,.53,z-.081),(u,.508,z+.177)),((u,.508,z+.177),(u,.07,z+.09))]:
            rod('Couro',a,b,.025,4)
        box('Ouro',u,.35,z-.189,.064,.052,.017)
        box('Bronze',u,.35,z-.202,.043,.032,.012)
    for dx in (-.075,.075):
        rod('Couro',(x+dx,.5,z),(x+dx,.604,z),.016)
    rod('Couro',(x-.075,.604,z),(x+.075,.604,z),.016)
    for x in (-1.142,-.963):
        lathe('Ferro',x,.928,[(.006,.087),(.046,.09)],10,1.82)
        lathe('Bronze',x,.928,[(.045,.088),(.084,.087),(.114,.072)],10,1.81)
        lathe('Cedro',x,.991,[(.07,.085),(.158,.073),(.26,.082)],10,1.19)
        lathe('Noz',x,.991,[(.255,.086),(.278,.086),(.28,.067)],10,1.18)
        for i in range(3):
            for sign in (-1,1):
                rod('Corda',(x-.043,.143+.031*i,.899),(x+.043,.143+.031*i+sign*.029,.899),.005,4)
    # Do lado da câmera, junto aos pés da cama. A manta ocultaria as botas no lado da janela.
    for i,(x,y,z) in enumerate(verts):
        u, v = x+1.52, z-.92
        verts[i] = (-1.67+.45*u+.89*v, y, -1.06-.89*u+.45*v)
    finish('Bagagem')
    for x in (-1.96,-1.28):
        for z in (1.42,1.78):
            box('Noz',x,.407,z,.065,.813,.062)
    box('Cedro',-1.62,.818,1.60,.814,.067,.512)
    box('Noz',-1.62,.722,1.60,.73,.13,.425)
    box('Couro',-1.828,.881,1.56,.228,.059,.283)
    lathe('Marfim',-1.83,1.57,[(.911,.052),(1.034,.061)])
    lathe('Cobalto',-1.83,1.57,[(1.032,.064),(1.04,.064)])
    lamp(-1.53,1.02,1.59,.59)
    finish('Mesa')


def tiles(x, start, stop, sign):
    count = round((stop-start)/.35)
    step = (stop-start)/count
    center = (start+stop)/2
    box('Sombra',x,.531,center,.013,1.062,stop-start)
    for i in range(count):
        z = start+(i+.5)*step
        for y in (.18,.526,.872):
            box(pick(['Esmalte','Marfim','Marfim']),x+sign*.012,y,z,.022,.34,step-.005)
            for j in range(4):
                a = j*pi/2
                def motif(u,v):
                    return (x+sign*.026,y+.32*(cos(a)*u-sin(a)*v),z+step*(sin(a)*u+cos(a)*v))
                poly('Cobalto',[motif(u,v) for u,v in [(.026,0),(.2,-.098),(.39,0),(.2,.098)]],True)
                poly('Azul',[motif(u,v) for u,v in [(.13,.13),(.3,.19),(.495,.495),(.19,.3)]],True)
    for y in (.053,1.016,1.071):
        box('Cobalto',x+sign*.017,y,center,.027,.03,stop-start)


def arch(start, stop, front=False):
    center, width = (start+stop)/2, (stop-start)/2
    def pt(x,y,z):
        return (2-z,y,6.82+x) if front else (3.94+x,y,center+z)
    for i in range(14):
        angles = [pi*(i+j)/14 for j in (0,1)]
        for outer,inner,depth,mat in [(None,width,.14,'Cal'),(width,width-.207,.168,'Cantaria' if i%3 else 'Areia')]:
            def points(a):
                return ((width*cos(a),4.1) if outer is None else (width*cos(a),1.967+outer*sin(a)),
                        (width*cos(a)*inner/width,1.967+inner*sin(a)))
            (z1,h1),(z2,h2) = points(angles[0])
            (z3,h3),(z4,h4) = points(angles[1])
            loft(mat,[[pt(x,h,z) for h,z in [(h3,z3),(h4,z4),(h2,z2),(h1,z1)]]
                      for x in (-depth,depth)])


def column(x,z):
    for y,w,h,m in [(.25,.521,.5,'Cantaria'),(.547,.566,.094,'Areia'),(1.257,.344,1.343,'Areia'),
                    (1.84,.421,.077,'Cantaria'),(1.936,.533,.134,'Areia')]:
        box(m,x,y,z,w,h,w)


def plant(x,z):
    lathe('Vaso',x,z,[(0,.193),(.386,.314),(.577,.232),(.602,.267),(.667,.267)],10)
    lathe('Couro',x,z,[(.536,.26),(.57,.248)],10)
    for i in range(22):
        a, r, h = i*2.4, rand(.23,.48), rand(.88,1.5)
        def leaf(u,v,y):
            return x+cos(a)*u-sin(a)*v, y, z+sin(a)*u+cos(a)*v
        for w in (-.064,.064):
            poly(pick(['Lima','Folha','Musgo']),[leaf(0,0,.656),leaf(.17,w,h*.785),
                  leaf(r,0,h-.082),leaf(.19,0,h*.855)],True)


def building():
    box('Cal',-4.48,2,0,.2,4,14)
    box('Cal',-2.25,2,-2.05,4.51,4,.14)
    # Janela com veneziana e vista da baía.
    for x,w in [(-4.16,.56),(-.88,1.76)]:
        box('Cal',x,2,2.05,w,4,.14)
    for y,h in [(.46,.92),(3.25,1.5)]:
        box('Cal',-2.82,y,2.05,2.12,h,.14)
    for x in (-3.9,-2.84,-1.76):
        box('Pinho',x,1.694,1.973,.097,1.657,.162)
    for y in (.902,2.503):
        box('Pinho',-2.82,y,1.987,2.37,.123,.249)
    for i in range(9):
        box('Verde',-3.37,1.04+i*.164,1.96,1.03,.098,.093)
    for z in (-3.82,3.82):
        box('Cal',-.042,2,z,.163,4,6.36)
    box('Cal',-.042,3.18,0,.163,1.64,1.281)
    for x in (-.121,.113):
        box('Pinho',x,2.425,0,.167,.137,1.61)
        for z in (-.705,.705):
            box('Pinho',x,1.19,z,.151,2.38,.126)
    for z in (-4.2,4.2):
        box('Pinho',.084,1.226,z,.105,2.45,1.43)
        for offset in (-.31,.31):
            for y in (.664,1.78):
                box('Verde',.147,y,z+offset,.049,.92,.53)
    for start,end in [(-7,-4.92),(-3.48,-.773),(.773,3.48),(4.92,7)]:
        tiles(.047,start,end,1)
    tiles(-.126,.763,1.985,-1)
    tiles(-.126,-1.985,-.763,-1)
    box('Noz',-.12,4.086,0,8.93,.25,14.42)
    for i in range(-7,8):
        box('Cedro',-.12,3.872,i,8.93,.211,.136)
    for z in (-3.3,1,5.2):
        box('Bronze',.14,2.32,z,.194,.384,.121)
        box('Ferro',.292,2.517,z,.366,.049,.051)
        lamp(.42,2.10,z)
    finish('Quarto_e_varanda')
    for z in (-6.82,-3.41,0,3.41,6.82):
        column(3.94,z)
        if z<6.81:
            arch(z,z+3.41)
    column(.06,6.82)
    arch(.06,3.94,True)
    for z in (-5.44,-1.19,2.84,6.23):
        plant(.478,z)
    finish('Arcos')
    # Fachada superior e sacadas sobre os arcos.
    box('Cal',-.21,5.56,0,8.22,3.04,13.92)
    box('Telha',-.21,7.11,0,8.858,.235,14.615)
    box('Vaso',-.21,7.326,0,7.675,.225,13.831)
    for x in (-3.11,-1.35,.41,2.17):
        box('Pinho',x,5.304,7,1.14,2.241,.166)
        box('Vidro',x,5.351,7.09,.881,1.935,.061)
        box('Pinho',x,5.337,7.145,.06,2.141,.06)
        for y in (5.09,5.917):
            box('Pinho',x,y,7.145,1,.059,.057)
        box('Cantaria',x,4.151,7.176,1.573,.133,.655)
        for y in (4.345,4.902):
            box('Ferro',x,y,7.44,1.464,.048,.048)
        for i in range(-5,6):
            box('Ferro',x+i*.138,4.55,7.44,.026,.696,.026)
    for x in (-3.916,-.531,3.53):
        for _ in range(58):
            y = rand(2.11,6.16)
            u = x+rand(-.198,.198)*(y-1.84)
            z = rand(7.234,7.54)
            r = rand(.081,.204)
            lathe(pick(['Musgo','Folha','Rosa','Flor']),u,z,[(y-r,.013),(y,r),(y+r,.019)],5)
    finish('Sacadas')


def quay():
    box('Junta',-1.25,-1.093,-3.05,11.46,2.129,28.1)
    for i in range(-10,9):
        for j in range(-14,22):
            mat = pick(['Vaso','Telha','Couro']) if i<0 and j<14 else 'Laje'+str(rng.randint(1,4))
            box(mat,i*.5+.25,-.037,j*.5+.25,.493,.074,.493)
    for i in range(11):
        box('Cantaria',4.196,.342,.516+i,.52,.684,.991)
        box('Areia',4.196,.729,.516+i,.56,.09,.997)
    for z in (7.6,9.1,10.6):
        box('Cantaria',-.42,.366,z,.418,.732,.416)
        box('Areia',-.42,.777,z,.466,.09,.466)
    box('Cantaria',-.42,.228,9.05,.321,.456,3.65)
    box('Areia',-.42,.51,9.05,.334,.108,3.65)
    finish('Largo')
    for i in range(72):
        z = 11.125+i*.25
        box('Tabua'+str(rng.randint(1,4)),2,-.076,z,rand(4,4.074),.152,.24)
        for x in (.264,3.736):
            lathe('Ferro',x,z,[(0,.024),(.005,.021)],6)
        for _ in range(4):
            box(pick(['Tabua1','Tabua4','Noz']),rand(.526,3.47),.001,z+rand(-.094,.094),
                rand(.099,.88),.002,rand(.004,.014))
    for x in (.09,3.91):
        box('Noz',x,-.251,20,.255,.254,18)
        for z in range(12,30,2):
            h = -.134 if x>2 and z>22 else rand(.61,.881)
            lathe('Cedro',x,z,[(-2.31,.157),(h,.136)],9)
            if h > 0:
                lathe('Tabua4',x,z,[(h,.124),(h+.006,.123)],9)
                lathe('Corda',x,z,[(.476,.149),(.555,.149)],9)
                if z>12:
                    rod('Corda',(x,.53,z),(x,.403,z-1),.026)
                    rod('Corda',(x,.403,z-1),(x,.53,z-2),.026)
    for x,z in [(.48,12),(.48,19),(.48,26),(3.52,15.5)]:
        u = -.061 if x<2 else 4.061
        box('Cedro',u,.481,z,.172,4.872,.174)
        box('Couro',(u+x)*.5,2.747,z,.821,.099,.12)
        for y in (.569,2.66,2.828):
            box('Bronze',u,y,z,.201,.072,.197)
        rod('Cedro',(u,2.283,z),(x,2.769,z),.065,4)
        lamp(x,2.32,z,1.15)
    finish('Pier')


def bay():
    # A rua e o quebra-mar prolongam a costa para o interior.
    box('Costa',-24,-2.053,-8,35,4.023,34)
    box('Cantaria',-21,.327,8,31,.721,.781)
    for x in (-9,-15,-21,-27,-33,-39):
        h = rand(4,8)
        box(pick(['Areia','Cal','Sombra']),x,h/2,1.5,5.91,h,9)
        box('Telha',x,h,1.5,6.082,.313,9.63)
        for i in range(3):
            for y in (1.39,3.73,6.23):
                if y<h-.74:
                    u = x+(i-1)*1.693
                    box('Pinho',u,y,6.064,.974,1.577,.152)
                    box(pick(['Sulco','Vidro']),u,y,6.147,.806,1.36,.047)
                    box('Pinho',u,y,6.177,.037,1.415,.039)
    for i in range(35):
        x,z = rand(-40,-8),rand(9.63,11.89)
        r = rand(.39,2.255)
        lathe('Costa',x,z,[(-2,r*.711),(-.643,r),(rand(-.489,1),r*.373)],6)
    for x,z in [(-19,21),(-26,26),(-16,15),(24,35),(31,32)]:
        lathe('Noz',x,z,[(-1.05,2.4),(-.41,3.015),(-.173,3.113)],8,.34)
        box('Cedro',x,2.641,z,.084,5.741,.081)
        box('Noz',x,3.1,z,3.74,.081,.081)
        for sign in (-1,1):
            rod('Ferro',(x,5.424,z),(x+2.707*sign,-.294,z),.018,4)
        box('Vidro',x,.019,z,.182,.311,.153)
    finish('Porto')
    for i in range(45):
        a=i*tau/45
        x,z=cos(a)*93,sin(a)*93
        h=rand(5,17)
        lathe('Monte',x,z,[(-4,27),(h*.61,13),(h,5.1)],7)
    for sign in (-1,1):
        for i in range(15):
            x,z = rand(26,58)*sign,rand(14,66)
            h = rand(2.32,8)
            lathe('Costa',x,z,[(-3,12),(h*.64,8),(h,4)],7)
            for j in range(4):
                u = x+j*1.603-2
                v = z+rand(-1.4,1.4)
                y = h+rand(.128,1.84)
                box('Nuvem',u,y-1.26,v,1.76,2.52,2.1)
                box('Monte',u,y,v,1.877,.29,2.233)
                if rand(0,1)<.6:
                    box('Vidro',u,y-.488,v-1.063,.265,.337,.131)
                    box('Vidro',u-.898*sign,y-.488,v,.116,.321,.24)
    lathe('Monte',-16,61,[(-4,14),(5,10),(7,6.48)])
    lathe('Nuvem',-16,61,[(7,1.275),(11.4,.886)])
    lathe('Vidro',-16,61,[(11.4,.77),(12.5,.77)])
    lathe('Monte',-16,61,[(12.49,1.1),(13.52,.071)])
    finish('Enseada')


door()
bedroom()
building()
quay()
bay()
dest.mkdir(parents=True,exist_ok=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Hotel.blend'),compress=True)
bpy.ops.export_scene.fbx(filepath=str(dest/'Hotel.fbx'), object_types={'MESH'}, bake_anim=False,
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                         apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS')
print('Hotel', len(scene.objects), 'malhas,', sum(len(o.data.loop_triangles) for o in scene.objects), 'triângulos')
