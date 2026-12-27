"""Extensão de hotel.py: marcas de quem mora, trabalha e se hospeda ali. Coordenadas Unity em metros.

Tudo encostado nas paredes ou fora do corrimão. A corrida usa a faixa central.
"""
vivo = Random(24801)


def quadro(x, y, z, w, h, side, cena):
    """Quadro na parede em X, voltado para `side`. Moldura, passe-partout e uma marinha simples."""
    def at(d): return x+side*d
    box('Noz',at(.028),y,z,.056,h+.13,w+.13)
    box('Ouro',at(.053),y,z,.03,h+.05,w+.05)
    box('Tinta',at(.064),y,z,.024,h,w)
    def mancha(mat, outline, d=.079):
        poly(mat,[(at(d),y+b*h,z+a*w) for a,b in outline],True)
    if cena == 'retrato':
        # Um capitão antigo: casaco, barba grisalha e quepe de pala. Os traços somem na penumbra.
        box('Couro',at(.066),y,z,.026,h,w)
        mancha('TelaSombra',[(-.5,-.5),(-.44,-.24),(-.2,-.12),(.2,-.12),(.44,-.24),(.5,-.5)],.081)
        for b in (-.27,-.37,-.47):
            for a in (-.1,.1):
                mancha('Ouro',[(a-.025,b-.02),(a-.025,b+.02),(a+.025,b+.02),(a+.025,b-.02)],.083)
        mancha('TelaPele',[(-.2,-.1),(-.2,.18),(.2,.18),(.2,-.1)],.084)
        # Barba larga, bigode e olhos sob a pala.
        mancha('TelaClara',[(-.215,.05),(-.2,-.13),(-.08,-.23),(.08,-.23),(.2,-.13),(.215,.05),(.12,-.01),(-.12,-.01)],.087)
        for a in (-.09,.09):
            mancha('TelaSombra',[(a-.03,.095),(a-.03,.125),(a+.03,.125),(a+.03,.095)],.089)
        mancha('Vaso',[(-.03,.02),(-.025,.09),(.025,.09),(.03,.02)],.089)
        mancha('TelaSombra',[(-.2,.17),(-.27,.31),(-.15,.38),(.15,.38),(.27,.31),(.2,.17)],.088)
        mancha('TelaClara',[(-.2,.17),(-.215,.21),(.215,.21),(.2,.17)],.091)
        return
    mancha('Ceu',[(-.5,-.08),(.5,-.08),(.5,.12),(-.5,.17)])
    mancha('TelaMar',[(-.5,-.5),(.5,-.5),(.5,-.08),(-.5,-.08)],.081)
    if cena == 'farol':
        mancha('TelaSombra',[(-.5,-.2),(-.05,-.2),(-.16,-.02),(-.36,.05),(-.5,.02)],.084)
        mancha('TelaClara',[(-.33,0),(-.23,0),(-.25,.33),(-.31,.33)],.087)
        mancha('Tapete',[(-.34,.33),(-.22,.33),(-.28,.43)],.089)
    else:
        mancha('TelaSombra',[(-.2,-.22),(.17,-.22),(.25,-.1),(-.27,-.1)],.084)
        mancha('TelaClara',[(-.02,-.07),(-.02,.36),(-.24,-.07)],.087)
        mancha('TelaClara',[(.02,-.07),(.02,.31),(.2,-.07)],.087)


def flores_no_vaso(x, y, z, mat='Rosa'):
    lathe('Cobalto',x,z,[(y,.05),(y+.08,.085),(y+.17,.05),(y+.2,.06)],8)
    for i in range(11):
        a = i*2.4
        r = .05+.09*vivo.random()
        top = y+.3+.17*vivo.random()
        q = (x+r*cos(a),top,z+r*sin(a))
        rod('Folha',(x+.02*cos(a),y+.19,z+.02*sin(a)),q,.007,3)
        lathe(mat if i%3 else 'Flor',q[0],q[2],[(top-.02,.012),(top+.02,.046),(top+.05,.02)],5)


def aparador(x, z, side):
    """Mesinha estreita de corredor, com toalha e vaso."""
    c = x+side*.18
    box('Cedro',c,.79,z,.31,.045,.82)
    box('Noz',c,.71,z,.27,.12,.74)
    for a in (-.105,.105):
        for b in (-.34,.34):
            box('Noz',c+a,.36,z+b,.045,.72,.045)
    box('Linho',c,.816,z,.318,.008,.4)
    box('Linho',c+side*.16,.745,z,.006,.14,.4)
    flores_no_vaso(c,.82,z)


