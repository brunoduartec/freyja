"""Gera as fontes Sculta-Pipe, em metros e Z para cima, para o kit da spec 235."""
from math import atan2, cos, degrees, hypot, sin, tau
from json import dumps
from pathlib import Path
from random import Random

ROOT = Path(__file__).resolve().parent
PIPE = ROOT / "Pipe"
PIPE.mkdir(exist_ok=True)
random = Random(235)

materials = {
    "Ardosia_Quente": ((.33,.35,.37), .95),
    "Ardosia_Neutra": ((.31,.37,.44), .89),
    "Ardosia_Umida": ((.24,.34,.41), .63),
    "Ardosia_Sul": ((.35,.40,.46), .83),
    "Basalto": ((.23,.28,.35), .91),
    "Piso_Mina": ((.47,.43,.38), .95),
    "Piso_Molhado": ((.29,.37,.42), .64),
    "Laje_Cinza": ((.42,.41,.40), .86),
    "Laje_Quente": ((.51,.47,.41), .95),
    "Madeira_Cerne": ((.38,.29,.22), .91),
    "Madeira_Cinza": ((.46,.40,.33), .94),
    "Madeira_Clara": ((.52,.44,.35), .95),
    "Madeira_Fim": ((.32,.26,.22), .95),
    "Corda_Cais": ((.55,.47,.33), .98),
    "Ferro_Mina": ((.27,.29,.29), .64, .69),
    "Ferro_Ferrugem": ((.39,.25,.19), .87, .36),
    "Ferro_Graxa": ((.23,.25,.26), .45, .79),
    "Papel_Palha": ((.79,.67,.46), .98),
    "Papel_Dobra": ((.73,.60,.40), .98),
    "Grafite": ((.41,.35,.27), .95),
    "Minerio_Ciano": ((.22,.58,.65), .34, .06, 1, (.013,.085,.097)),
    "Minerio_Violeta": ((.42,.34,.60), .42, .07, 1, (.052,.026,.09)),
    "Cristal_Ciano": ((.29,.68,.72), .28, .03),
    "Cristal_Claro": ((.41,.80,.81), .25, .03),
    "Cristal_Ponta": ((.62,.91,.88), .24, .02, 1, (.10,.31,.31)),
    "Cristal_Violeta": ((.48,.44,.74), .26, .03),
    "Violeta_Ponta": ((.75,.67,.91), .27, .02, 1, (.20,.12,.32)),
    "Agua_Raso": ((.23,.59,.63), .24, .01, .31),
    "Agua_Transicao": ((.13,.39,.49), .19, .02, .51),
    "Agua_Fundo": ((.10,.24,.39), .14, .02, .80),
    "Agua_Queda": ((.37,.67,.79), .26, .01, .47),
    "Agua_Faixa": ((.55,.77,.84), .31, 0, .68),
    "Agua_Sombra": ((.26,.52,.68), .28, 0, .34),
    "Espuma": ((.74,.89,.90), .83, 0, .82),
    "Ondulacao": ((.43,.75,.82), .33, 0, .42),
    "Colisao": ((.63,.51,.68), .95),
}
rock_colors = ("Ardosia_Neutra","Ardosia_Sul","Ardosia_Quente","Ardosia_Umida","Basalto")
wood_colors = ("Madeira_Cinza","Madeira_Cerne","Madeira_Clara","Madeira_Cinza","Madeira_Fim")


def fmt(value):
    if isinstance(value, (tuple, list)):
        return "(" + ",".join(map(fmt, value)) + ")" if isinstance(value, tuple) else "[" + ",".join(map(fmt, value)) + "]"
    return f"{value:.5f}".rstrip("0").rstrip(".") if isinstance(value, float) else str(value)


def mat(name):
    color, rough, *params = materials[name]
    metal, alpha, emit = params + [0, 1, (0,0,0)][len(params):]
    effect = f",emissive={fmt(emit)}" if any(emit) else ""
    sides = ",double_sided=true" if alpha < 1 else ""
    return f' | mat("{name}",color={fmt(color)},roughness={fmt(rough)},metallic={fmt(metal)},alpha={fmt(alpha)}{effect}{sides})'


class Piece:
    def __init__(self, name):
        self.name = name
        self.lines = ['units("m")', 'flat()']

    def add(self, name, expr, material=None, uv=False):
        self.lines.append(f"{name} = {expr}" + (mat(material) if material else "") + (' | unwrap()' if uv else ""))

    def save(self):
        names = [line.split(" = ",1)[0] for line in self.lines[2:]]
        self.lines.append(f'group("{self.name}",{dumps(names)})')
        (PIPE / (self.name + ".pipe")).write_text("\n".join(self.lines) + "\n")


def box(s, at, rotation=None, edge=0):
    expr = f"box{fmt(s)}"
    if edge:
        expr += f" | bevel(all,{fmt(edge)},segs=1)"
    if rotation:
        expr += f" | rot{fmt(rotation)}"
    return expr + f" | move{fmt(at)}"


def profile(p, a, b, holes=None):
    extra = f",holes={fmt(holes)}" if holes else ""
    return f"extrude2d({fmt(p)},{fmt(a)},{fmt(b)}{extra})"


def loft(layers):
    return f"loft({fmt(layers)})"


def sheet(rows, t=.02):
    return f"sheet({fmt(rows)},t={fmt(t)})"


def tube(points, r):
    return f"tube({fmt(points)},r={fmt(r)})"


