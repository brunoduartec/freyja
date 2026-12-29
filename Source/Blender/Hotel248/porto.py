"""Extensão de hotel.py. Coordenadas Unity em metros, mar em y=-0,85."""
def deck(x,z,width,length,level=0):
    n=round(length/.245)
    for j in range(n):
        box(pick(['Tabua2','Tabua3','Tabua4']),x,level-.073,z-length/2+(j+.5)*length/n,
            width,.146,length/n-.006)
    for sign in (-1,1):
        box('Noz',x+sign*(width/2-.104),level-.221,z,.195,.236,length)


def pile(x,z,top):
    lathe('Noz',x,z,[(-2.31,.163),(-.67,.16),(-.58,.149),(top,.151)],9)
    lathe('Cedro',x,z,[(top,.15),(top+.02,.142)],9)
    for y in (top-.089,top-.152):
        lathe('Corda',x,z,[(y,.153),(y+.021,.172),(y+.057,.154)],9)


def stilts():
    # O térreo inteiro repousa em travessas. A passarela se estreita na saída dos arcos.
    for i in range(-9,8):
        for j in range(-14,-1):
            box('Laje'+str(rng.randint(1,4)),i*.5+.25,-.037,j*.5+.25,.493,.074,.493)
    deck(-.12,-1.04,10.48,18.24,-.086)
    deck(2,3.745,4,9.49)
    deck(2,9.54,4.44,2.92)
    for x in (-5.11,-2.51,.09,2.17,4.87):
        for j in range(7):
            z=7.85-j*2.93
            pile(x,z,.71 if x in (-5.11,4.87) or (x<0 and j==0) else -.17)
            if j:
                rod('Cedro',(x,-1.2,z),(x,-.32,z+2.92),.102,4)
                rod('Cedro',(x,-.32,z),(x,-1.2,z+2.92),.102,4)
            if x==-5.11: box('Cedro',-.12,-.37,z,10.44,.236,.23)
    # Ala dos quartos: passadiço lateral e estacas até o fundo do corredor.
    deck(4.67,-23.32,.9,26.32,-.086)
    for j in range(7,16):
        z=7.85-j*2.93
        for x in (.09,2.17,4.87) if z<-17 else (-5.11,-2.51,.09,2.17,4.87):
            pile(x,z,.71 if x==4.87 else -.17)
            rod('Cedro',(x,-1.2,z),(x,-.32,z+2.92),.102,4)
        box('Cedro',2.4,-.37,z,5.4,.236,.23)
    for x in (.09,3.91):
        for z in (8.21,10.28):
            pile(x,z,.86)
            rod('Noz',(x,-1.06,z),(x,-.16,z+1.69),.091)
        box('Pinho',x,.691,9.5,.126,.119,3.61)
        for j in range(11):
            box('Verde',x,.347,7.969+j*.311,.051,.68,.06)
    for z in (-1,2,5,7.6):
        box('Ferro',4.83,.36,z,.09,.74,.09)
    for y in (.26,.69):
        box('Pinho',4.83,y,3.25,.107,.085,8.72)
        box('Pinho',-2.53,y,7.85,5.18,.091,.088)
    for j in range(14):
        box('Verde',-5+j*.377,.311,7.85,.056,.671,.069)
    for z in (1.19,4.75):
        plant(4.37,z)
    finish('Estacas')


def tub(x,z,y=0,r=.32):
    lathe('Couro',x,z,[(y,r*.85),(y+r,r),(y+2.48*r,r*.85)],12)
    for a in (.21,.61,1.91,2.27):
        rr=r*(1.03-.107*abs(a-1.24))
        lathe('Ferro',x,z,[(y+r*a,rr),(y+r*(a+.13),rr)],12)
    lathe('Cedro',x,z,[(y+r*2.49,r*.69),(y+r*2.52,r*.69)],12)


def crate(x,z,y=0):
    box('Noz',x,y+.183,z,.706,.364,.489)
    for side in (-1,1):
        for n in range(3):
            box('Couro',x,y+.077+n*.127,z+side*.248,.72,.11,.025)
            box('Lona',x+side*.361,y+.077+n*.127,z,.031,.11,.53)
        for end in (-1,1):
            box('Cedro',x+end*.291,y+.205,z+side*.276,.075,.41,.055)
    for i in range(8):
        lathe(pick(['AcoFrio','Esmalte','Azul']),x+rand(-.245,.25),z+rand(-.19,.19),
              [(y+.347,.014),(y+.39,.063),(y+.42,.011)],5,.57)


def ring(x,y,z,along=False):
    def rim(a):
        return (x if along else x+.35*cos(a),y+.35*sin(a),z+.35*cos(a) if along else z)
    for i in range(20):
        rod('Linho' if i%5<2 else 'Boia',rim(i*pi/10),rim((i+1.05)*pi/10),.082,7)