def sapatos(x, z, turn, mat='Couro'):
    for s in (-.085,.085):
        a, b = x+s*cos(turn), z+s*sin(turn)
        c, d = -sin(turn), cos(turn)
        lathe('Ferro',a+.04*c,b+.04*d,[(.0,.062),(.022,.064)],8,1.75)
        lathe(mat,a+.05*c,b+.05*d,[(.022,.06),(.07,.052),(.09,.03)],8,1.7)
        lathe(mat,a-.03*c,b-.03*d,[(.06,.05),(.16,.047),(.165,.03)],8)


def guarda_chuvas(x, y, z):
    lathe('Bronze',x,z,[(y,.13),(y+.05,.15),(y+.46,.14),(y+.5,.16)],10)
    for i,m in enumerate(('Tapete','Pinho','Listra')):
        a = i*2.1+.4
        base,top = (x+.03*cos(a),y+.12,z+.03*sin(a)),(x+.12*cos(a),y+.86,z+.12*sin(a))
        rod(m,base,tuple(p+(q-p)*.8 for p,q in zip(base,top)),.035,6)
        rod('Cedro',base,top,.012,5)
        rod('Cedro',top,(top[0]+.06*cos(a),top[1]+.05,top[2]+.06*sin(a)),.014,5)


def quarto_vivo():
    """Coordenadas do quarto, antes de subir ao andar. As cortinas são de HotelEscape.Life."""
    rod('Bronze',(-4.1,2.66,1.83),(-1.5,2.66,1.83),.018,6)
    for x in (-4.12,-1.48):
        lathe('Ouro',x,1.83,[(2.625,.012),(2.66,.04),(2.695,.012)],6)
    quadro(-.124,1.9,-1.42,.62,.46,-1,'barco')
    # Tapete de retalhos ao lado da cama e a roupa de quem deitou com pressa.
    box('Listra',-1.95,.004,-.02,.9,.01,1.5)
    for i in range(5):
        box(('Tapete','Lona','Linho','Tapete','Lona')[i],-1.95,.007,-.6+.29*i,.82,.01,.17)
    for a in (-.2,.2):
        for b in (-.19,.19):
            box('Noz',-.55+a,.22,-1.62+b,.04,.44,.04)
        box('Noz',-.55+a,.7,-1.81,.04,.56,.04)
    box('Cedro',-.55,.455,-1.62,.46,.04,.45)
    for h in (.66,.86):
        box('Cedro',-.55,h,-1.81,.4,.09,.03)
    loft('Listra',[[(-.55+a*w,h,-1.79+b*.06) for a,b in ((-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5))]
                   for h,w in ((.52,.4),(.8,.44),(.97,.41),(.99,.3))])
    finish('Quarto_vivo')
    scene.objects['Quarto_vivo'].location += Vector((0,32,4))


def corredor_vivo():
    for z,c in ((-25.35,'barco'),(-20.3,'farol')):
        quadro(.0,1.86,z,.78,.58,1,c)
    quadro(4.,1.84,-30.95,.62,.8,-1,'retrato')
    quadro(4.,1.86,-22.7,.86,.6,-1,'barco')
    aparador(.06,-25.35,1)
    aparador(3.94,-30.95,-1)
    sapatos(.42,-28.5,1.5)
    sapatos(3.6,-24.0,-1.4,'Noz')
    # Jornal dobrado e bandeja de quem jantou no quarto.
    box('Marfim',3.64,.012,-28.42,.26,.024,.34)
    box('Sombra',3.64,.026,-28.42,.2,.004,.05)
    lathe('AcoFrio',.42,-21.55,[(0,.17),(.014,.19)],12)
    lathe('Esmalte',.42,-21.55,[(.014,.1),(.03,.13)],10)
    lathe('Esmalte',.52,-21.42,[(.014,.035),(.1,.045)],8)
    # Cabideiro com capa e chapéu.
    box('Noz',3.86,1.72,-26.6,.05,.1,.8)
    for d in (-.28,0,.28):
        rod('Bronze',(3.84,1.72,-26.6+d),(3.74,1.77,-26.6+d),.014,5)
    loft('Pinho',[[(3.78+a*r,h,-26.88+b*r*2.2) for a,b in ((-.5,-.5),(.5,-.5),(.5,.5),(-.5,.5))]
                  for h,r in ((.72,.2),(1.2,.17),(1.66,.1),(1.76,.03))])
    lathe('Lona',3.74,-26.32,[(1.71,.17),(1.73,.17),(1.735,.1),(1.83,.09)],10)
    finish('Corredor_vivo')
    scene.objects['Corredor_vivo'].location.z = 4