def cyl(r,h,at,axis="z",sides=12):
    return f"cyl({fmt(r)},{fmt(h)},segs={sides},axis={axis}) | move{fmt(at)}"


def ellipse(rx, ry, count=10, phase=0, wiggle=.14):
    return [(rx*cos(a)*r, ry*sin(a)*r) for (a,r) in
            [(tau*i/count+phase,1+random.uniform(-wiggle,wiggle)) for i in range(count)]]


def resize(points,sx,sy,dx=0,dy=0):
    return [(x*sx+dx,y*sy+dy) for x,y in points]


def chunk(x,y,z,w,d,h,shear=.17,n=8):
    pts = ellipse(w/2,d/2,n,random.random())
    bands = Random(round(193*x+97*y+83*z+71*h+17*w))

    def layer(sx,sy,dx,dy,variation):
        return [
            (px*sx+dx+w*bands.uniform(-variation,variation),
             py*sy+dy+d*bands.uniform(-variation,variation))
            for px,py in pts
        ]

    return loft([
        (z,layer(.96,.98,x,y,.026)),
        (z+h*.19,layer(1.02,1.02,x,y,.044)),
        (z+h*.57,layer(.84,.87,x+w*shear*.42,y-d*.05,.085)),
        (z+h,layer(.68,.58,x+w*shear,y+d*.04,.045)),
    ])


def contains(points,x,y):
    inside=False
    for (ax,ay),(bx,by) in zip(points,points[1:]+points[:1]):
        if (ay>y)!=(by>y) and x<(bx-ax)*(y-ay)/(by-ay)+ax:
            inside=not inside
    return inside


def floor_slabs(part, outline, wet=False):
    xmin,xmax=min(x for x,y in outline),max(x for x,y in outline)
    ymin,ymax=min(y for x,y in outline),max(y for x,y in outline)
    rng=Random(sum(ord(letter) for letter in part.name))
    i=0
    for a in range(round((xmax-xmin)/.56)):
        for b in range(round((ymax-ymin)/.61)):
            if rng.random()<.32:
                continue
            x=xmin+(a+.55)*.56+rng.uniform(-.12,.12)
            y=ymin+(b+.55)*.61+rng.uniform(-.15,.15)
            rx,ry=rng.uniform(.16,.30),rng.uniform(.15,.32)
            patch=resize(ellipse(rx,ry,5,rng.uniform(0,tau),.19),1,1,x,y)
            if all(contains(outline,px,py) for px,py in patch):
                name=("Ardosia_Umida","Ardosia_Neutra","Laje_Cinza")[i%3] if wet else ("Piso_Mina","Laje_Cinza","Laje_Quente")[i%3]
                part.add(f"Laje_de_Piso_{i+1:02d}",profile(patch,-.025,rng.uniform(.003,.019)),name)
                i+=1


for title, base, fragments in [
    ("Rocha_01_Paredao", (0,0,0,4.1,1.58,4.7), [(-1.32,.02,0,1.85,1.73,3.55),(-.36,-.48,0,1.36,1.24,4.14),(.72,-.41,0,1.39,1.36,3.8),(1.38,.08,0,1.29,1.54,4.1),(-.98,-.83,0,.94,.7,1.15),(.79,-.82,0,.82,.71,.72)]),
    ("Rocha_02_Massa", (0,0,0,3.8,2.6,2.78), [(-1.02,-.15,0,2.08,2.49,2.31),(.83,-.34,0,1.76,1.96,2.54),(.16,-.96,0,2.25,1.5,1.84),(-1.46,-.83,0,.92,.88,.81),(1.37,.3,0,1.08,1.22,1.32)]),
    ("Rocha_03_Lajes", (0,0,0,3.21,2.0,.63), [(-.49,.12,.28,2.58,1.47,.46),(-.77,.29,.52,1.41,1.38,.38),(.61,-.33,.06,1.97,1.52,.40),(-1.46,-.6,0,.78,.75,.24),(1.32,-.51,0,.83,.64,.25)]),
]:
    part = Piece(title)
    for i, dims in enumerate([base]+fragments):
        part.add(f"Fratura_{i+1:02d}",chunk(*dims, shear=(.13+(i%3)*.035)), rock_colors[i%len(rock_colors)], uv=True)
    part.save()


walk = {
    "Reta": ([(-1.15,-2.4),(1.15,-2.4),(1.15,2.4),(-1.15,2.4)], [(1,2),(3,0)]),
    "Curva": ([(-1.15,-2.4),(1.15,-2.4),(1.15,-1.15),(2.4,-1.15),(2.4,1.15),(-.6,1.15),(-1.15,.6)],[(1,2),(2,3),(4,5),(5,6),(6,0)]),
    "Bifurcacao": ([(-2.4,-1.15),(-1.15,-1.15),(-1.15,-2.4),(1.15,-2.4),(1.15,-1.15),(2.4,-1.15),(2.4,1.15),(-2.4,1.15)],[(0,1),(1,2),(3,4),(4,5),(6,7)]),
    "Camara": ([(-1.15,-3),(1.15,-3),(2.65,-2.85),(3.5,-1.9),(3.5,1.7),(2.85,2.7),(1.15,3),(-1.15,3),(-2.85,2.65),(-3.5,1.78),(-3.5,-1.83),(-2.71,-2.8)],[(i,(i+1)%12) for i in range(12) if i not in (0,6)]),
}