def stalls():
    # O acesso lateral abriga o equipamento da pesca da madrugada.
    for x,z,w,d in [(-2.16,16.01,4.31,6.6),(5.42,19.8,2.84,4.5),(-1.44,24.36,2.88,3.4)]:
        deck(x,z,w,d,-.085)
        sign=-1 if x<0 else 1
        outer=x+sign*(w/2-.19)
        for zz in (z-d/2+.21,z,z+d/2-.21):
            pile(outer,zz,.73)
        box('Cedro',outer,.55,z,.095,.1,d)
        for i in range(3):
            tub(outer-sign*.54,z-.95+i*.87,-.085,.285+i*.021)
    # Toldo de lona listrada sobre a banca, com franjas onduladas.
    for x in (-3.87,-.91):
        for z in (13.28,17.52):
            box('Pinho',x,1.212,z,.137,2.66,.137)
            box('Ouro',x,2.406,z,.171,.133,.171)
        box('Pinho',x,2.332,15.4,.114,.124,4.56)
    for i in range(12):
        z=13.06+.389*i
        m='Linho' if i%2 else 'Boia'
        for x in (-4.156,-.61):
            poly(m,[(x,2.385,z),(x,2.385,z+.39),(-2.383,3.01,z+.39),(-2.383,3.01,z)],True)
            poly(m,[(x,2.385,z),(x,2.385,z+.39),(x,2.192,z+.39),(x,2.105,z+.19),(x,2.192,z)],True)
    for x,z in [(-1.57,14.01),(-1.54,14.65),(-1.56,15.27),(-1.56,15.89),(-1.56,16.51)]:
        crate(x,z,.663)
    box('Cedro',-1.58,.59,15.29,1.02,.151,3.388)
    for z in (13.92,16.55):
        for x in (-1.92,-1.24): box('Noz',x,.24,z,.11,.63,.104)
    for x,z in [(4.62,18.53),(4.63,19.22),(-.81,23.55),(-1.63,23.55),(-1.42,24.21)]:
        crate(x,z,-.085)
    crate(-1.1,23.55,.339)
    for x,z in [(4.25,18.3),(4.25,21.5)]:
        box('Noz',x,1.49,z,.125,3.24,.121)
    # Rede suspensa com flutuadores e chumbos.
    def node(i,j):
        t=i/12
        return (4.27+.19*sin(t*9+j*.17),2.49-j*.165-4*t*(1-t)*.52,18.3+t*3.2)
    for i in range(13):
        a=node(i,0)
        lathe('Boia' if i%2 else 'Linho',a[0],a[2],[(a[1]-.09,.041),(a[1],.078),(a[1]+.09,.04)],6)
        for j in range(9):
            if i<12:
                rod('Corda',node(i,j),node(i+1,j+1),.009,4)
                rod('Corda',node(i+1,j),node(i,j+1),.009,4)
    ring(.055,1.23,12,True)
    ring(4.076,1.29,15.5,True)
    ring(-.07,1.24,26,True)
    # A câmera da corrida passa a 3,63 m. As bandeirinhas (HotelEscape.Life) ficam acima dela, antes do embarque e fora da vista do letreiro.
    for z in (13.2,17.6):
        for x in (-.22,4.22):
            box('Cedro',x,2.43,z,.124,5.1,.124)
            lathe('Ouro',x,z,[(4.981,.114),(5.12,.006)])
    finish('Mercado')
    lamp(-1.08,1.93,13.4,.86)
    finish('Balanca_Toldo',(-1.08,2.257,13.4))