def escada_viva():
    # Rodameio inclinado e quadros que descem com os degraus.
    for x,s in ((.0,1),(4.,-1)):
        for h,m,r in ((.98,'Cedro',.05),(1.07,'Ouro',.016)):
            rod(m,(x+s*.02,4+h,-17),(x+s*.02,h,-9.32),r,4)
    for z,y,c,w,h in ((-15.9,5.35,'retrato',.6,.76),(-13.4,4.02,'farol',.98,.7),(-11.6,3.1,'barco',.8,.6)):
        quadro(.0,y,z,w,h,1,c)
    for z,y,c,w,h in ((-15.4,5.25,'barco',.9,.64),(-9.75,2.66,'retrato',.56,.72)):
        quadro(4.,y,z,w,h,-1,c)
    finish('Escada_viva')


def recepcao_viva():
    # Tapete gasto de entrada, porta-guarda-chuvas, cartazes e correio à espera.
    box('Listra',2.05,.006,-5.6,1.9,.012,3.3)
    box('Tapete',2.05,.009,-5.6,1.62,.012,3.02)
    box('Ouro',2.05,.0115,-5.6,1.2,.012,2.6)
    box('Tapete',2.05,.014,-5.6,1.12,.012,2.52)
    for s in (-1,1):
        for i in range(24):
            box('Linho',1.14+i*.079,.005,-5.6+s*1.7,.03,.008,.1)
    guarda_chuvas(3.62,0,-1.32)
    for z,w,h,m in ((-7.25,.42,.58,'Marfim'),(-6.72,.36,.5,'Areia'),(-3.93,.4,.56,'Marfim')):
        box(m,3.985,1.72+vivo.uniform(-.06,.06),z,.008,h,w)
        box('Boia',3.979,1.86,z,.006,.1,w*.8)
        for k in range(4):
            box('Sombra',3.979,1.7-.07*k,z,.006,.02,w*(.7-.1*(k%2)))
    lathe('Lona',-3.6,-6.62,[(0,.27),(.2,.33),(.5,.27),(.6,.12),(.68,.17)],9)
    lathe('Lona',-3.08,-6.75,[(0,.22),(.16,.28),(.38,.22),(.46,.1),(.52,.15)],9)
    # Cadeira de quem vela a portaria, afastada às pressas.
    for a in (-.19,.19):
        for b in (-.19,.19):
            box('Noz',-1.6+a,.22,-4.35+b,.04,.44,.04)
    box('Cedro',-1.6,.46,-4.35,.45,.045,.45)
    for a in (-.19,.19):
        box('Noz',-1.6+a,.72,-4.14,.04,.52,.04)
    for h in (.72,.92):
        box('Cedro',-1.6,h,-4.14,.42,.09,.03)
    lathe('Esmalte',-2.95,-5.75,[(1.12,.035),(1.2,.047)],8)
    finish('Recepcao_viva')


def banco(x, z, length):
    for d in (-length/2+.16,length/2-.16):
        box('Ferro',x,.2,z+d,.36,.4,.05)
        box('Ferro',x-.16,.62,z+d,.05,.5,.05)
    for k in range(3):
        box('Verde',x-.12+k*.125,.43,z,.11,.035,length)
    for h in (.62,.78):
        box('Verde',x-.185,h,z,.03,.11,length)


def cesto_de_flores(x, y, z):
    for i in range(3):
        a = i*tau/3
        rod('Corda',(x,y+.56,z),(x+.2*cos(a),y+.02,z+.2*sin(a)),.008,4)
    lathe('Couro',x,z,[(y-.2,.09),(y-.06,.2),(y+.03,.23)],9)
    for i in range(34):
        a,r = i*2.4,vivo.uniform(.05,.31)
        h = y+.06+vivo.uniform(-.06,.13)-max(0,r-.2)*1.5
        s = vivo.uniform(.05,.095)
        lathe(vivo.choice(('Rosa','Flor','Folha','Lima','Rosa')),x+r*cos(a),z+r*sin(a),[(h-s,.01),(h,s),(h+s,.012)],5)