for title,(bottom,seals) in walk.items():
    part = Piece(f"Galeria_{title}")
    chamber = title == "Camara"
    wall_height = 2.85 if chamber else 2.65
    part.add("Piso_Continuo",profile(bottom,-.33,0),"Piso_Mina",uv=True)
    floor_slabs(part,bottom,chamber)
    for i,(start,end) in enumerate(seals):
        x,y = bottom[start]
        a,b = bottom[end]
        length = ((a-x)**2+(b-y)**2)**.5
        nx,ny = (b-y)/length, (x-a)/length
        dx,dy = (a-x)/length,(b-y)/length
        segments = max(1,round(length/1.15))
        for j in range(segments):
            f,g = j/segments,(j+1)/segments
            a0,b0 = x+(a-x)*f,y+(b-y)*f
            a1,b1 = x+(a-x)*g,y+(b-y)*g

            def ring(tuck, depth, lean):
                return [
                    (a0+nx*tuck+dx*lean,b0+ny*tuck+dy*lean),
                    (a1+nx*tuck+dx*lean,b1+ny*tuck+dy*lean),
                    (a1+nx*depth+dx*(lean+.07),b1+ny*depth+dy*(lean+.07)),
                    (a0+nx*depth+dx*(lean-.07),b0+ny*depth+dy*(lean-.07)),
                ]
            part.add(f"Frente_{i+1}_{j+1}",loft([
                (-.31,ring(-.025,.56,0)),
                (wall_height*.3,ring(.035,.70,.045*sin(i+j))),
                (wall_height*.72,ring(.06,.63,-.055*sin(i+j+1))),
                (wall_height,ring(-.065,.52,0))
            ]),rock_colors[(i+2*j)%5],uv=True)
            # Placas inclinadas na face de dentro, longe das bocas de encaixe.
            h0=.13+.38*((j+i)%3)
            h1=h0+1.29+.23*((j+2*i)%3)
            runs=[
                ((.06,h0+.20),(.74,h0),(.97,h0+.49)),
                ((.08,h1-.18),(.59,h1),(.90,h1-.12))
            ]
            rows=[[(a0+(a1-a0)*f-nx*inset,b0+(b1-b0)*f-ny*inset,z)
                   for (f,z),inset in zip(row,(.025,.092,.028))] for row in runs]
            part.add(f"Placa_de_Ardosia_{i+1}_{j+1}",sheet(rows,.115),rock_colors[(i+2*j+1)%5])
    part.save()
    collider = Piece(f"COL_Galeria_{title}")
    collider.add("Piso",profile(bottom,-.18,0),"Colisao")
    for i,(start,end) in enumerate(seals):
        x,y = bottom[start]
        a,b = bottom[end]
        length = ((a-x)**2+(b-y)**2)**.5
        nx,ny = (b-y)/length*.29,(x-a)/length*.29
        collider.add(f"Parede_{i+1}",profile([(x,y),(a,b),(a+nx,b+ny),(x+nx,y+ny)],0,wall_height),"Colisao")
    collider.save()


# As alturas de teto são ajustadas pela posição do nó na montagem.
for title, width, length, depth in [
    ("Baixo",3.5,4.80,.57),("Intermedio",5.16,4.80,.84),("Alto",7.60,6.25,1.19)
]:
    part = Piece(f"Teto_{title}")
    path = ellipse(width/2,length/2,10,.16,.06)
    part.add("Cobertura",loft([
        (-depth,resize(path,.78,.76)),
        (-depth*.38,resize(path,1.00,.99, -.04,.07)),
        (0,resize(path,.95,1)),
        (.22,resize(path,.83,.92,.04,.03)),
    ]),"Ardosia_Neutra",uv=True)
    for i in range(5):
        x=(-.36+i*.18)*width
        y=(-.26+random.random()*.49)*length
        part.add(f"Plano_{i+1}",chunk(x,y,-depth-random.uniform(.04,.14),width*.3,length*.49,depth*.84),rock_colors[(i+1)%5],uv=True)
    part.save()


for title,w,d,drop,pt in [
    ("Margem_Laje",4.8,2.02,.77,[(-2.4,-.96),(-1.25,-1.03),(-.46,-.89),(.31,-1.06),(1.23,-.94),(2.4,-.98),(2.4,1.02),(-2.4,1.02)]),
    ("Margem_Curva",4.8,2.1,.91,[(-2.4,-.95),(-1.1,-.93),(-.32,-1.10),(.62,-.84),(1.28,-.53),(2.4,-.24),(2.4,1.68),(.76,1.08),(-2.4,1.03)]),
    ("Varanda_Cascata",4.8,2.15,1.42,[(-2.4,-.97),(-1.49,-1.06),(-.56,-.91),(.67,-1.13),(1.28,-1.01),(2.4,-.98),(2.4,1.13),(-2.4,1.13)]),
]:
    part = Piece(title)
    part.add("Leito_Seco",loft([(-drop,resize(pt,.88,.70,0,.28)),(-drop*.58,resize(pt,.98,.89,0,.09)),(-.09,pt),(0,pt)]),"Piso_Molhado",uv=True)
    floor_slabs(part,pt,True)
    for i in range(5):
        h=drop*random.uniform(.36,.63)
        part.add(f"Face_Ardosia_{i+1}",chunk(-1.94+i*.94,-.78,-h-.055,1.12,.46,h),rock_colors[i],uv=True)
    if title == "Varanda_Cascata":
        for i in range(4):
            part.add(f"Parede_de_Fundo_{i+1}",chunk(-1.75+1.16*i,1.29,-.24,1.34,.67,2.69,shear=.08),rock_colors[i],uv=True)
    part.save()
    col = Piece("COL_"+title)
    col.add("Piso",profile(pt,-.15,0),"Colisao")
    if title == "Varanda_Cascata":
        col.add("Parede",box((4.8,.30,2.42),(0,1.28,1.21)),"Colisao")
    col.save()