def lugger(x,z,scale,paint):
    # Botes de trabalho amarrados. Proa em +Z, popa de espelho.
    def p(a,b,c): return x+a*scale,-.86+b*scale,z+c*scale
    hull=[(-2.6,.53,.6),(-1.92,.81,.54),(-.65,.94,.49),(.79,.87,.5),(1.88,.53,.64),(2.65,.018,.99)]
    for side in (-1,1):
        for (a,u,ha),(b,v,hb) in zip(hull,hull[1:]):
            for m,h1,h2,r1,r2 in [('Noz',-.61,.21,.46,.96),(paint,.21,.72,.96,1),('Branco',.72,.88,1,1),('Pinho',.88,1,1,1)]:
                poly(m,[p(side*u*r1,ha*h1,a),p(side*u*r2,ha*h2,a),
                        p(side*v*r2,hb*h2,b),p(side*v*r1,hb*h1,b)],True)
            rod('Couro',p(side*u,ha,a),p(side*v,hb,b),.047*scale)
    # Espelho de popa: fecha o casco nas mesmas faixas do costado, com verdugo, leme e cadaste.
    a,u,ha=hull[0]
    for m,h1,h2,r1,r2 in [('Noz',-.61,.21,.46,.96),(paint,.21,.72,.96,1),('Branco',.72,.88,1,1),('Pinho',.88,1,1,1)]:
        poly(m,[p(-u*r1,ha*h1,a),p(u*r1,ha*h1,a),p(u*r2,ha*h2,a),p(-u*r2,ha*h2,a)],True)
    rod('Couro',p(-u,ha,a),p(u,ha,a),.056*scale)
    box('Cedro',*p(0,.02,a-.05),.085*scale,.98*scale,.09*scale)
    box('Noz',*p(0,-.16,a-.23),.05*scale,.92*scale,.31*scale)
    box('Bronze',*p(0,.26,a-.1),.075*scale,.05*scale,.17*scale)
    for y,d,w,h,m in [(.25,0,1.31,3.9,'Cedro'),(.53,-2.55,1.05,.11,paint),(.56,1,1.6,.26,'Couro')]:
        box(m,*p(0,y,d),scale*w,scale*.091,h*scale)
    box('Branco',*p(0,.98,-.72),scale*1.29,scale*1.27,scale*1.58)
    box(paint,*p(0,1.68,-.72),scale*1.51,scale*.131,scale*1.82)
    for side in (-1,1):
        for d in (-1.08,-.36):
            box('Vidro',*p(.652*side,1.28,d),scale*.03,scale*.448,scale*.53)
        box('Vidro',*p(.32*side,1.28,-1.52),scale*.485,scale*.437,scale*.031)
        for d in (-1.83,.46):
            rod('Corda',p(.926*side,.55,d),p(.926*side,.25,d),.016)
            lathe('Linho',x+.91*scale*side,z+d*scale,[(-.91,.054),(-.76,.132),(-.477,.113),(-.409,.056)],7)
    rod('Noz',p(0,0,.59),p(0,3.91,.59),.048*scale)
    rod('Noz',p(-1.18,2.74,.59),p(1.18,2.74,.59),.043*scale)
    for side in (-1,1): rod('Ferro',p(0,3.75,.59),p(.48*side,.72,-2.23),.013*scale)
    poly('Boia',[p(0,3.84,.59),p(.95,3.52,.844),p(0,3.23,.59)],True)
    lamp(*p(.87,2.43,.59),.66*scale)


def haven():
    for i,(x,z,r,c) in enumerate([(-5.66,16.5,1.11,'Boia'),(8.42,19.81,1.12,'Verde'),
                                 (-4.39,24.31,1.03,'Anil'),(-7.62,33,1.23,'Pinho'),
                                 (12,39,1.64,'Boia'),(19,23,1.25,'Anil')]):
        lugger(x,z,r,c)
        finish('Traineira_'+str(i))
    # Molhe baixo com baliza na entrada da enseada.
    for i in range(29):
        x=-29+i*.767
        z=38+sin(i/9)*2
        radius=rand(.81,1.85)
        lathe('Costa',x,z,[(-2.3,radius),(-.53,radius*1.18),(rand(-.17,.53),radius*.72)],7)
    for x in (-23,-17,-11):
        box('Pinho',x,1,40,.151,2.67,.161)
        lamp(x,2.39,40,1.21)
    x,z=-9,39.75
    for m,y,h,r,s in [('Cantaria',-.42,1.21,1.84,1.61),('Branco',.79,1.7,1.23,1.08),
                      ('Boia',2.49,1.08,1.08,1),('Branco',3.57,1.77,1,.83),
                      ('Boia',5.34,1.01,.83,.75),('Noz',6.35,.32,1.11,1.11),
                      ('Chama',6.67,1.36,.74,.74),('Boia',8.03,.94,1.07,.055)]:
        lathe(m,x,z,[(y,r),(y+h,s)],10)
    for i in range(8):
        a=i*pi/4
        box('Ferro',x+.735*cos(a),7.33,z+.735*sin(a),.063,1.4,.066)
    finish('Molhe')
    # A margem oposta acompanha o relevo, com janelas âmbar espaçadas.
    for i in range(18):
        x=-44+i*4.9
        if -7<x<7: continue
        z=53+4*cos(.6*i)
        h=rand(2.3,6.3)
        lathe('Costa',x,z,[(-1.8,5.9),(h*.4,3.57)],7)
        box(pick(['Areia','Cal','Nuvem']),x,h*.9,z,4.36,h,3.9)
        for sign in (-1,1):
            poly('Telha',[(x+sign*2.44,h*1.4,z-2.2),(x+sign*2.44,h*1.4,z+2.2),
                          (x,h*1.4+1,z+2.2),(x,h*1.4+1,z-2.2)],True)
        poly('Cal',[(x-2.25,h*1.4,z-2),(x+2.25,h*1.4,z-2),(x,h*1.4+1,z-2)],True)
        for j in (-1,0,1):
            for k in range(1+int(h>4.13)):
                u,y=x+j*1.28,h*1.4-.94-k*1.91
                box('Pinho',u,y,z-1.98,.816,1.2,.12)
                box(pick(['Vidro','Vidro','Sulco']),u,y,z-2.06,.589,.949,.08)
    finish('Margem')