def arcada_viva():
    banco(.42,.75,1.5)
    for z in (1.7,5.12):
        rod('Ferro',(3.94,3.62,z),(3.94,3.42,z),.02,5)
    # Heras que sobem pelos pilares e mofo no pé das paredes.
    for z in (0,3.41,6.82):
        for i in range(46):
            h = vivo.uniform(.1,3.3)
            face = vivo.choice((-1,1))
            across = vivo.uniform(-.17,.17)+.12*sin(h*3+z)
            r = vivo.uniform(.045,.1)*(1.15-h*.2)
            lathe(vivo.choice(('Folha','Musgo','Folha','Lima')),3.94+face*.2,z+across,[(h-r,.01),(h,r),(h+r,.012)],4)
    sapatos(.36,3.5,1.3,'Noz')
    # Tralha de quem sai cedo para o mar: galochas, cesto e linha.
    lathe('Couro',.38,1.95,[(0,.17),(.12,.22),(.3,.2)],9)
    for i in range(3):
        lathe('Linho',.38+.07*cos(i*2.1),1.95+.07*sin(i*2.1),[(.28,.05),(.33,.07),(.38,.04)],6)
    finish('Arcada_viva')
    for i,z in enumerate((1.7,5.12)):
        cesto_de_flores(3.94,2.88,z)
        finish('Balanca_Cesto'+str(i),(3.94,3.44,z))


def rolo(x, y, z, r=.27, turns=4):
    """Cabo enrolado no chão."""
    for k in range(turns):
        rr = r-.012*k
        n = 14
        ring = [(x+rr*cos(tau*i/n+k),y+.028+.05*k,z+rr*sin(tau*i/n+k)) for i in range(n+1)]
        for a,b in zip(ring,ring[1:]):
            rod('Corda',a,b,.03,5)


def covo(x, y, z, turn=0):
    """Armadilha de lagosta em ripas."""
    def at(a,b,c): return x+a*cos(turn)-c*sin(turn),y+b,z+a*sin(turn)+c*cos(turn)
    for i in range(7):
        t = i*pi/6
        rod('Cedro',at(.24*cos(t),.02+.32*sin(t),-.38),at(.24*cos(t),.02+.32*sin(t),.38),.017,4)
    for c in (-.38,0,.38):
        ring = [at(.24*cos(i*pi/6),.02+.32*sin(i*pi/6),c) for i in range(7)]
        for a,b in zip(ring,ring[1:]):
            rod('Noz',a,b,.02,4)
        rod('Noz',ring[0],ring[-1],.02,4)
    for s in (-1,1):
        for i in range(1,6):
            t = i*pi/6
            rod('Corda',at(.24*cos(t),.02+.32*sin(t),.38*s),at(0,.12,.38*s),.007,3)


def balde(x, y, z, mat='AcoFrio'):
    lathe(mat,x,z,[(y,.115),(y+.25,.155),(y+.27,.165)],10)
    lathe('Vidraca',x,z,[(y+.2,.14),(y+.232,.14)],10)


def cais_vivo():
    rolo(.52,0,14.2)
    rolo(3.45,0,20.4,.24,3)
    rolo(3.4,0,23.3,.22,3)
    rolo(.5,0,24.7,.3,5)
    balde(.48,0,17.2)
    balde(3.52,0,13.1,'Bronze')
    # Covos e remos no abrigo lateral da pesca.
    for x,y,z,a in ((5.1,-.085,18.7,.3),(5.62,-.085,18.95,.1),(5.34,.27,18.8,.2),(5.2,-.085,21.35,1.4),(-2.7,-.085,18.7,.7)):
        covo(x,y,z,a)
    for a,b in (((6.35,-.08,20.4),(6.5,2.15,21.9)),((6.1,-.08,20.6),(6.42,2.05,21.95))):
        rod('Cedro',a,b,.028,6)
        box('Boia',b[0],b[1],b[2],.03,.42,.16)
    rolo(-2.35,-.085,24.9,.3,4)
    balde(-.6,-.085,25.4)
    # Boias de pesca penduradas nos postes, como contas.
    for z in (12.35,19.35,26.3):
        for i,m in enumerate(('Boia','Linho','Anil','Alca')):
            y = 1.72-.19*i
            lathe(m,.03,z+.03*sin(i*2),[(y-.08,.03),(y-.03,.075),(y+.04,.075),(y+.09,.03)],7)
    # Limo onde a maré bate nas estacas, e tábuas trocadas.
    for x in (.09,3.91):
        for z in range(12,30,2):
            for i in range(5):
                a = vivo.uniform(0,tau)
                y = vivo.uniform(-.66,-.35)
                s = vivo.uniform(.05,.1)
                lathe('Musgo',x+.15*cos(a),z+.15*sin(a),[(y-s,.012),(y,s),(y+s*.7,.012)],5)
    finish('Cais_vivo')