for title,drop in [("Estalactites_Curtas",1.0),("Estalactites_Longas",2.65)]:
    part = Piece(title)
    part.add("Aderencia",chunk(0,0,-.24,2.67,1.72,.24),"Basalto")
    for i,(x,y,scale) in enumerate([(-.84,-.38,.72),(-.61,.48,.42),(-.21,-.46,.97),(.29,.30,.78),(.55,-.33,.5),(.91,.33,.65)]):
        h=drop*scale
        base=ellipse(.37*scale+.14,.33*scale+.12,6,tau*i/13,.17)
        part.add(f"Estalactite_{i+1}",loft([
            (-h,resize(base,.10,.13,x-.12,y+.06)),
            (-h*.67,resize(base,.37,.37,x-.09,y+.027)),
            (-h*.32,resize(base,.61,.75,x+.04,y-.025)),
            (-.03,resize(base,1,1,x,y)),
            (.03,resize(base,.97,.98,x,y)),
        ]),rock_colors[(i+1)%5],uv=True)
    part.save()


def stairs(part,prefix,x,y,z,direction,steps=16,visual=True):
    rise,tread=5.5/32,.27
    width=2.05
    run, height = steps*tread, steps*rise
    mid_y = y+direction*run/2
    stair_angle = degrees(atan2(direction*height,run))
    if visual:
        for i in range(steps):
            step_z = (i+1)*rise
            part.add(f"{prefix}_Degrau_{i+1:02d}",box((width,tread+.001,.21),(x,y+direction*(i+.5)*tread,z+step_z-.105),edge=.012),wood_colors[i%5])
            if i%3 == 0:
                for side in (-1,1):
                    part.add(f"{prefix}_Prego_{i+1}_{side+2}",cyl(.014,.008,(x+side*.83,y+direction*(i+.48)*tread,z+step_z+.004),sides=6),"Ferro_Mina")
        for side in (-1,1):
            part.add(f"{prefix}_Longarina_{side+2}",box((.14,hypot(run,height),.19),(x+side*.82,mid_y,z+height/2-.10),rotation=(stair_angle,0,0),edge=.012),"Madeira_Fim")
            post_x=x+side*1.015
            for i in range(2,steps,5):
                part.add(f"{prefix}_Balaustre_{side+2}_{i}",box((.095,.095,1.0),(post_x,y+direction*(i+.3)*tread,z+(i+.3)*rise+.47),edge=.01),"Madeira_Cerne")
            part.add(f"{prefix}_Corrimao_{side+2}",box((.115,hypot(run,height)-.16,.10),(post_x,mid_y,z+height/2+.91),rotation=(stair_angle,0,0),edge=.015),"Madeira_Cinza")
    else:
        end=y+direction*run
        part.add(f"{prefix}_Rampa",sheet([[(x-.99,y,z),(x+.99,y,z)],[(x-.99,end,z+height),(x+.99,end,z+height)]],.036),"Colisao")
        for side in (-1,1):
            part.add(f"{prefix}_Guarda_{side+2}",box((.075,hypot(run,height)-.10,.83),(x+side*1.035,mid_y,z+height/2+.41),rotation=(stair_angle,0,0)),"Colisao")


for visual in (True,False):
    for prefix in ("Poco_Vagonetes","Poco_Bomba"):
        part=Piece(("" if visual else "COL_")+prefix)
        if prefix == "Poco_Vagonetes":
            stairs(part,"Escada",0,0,0,1,32,visual)
            part.add("Patamar_Superior",box((2.28,1.28,.18),(0,9.28,5.41)), "Madeira_Cerne" if visual else "Colisao")
            part.add("Patamar_Inferior",box((2.28,1.10,.18),(0,-.55,-.09)), "Madeira_Fim" if visual else "Colisao")
        else:
            stairs(part,"Lance_Inferior",-1.16,0,0,1,visual=visual)
            stairs(part,"Lance_Superior",1.16,4.32,2.75,-1,visual=visual)
            part.add("Patamar_da_Volta",box((4.6,1.75,.18),(0,5.19,2.66),edge=.02 if visual else 0),"Piso_Molhado" if visual else "Colisao")
            part.add("Patamar_Superior",box((2.12,1.20,.18),(1.16,-.60,5.41)),"Madeira_Cinza" if visual else "Colisao")
            part.add("Patamar_Inferior",box((2.12,1.20,.18),(-1.16,-.60,-.09)),"Madeira_Cerne" if visual else "Colisao")
        part.save()


for visual in (True,False):
    part=Piece("Juncao_Norte_Rampa" if visual else "COL_Juncao_Norte_Rampa")
    if visual:
        for i in range(6):
            y0,y1=i*2.75,(i+1)*2.75
            part.add(f"Leito_Inclinado_{i+1}",sheet([[(-1.1,y0,y0/3),(1.1,y0,y0/3)],[(-1.1,y1,y1/3),(1.1,y1,y1/3)]],.25),("Piso_Mina","Piso_Molhado","Ardosia_Quente")[i%3],uv=True)
            for side in (-1,1):
                part.add(f"Berma_{i+1}_{side+2}",chunk(side*1.22,(y0+y1)/2,(y0+y1)/6-.42,.47,2.35,.68),rock_colors[i%5],uv=True)
    else:
        part.add("Leito_Inclinado",sheet([[(-1.1,0,0),(1.1,0,0)],[(-1.1,16.5,5.5),(1.1,16.5,5.5)]],.038),"Colisao")
    part.save()


part=Piece("Ponte_Baixa")
for i in range(24):
    y=(i-11.5)*.3
    part.add(f"Tabua_{i+1:02d}",box((2.25+random.uniform(-.09,.08),.291,.105),(0,y,-.052),rotation=(0,0,random.uniform(-.56,.56)),edge=.012),wood_colors[i%5],uv=True)
    for side in (-1,1):
        part.add(f"Prego_{i+1:02d}_{side+2}",cyl(.014,.008,(side*.72,y+.015,.004),sides=6),"Ferro_Mina")
for side in (-1,1):
    x=side*1.17
    part.add(f"Longarina_{side+2}",box((.15,7.2,.17),(side*.76,0,-.16),edge=.018),"Madeira_Fim")
    posts=[-3.43,-1.16,1.16,3.43]
    for i,y in enumerate(posts):
        part.add(f"Estaca_{side+2}_{i+1}",box((.15,.17,2.02),(x,y,-.062),edge=.018),"Madeira_Cerne",uv=True)
        for j in range(2):
            part.add(f"No_{side+2}_{i+1}_{j+1}",f"torus(.113,.018,segs=12,rings=6) | move{fmt((x,y,.74+j*.04))}","Corda_Cais")
    for i,(a,b) in enumerate(zip(posts,posts[1:])):
        points=[(x,a+(b-a)*k/6,.79-.17*sin(k*tau/12)) for k in range(7)]
        part.add(f"Corda_{side+2}_{i+1}",tube(points,.024),"Corda_Cais")
for i,y in enumerate((-3.27,-1.12,1.12,3.27)):
    part.add(f"Travessa_{i+1}",box((2.54,.17,.18),(0,y,-.258),edge=.013),"Madeira_Fim")
part.save()
col=Piece("COL_Ponte_Baixa")
col.add("Piso",box((2.18,7.20,.14),(0,0,-.07)),"Colisao")
for side in (-1,1):
    col.add(f"Guarda_{side+2}",box((.095,6.98,.90),(side*1.14,0,.45)),"Colisao")
col.save()


perimeter=ellipse(9.52,6.92,32,0,.11)
perimeter=resize(perimeter,20/(max(x for x,y in perimeter)-min(x for x,y in perimeter)),14/(max(y for x,y in perimeter)-min(y for x,y in perimeter)))
for title, bands in [
    ("Lago_Superficie",[(1,.86,-.013,0,"Agua_Raso"),(.86,.64,-.013,0,"Agua_Transicao"),(.64,0,-.013,0,"Agua_Fundo")]),
    ("Lago_Leito",[(1.035,.84,-.41,-.38,"Piso_Molhado"),(.84,.64,-1.21,-1.16,"Ardosia_Umida"),(.64,0,-2.45,-2.34,"Basalto")]),
]:
    part=Piece(title)
    for i,(o,k,z0,z1,material) in enumerate(bands):
        outline=resize(perimeter,o,o)
        holes=[resize(perimeter,k,k)] if k else None
        part.add(("Raso","Transicao","Fundo")[i],profile(outline,z0,z1,holes),material,uv=True)
        if k and title == "Lago_Leito":
            wall=resize(perimeter,k,k)
            next_z=bands[i+1][3]
            for j,((x,y),(a,b)) in enumerate(zip(wall,wall[1:]+wall[:1])):
                rows=[[(x,y,next_z),(a,b,next_z)],[(x,y,z1),(a,b,z1)]]
                part.add(f"Parede_Submersa_{i+1}_{j+1:02d}",sheet(rows,.037),material)
    part.save()


fall=Piece("Cachoeira_Lamina")
fall.add("Lamina_Continua",sheet([
    [(-.94,.018,.006),(-.48,.074,.012),(.015,.063,.009),(.47,.078,.005),(.93,.049,.012)],
    [(-.91,.204,1.25),(-.49,.185,1.25),(.012,.221,1.25),(.46,.197,1.25),(.89,.189,1.25)],
    [(-.89,.222,2.73),(-.45,.188,2.73),(.017,.212,2.73),(.44,.205,2.73),(.87,.171,2.73)],
    [(-.85,.173,4.48),(-.46,.212,4.48),(.013,.188,4.48),(.42,.211,4.48),(.85,.175,4.48)],
    [(-.83,.198,5.98),(-.43,.174,5.98),(0,.206,5.98),(.43,.193,5.98),(.82,.183,5.98)],
],.018),"Agua_Queda",uv=True)
for i in range(11):
    a=-.90+i*.167
    b=a+random.uniform(.072,.126)
    delta=random.uniform(-.07,.07)
    heights=[.02,1.25,2.73,4.48,5.98]
    rows=[]
    for j,z in enumerate(heights):
        wiggle=.055*sin(i*.43+j*1.5)
        x1=a*(1-.027*j)+wiggle
        x2=b*(1-.027*j)+wiggle
        y=.12+delta+.018*sin(j*2+i)
        if j==0:
            y -= .17
        rows.append([(x1,y,z),(x2,y+.026*cos(i),z)])
    fall.add(f"Faixa_{i+1:02d}",sheet(rows,.016),("Agua_Queda","Agua_Faixa","Agua_Sombra","Agua_Queda")[i%4],uv=True)