def gaivota():
    """Pousada, com as patas na origem e o bico para +Z. HotelEscape.Life copia para cada estaca."""
    lathe('Pena',0,0,[(0,.014),(.09,.036),(.2,.078),(.31,.096),(.4,.074),(.44,.03)],8,.92)
    # Deita o corpo: a cauda fica para trás e o peito, erguido.
    c,s = cos(1.2),sin(1.2)
    for i,(x,y,z) in enumerate(verts):
        verts[i] = (x,.125+y*c+z*s,-.27+y*s-z*c)
    lathe('Pena',0,.115,[(.2,.066),(.27,.054),(.315,.056),(.36,.056),(.4,.034),(.41,.01)],8,1.08)
    for a in (-1,1):
        for mat,d,outline in [('PenaCinza',0,[(.082,.285,.09),(.104,.2,.075),(.092,.165,-.09),(.036,.15,-.31),(.03,.185,-.3),(.055,.265,-.1)]),
                              ('TelaSombra',.004,[(.06,.158,-.2),(.02,.146,-.38),(.018,.165,-.37),(.05,.19,-.2)])]:
            poly(mat,[(a*(x+d),y,z) for x,y,z in outline],True)
        box('Ferro',a*.05,.352,.14,.012,.017,.017)
        rod('Bico',(a*.032,.16,-.01),(a*.034,.008,.005),.0075,4)
        box('Bico',a*.034,.006,.022,.04,.01,.055)
    rod('Bico',(0,.342,.16),(0,.326,.245),.014,4)
    finish('Gaivota_pousada')


def costa_viva():
    # Árvores, muros e postes na encosta. Igreja iluminada no alto, para a baía ter um rumo.
    for x,h,z in morros:
        for _ in range(7):
            a,r = vivo.uniform(0,tau),vivo.uniform(1.4,7.2)
            u,v = x+r*cos(a),z+r*sin(a)
            y = h*(1-.36*max(0,min(1,(r-4)/4)))
            s = vivo.uniform(.55,1.25)
            if vivo.random() < .45:
                lathe('Musgo',u,v,[(y-.3,.5*s),(y+.9*s,.62*s),(y+2.7*s,.04)],6)
            else:
                lathe('Folha',u,v,[(y-.4,.16*s),(y+.55*s,.2*s),(y+.8*s,.95*s),(y+1.6*s,.8*s),(y+2.1*s,.2*s)],7)
    x,y,z = 25.5,7.3,46
    lathe('Costa',x,z,[(-3,11),(5,7.4),(y+.1,4.8)],9)
    box('Cal',x,y+1.7,z,3.6,3.4,5.2)
    poly('Telha',[(x-2.1,y+3.3,z-2.8),(x-2.1,y+3.3,z+2.8),(x,y+4.9,z+2.8),(x,y+4.9,z-2.8)],True)
    poly('Telha',[(x+2.1,y+3.3,z-2.8),(x+2.1,y+3.3,z+2.8),(x,y+4.9,z+2.8),(x,y+4.9,z-2.8)],True)
    poly('Cal',[(x-1.8,y+3.4,z-2.62),(x+1.8,y+3.4,z-2.62),(x,y+4.8,z-2.62)],True)
    box('Cal',x-2.5,y+3.1,z-1.9,1.5,6.2,1.5)
    lathe('Telha',x-2.5,z-1.9,[(y+6.2,1.15),(y+8.1,.05)],4)
    box('Vidro',x-2.5,y+5.1,z-2.67,.5,.9,.06)
    box('Vidro',x,y+1.1,z-2.63,.95,1.9,.06)
    for s in (-1,1):
        box('Vidro',x+s*1.15,y+2.1,z-2.63,.42,.9,.06)
    box('Ferro',x-2.5,y+8.6,z-1.9,.07,1.1,.07)
    box('Ferro',x-2.5,y+8.75,z-1.9,.5,.07,.07)
    # Cais da outra margem: muro, escadinhas e um poste a cada duas casas.
    box('Cantaria',0,-.6,49.4,92,1.7,.9)
    box('Laje3',0,.27,49.4,92,.09,1.15)
    for i in range(17):
        u = -43+i*5.35
        box('Ferro',u,1.6,49.2,.1,2.7,.1)
        box('Chama',u,3.05,49.2,.24,.34,.24)
        box('Ferro',u,3.28,49.2,.34,.09,.34)
    finish('Costa_viva')


def vida():
    quarto_vivo()
    corredor_vivo()
    escada_viva()
    recepcao_viva()
    arcada_viva()
    cais_vivo()
    gaivota()
    costa_viva()