fall.save()


for title,is_foam in [("Cachoeira_Espuma",True),("Cachoeira_Ondulacao",False)]:
    part=Piece(title)
    for i in range(18 if is_foam else 10):
        r=i/(18 if is_foam else 10)
        angle=i*tau/(18 if is_foam else 10)+.3*sin(i*2)
        if is_foam:
            cx=(.49+.62*r)*cos(angle)
            cy=(.34+.62*r)*sin(angle)
            pt=resize(ellipse(.17+.10*r,.04+.11*r,7,angle,.28),1,1,cx,cy)
        else:
            rx,ry=(1.02,.53) if i%2==0 else (1.53,.78)
            a=[angle+k*.073 for k in range(5)]
            pt=[(rx*cos(p),ry*sin(p)) for p in a]+[((rx-.028)*cos(p),(ry-.028)*sin(p)) for p in reversed(a)]
        part.add(f"Fragmento_{i+1:02d}",profile(pt,.008,.02+.003*(i%3)),"Espuma" if is_foam else "Ondulacao")
    part.save()


def crystal(part,name,x,y,z,r,h,lean,variant=0):
    hexagon=ellipse(r,r*.85,6,random.random(),.13)
    lx,ly=lean
    rings=[
        (z,resize(hexagon,.76,.76,x,y)),
        (z+h*.25,resize(hexagon,1,1,x+lx*.20,y+ly*.20)),
        (z+h*.79,resize(hexagon,.80,.80,x+lx*.77,y+ly*.77)),
    ]
    tip=[rings[-1],(z+h,resize(hexagon,.075,.065,x+lx,y+ly))]
    material=("Cristal_Ciano","Cristal_Claro","Cristal_Violeta")[variant]
    part.add(name+"_Corpo",loft(rings),material,uv=True)
    part.add(name+"_Ponta",loft(tip),"Violeta_Ponta" if variant==2 else "Cristal_Ponta")


for title,h,n in [("Cristais_Pequenos",.185,3),("Cristais_Medios",.43,5),("Cristais_Grandes",.88,8)]:
    part=Piece(title)
    for i,(x,y) in enumerate([(0,0),(-.35,-.13),(.32,-.2),(.1,.26)]):
        part.add(f"Pedra_{i+1}",chunk(x*h,y*h,0,h*(.75 if i==0 else .56),h*.49,h*(.17 if i==0 else .13)),rock_colors[i],uv=True)
    for i,(x,y,r,k,lx,ly) in enumerate([
        (0,.025,.115,.91,.16,.031),(-.21,.09,.082,.56,-.20,.07),
        (.18,-.09,.092,.51,.24,-.12),(-.13,-.19,.05,.31,-.17,-.19),
        (.23,.13,.063,.41,.12,.11),(.28,-.23,.055,.27,.23,-.09),
        (-.32,.005,.057,.39,-.29,.039),(.04,-.22,.06,.45,.035,-.21)
    ][:n]):
        crystal(part,f"Cristal_{i+1}",x*h,y*h,h*(.10 if i==0 else .065),r*h,k*h,(lx*h,ly*h),2 if i in (4,7) and n>5 else i%2)
    part.save()


for violet in (False,True):
    part=Piece("Veio_Violeta" if violet else "Veio_Ciano")
    # A frente é -Y. As fraturas minerais ficam na frente da matriz.
    part.add("Matriz",chunk(0,.10,0,4.29,1.15,2.50,shear=.055,n=10),"Basalto",uv=True)
    for i,(x,y,w,h) in enumerate([(-1.48,-.2,1.38,1.99),(-.62,-.23,1.44,2.47),(.54,-.27,1.59,2.62),(1.45,-.19,1.42,2.36)]):
        part.add(f"Camada_{i+1}",chunk(x,y,.04,w,.72,h,shear=.10),rock_colors[i%4],uv=True)
    if violet:
        routes=[
            [(-.80,.15),(-.28,.56),(.19,1.01),(.48,1.60),(1.17,2.48)],
            [(.19,1.01),(.87,1.16),(1.47,1.40),(1.81,1.73)],
            [(-.28,.56),(-.83,.78),(-1.28,.99)],
            [(.48,1.60),(.29,1.92),(.38,2.39)],
        ]
    else:
        routes=[
            [(-1.98,.55),(-1.59,.59),(-.99,.90),(-.62,.99),(-.10,1.31),(.26,1.55),(.86,1.77),(1.55,2.14)],
            [(-.99,.90),(-.52,.72),(.04,.73),(.37,.95),(.84,1.02)],
            [(.26,1.55),(.31,1.84),(.66,2.18)],
            [(.84,1.02),(1.31,1.06),(1.85,1.39)],
        ]
    for i, route in enumerate(routes):
        # As seções achatadas deixam a fenda visível sem formar um cabo grosso.
        for j,((a,z),(b,h)) in enumerate(zip(route,route[1:])):
            largura=(.115 if i==0 else .066)*(1.1-.23*sin(j*2))
            distance=((b-a)**2+(h-z)**2)**.5
            nx,nz=(h-z)/distance,(a-b)/distance
            row=[
                [(a+nx*largura*.30,-.662,z+nz*largura*.30),(a-nx*largura*.30,-.670,z-nz*largura*.30)],
                [((a+b)/2+nx*largura*.59,-.684,(z+h)/2+nz*largura*.59),((a+b)/2-nx*largura*.48,-.696,(z+h)/2-nz*largura*.48)],
                [(b+nx*largura*.30,-.647,h+nz*largura*.30),(b-nx*largura*.30,-.661,h-nz*largura*.30)]
            ]
            part.add(f"Fenda_{i+1}_{j+1}",sheet(row,.018),"Minerio_Violeta" if violet else "Minerio_Ciano")
    for i,(x,z) in enumerate([(-1.02,.86),(.14,1.31),(1.18,1.8)] if not violet else [(-.42,.62),(.48,1.55),(1.47,1.47)]):
        crystal(part,f"Afloramento_{i+1}",x,-.671,z,.06+.015*i,.20+.055*i,(.091,-.124),2 if violet else i%2)
    part.save()


part=Piece("Bomba_de_Drenagem")
for side in (-1,1):
    part.add(f"Longarina_{side+2}",box((2.15,.20,.14),(0,side*.37,.07),edge=.031),"Madeira_Cerne",uv=True)
    for i,x in enumerate((-.59,.68)):
        part.add(f"Chapa_{side+2}_{i+1}",box((.28,.25,.054),(x,side*.27,.159),edge=.012),"Ferro_Ferrugem")
        for j in (-1,1):
            part.add(f"Fixador_{side+2}_{i+1}_{j+2}",cyl(.036,.032,(x+j*.085,side*.28,.198),sides=6),"Ferro_Mina")
part.add("Cabecote",box((.40,.53,.60),(-.53,0,.50),edge=.039),"Ferro_Mina",uv=True)
part.add("Manilha",box((.38,.47,.09),(-.53,0,.82),edge=.016),"Ferro_Ferrugem")
part.add("Corpo_Fundido",cyl(.254,1.04,(.20,0,.49),"x"),"Ferro_Mina",uv=True)
part.add("Pe_de_Apoio",box((.22,.44,.33),(.68,0,.293),edge=.018),"Ferro_Mina")
for i,x in enumerate((-.334,.675,.738)):
    part.add(f"Flange_{i+1}",cyl(.288,.085,(x,0,.49),"x"),"Ferro_Ferrugem" if i!=1 else "Ferro_Mina")
    for j in range(8):
        a=j*tau/8
        part.add(f"Rebite_{i+1}_{j+1}",cyl(.032,.040,(x+.053,.244*cos(a),.49+.244*sin(a)),"x",6),"Ferro_Graxa")
part.add("Haste",cyl(.082,.26,(.85,0,.49),"x"),"Ferro_Graxa")
part.add("Tubo_de_Succao",tube([(-.70,0,.56),(-1.01,0,.56),(-1.17,0,.49),(-1.23,0,.34),(-1.23,0,.21)],.105),"Ferro_Mina")
part.add("Bocal",cyl(.13,.11,(-1.23,0,.24)),"Ferro_Ferrugem")
part.add("Tubo_de_Saida",tube([(.54,.10,.54),(.56,.42,.54),(.56,.55,.44),(.56,.64,.35),(.56,.81,.35)],.080),"Ferro_Mina")
part.add("Saida_Anel",cyl(.106,.10,(.56,.83,.35),"y"),"Ferro_Ferrugem")
for side in (-1,1):
    part.add(f"Suporte_Alavanca_{side+2}",box((.13,.063,.37),(-.62,side*.113,.985),edge=.013),"Ferro_Mina")
part.add("Pino_Alavanca",cyl(.073,.29,(-.62,0,1.15),"y",10),"Ferro_Ferrugem")
part.add("Alavanca",box((1.34,.09,.083),(.02,0,1.28),rotation=(0,-12,0),edge=.012),"Ferro_Mina")
part.add("Empunhadura",box((.30,.11,.11),(.69,0,1.422),rotation=(0,-12,0),edge=.027),"Madeira_Clara",uv=True)
part.save()


part=Piece("Polia_Quebrada")
for side in (-1,1):
    part.add(f"Pe_{side+2}",box((.37,.74,.14),(side*.81,0,.07),edge=.016),"Madeira_Fim")
    for leg in (-1,1):
        part.add(f"Cavalete_{side+2}_{leg+2}",box((.17,.192,1.94),(side*.66,leg*.18,1.02),rotation=(leg*8,-side*10,0),edge=.021),"Madeira_Cinza",uv=True)
part.add("Viga_Alta",box((1.36,.29,.16),(0,0,1.88),edge=.018),"Madeira_Cerne",uv=True)
part.add("Travessa_Baixa",box((1.68,.13,.13),(0,.198,.31),edge=.014),"Madeira_Cerne")
part.add("Aro_Fraturado",f"arc_tube(center=(0,-.29,1.04),rx=.59,rz=.59,start=-23,end=302,r=.053)","Ferro_Ferrugem")
part.add("Canaleta",f"arc_tube(center=(0,-.35,1.04),rx=.581,rz=.581,start=-23,end=302,r=.028)","Ferro_Mina")
part.add("Cubo",cyl(.135,.24,(0,-.31,1.04),"y"),"Ferro_Mina")
part.add("Cubo_Porca",cyl(.081,.08,(0,-.468,1.04),"y",6),"Ferro_Ferrugem")
for i,a in enumerate((0,61,119,178,239,294)):
    angle=a*tau/360
    r=.30 if i!=5 else .14
    part.add(f"Raio_{i+1}",box((.57 if i!=5 else .26,.07,.073),(r*cos(angle),-.287,1.04+r*sin(angle)),rotation=(0,-a,0),edge=.009),"Ferro_Mina")
part.add("Corda_Rompeu",tube([(-.51,-.347,1.30),(-.62,-.33,1.00),(-.67,-.29,.76),(-.59,-.35,.59),(-.68,-.39,.51)],.023),"Corda_Cais")
part.save()


part=Piece("Galeria_Selada")
for side in (-1,1):
    part.add(f"Montante_{side+2}",box((.24,.25,2.47),(side*.99,.06,1.25),rotation=(0,-side*3,0),edge=.025),"Madeira_Cerne",uv=True)
    part.add(f"Rocha_do_Batente_{side+2}",chunk(side*1.24,.21,0,.61,.91,2.67,shear=-side*.055),"Ardosia_Neutra",uv=True)
part.add("Verga",box((2.31,.27,.22),(0,.06,2.38),edge=.031),"Madeira_Fim",uv=True)
part.add("Diagonal",box((.16,.16,2.57),(.02,.01,1.24),rotation=(0,-39,0),edge=.022),"Madeira_Cinza",uv=True)
for i,(z,a) in enumerate([(.48,-3),(.96,4),(1.50,-2),(1.98,2)]):
    part.add(f"Prancha_{i+1}",box((2.17,.16,.29),(0,-.126,z),rotation=(0,a,0),edge=.024),wood_colors[i],uv=True)
    for side in (-1,1):
        part.add(f"Cavilha_{i+1}_{side+2}",cyl(.033,.03,(side*.91,-.215,z+side*.023),"y",sides=6),"Ferro_Ferrugem")
for i,(x,y) in enumerate([(-1.01,-.4),(-.71,-.28),(-.53,-.65),(.9,-.4),(1.15,-.61),(1.21,-.28)]):
    part.add(f"Entulho_{i+1}",chunk(x,y,0,random.uniform(.27,.54),.35,random.uniform(.14,.33)),rock_colors[i%5])
part.save()


def page_height(x,y):
    return .011+abs(x)*.082+abs(y)*.051+.23*max(0,abs(x)+abs(y)-.25)


part=Piece("Pista_Planta_Dobrada")
creases=(-.245,-.182,-.121,-.058,0,.059,.121,.18,.242)
rows=[]
for j,y in enumerate((-.154,-.109,-.070,-.035,0,.039,.078,.114,.151)):
    row=[]
    for i,x in enumerate(creases):
        corner=i in (0,8) and j in (0,8)
        outer=i in (0,8) or j in (0,8)
        row.append((x+.0026*sin(i*j+1) if outer else x,
                    y+.0029*cos(i+j*2) if outer else y,
                    page_height(x,y)+(.013 if corner else 0)))
    rows.append(row)
part.add("Papel_Dobrado",sheet(rows,.0024),"Papel_Palha",uv=True)
# Traços em miniatura orientados pela planta existente, em duas colunas.
paths=[
    [(-.147,.085),(-.163,.043),(-.157,.016),(-.191,.031),(-.22,.013),(-.229,-.016)],
    [(-.191,.031),(-.203,.001),(-.187,-.032),(-.169,-.037),(-.149,-.004),(-.157,.016)],
    [(-.149,-.004),(-.105,-.014),(-.071,-.003),(-.054,-.039),(-.055,-.06)],
    [(-.149,-.004),(-.151,-.073),(-.123,-.097),(-.131,-.122),(-.171,-.136)],
    [(.141,.048),(.102,.035),(.088,.011),(.092,-.016),(.072,-.033),(.052,-.064),(.069,-.116)],
    [(.058,-.055),(.088,-.078),(.119,-.065),(.150,-.05),(.178,-.046),(.207,-.069)],
    [(.178,-.046),(.186,-.077),(.167,-.092)]
]
for i,path in enumerate(paths):
    points=[]
    for (x,y),(a,b) in zip(path,path[1:]):
        steps=max(1,round(hypot(a-x,b-y)/.014))
        points.extend((x+(a-x)*k/steps,y+(b-y)*k/steps) for k in range(steps))
    points.append(path[-1])
    part.add(f"Traco_{i+1}",tube([(x,y,page_height(x,y)+.004) for x,y in points],.00135),"Grafite")
part.save()


part=Piece("Pista_Nota_do_Mineiro")
rows=[[(x,y,.003+abs(x)*.036+abs(y)*.023) for x in (-.098,-.033,.032,.094+wiggle)] for y,wiggle in ((-.068,.001),(-.036,-.004),(.003,.002),(.033,-.001),(.069,-.004))]
part.add("Papel",sheet(rows,.0017),"Papel_Palha",uv=True)
for i,(y,l) in enumerate([(-.027,.112),(.000,.134),(.025,.128),(.042,.081)]):
    points=[(-.070+l*j/12,y+random.uniform(-.0026,.0028),.00425+abs(-.070+l*j/12)*.036+abs(y)*.023) for j in range(13)]
    part.add(f"Grafite_{i+1}",tube(points,.00067),"Grafite")
part.save()
