"""Exterior do hotel. Carregado pelo gerador hotel.py, em coordenadas Unity."""


def fachada():
    # Frente: +Z e leitura da direita para a esquerda em X. Lateral: +X.
    flores = Random(248)
    box('Cal',-.21,5.992,1.943,8.42,3.766,10.064)
    box('Areia',4.022,2,-.353,.191,4,.799)
    box('Cal',4.037,6,-1.87,.226,4,2.42)
    # Térreo sob o corredor e o quarto. Antes a ala do andar de cima ficava suspensa sobre o mar.
    box('Cal',2.04,1.8,-26.59,4.26,3.8,19.18)
    box('Cal',-2.335,1.82,-32.025,4.49,3.84,4.19)

    def painel(frente):
        def ponto(u,y,d):
            return (-u,y,7+d) if frente else (4+d,y,u)

        def peca(mat,u,y,d,w,h,t):
            a,b = (w,t) if frente else (t,w)
            box(mat,*ponto(u,y,d),a,h,b)

        def haste(mat,a,b,r=.018):
            rod(mat,ponto(*a),ponto(*b),r,4)

        def janela(u,base,alta=True):
            # Bandeira de arco abatido, cortinas abertas e travessa.
            d = 0 if frente or u>0 else .17
            peca('Areia',u,base+1.05,d,1.477,2.264,.128)
            peca('Pinho',u,base+1.07,d+.082,1.221,2.135,.101)
            peca('Vidro',u,base+1.07,d+.147,1.022,1.953,.047)
            peca('Verde',u,base+1.11,d+.195,.057,2.104,.048)
            for h in (.846,1.638):
                peca('Pinho',u,base+h,d+.193,1.097,.065,.059)
            for s in (-1,1):
                for a,b in [((.51,.11),(.269,.937)),((.269,.937),(.138,2.015))]:
                    poly('Marfim',[ponto(u+s*w,base+y,d+.178) for w,y in
                                   [(.515,a[1]),(.515,b[1]),b,(.355 if a[1]<.2 else a[0],a[1])]],True)
                peca('Ouro',u+s*.407,base+.939,d+.185,.25,.056,.034)
                peca('Verde',u+s*.822,base+1.043,d+.067,.342,2.134,.099)
                for j in range(5):
                    peca('Pinho',u+s*.822,base+.227+j*.399,d+.124,.283,.163,.037)
            arco = [ponto(u+.705*cos(i*pi/8),base+2.141+.399*sin(i*pi/8),d+.093) for i in range(9)]
            poly('Cobalto',arco,True)
            for i,(a,b) in enumerate(zip(arco,arco[1:])):
                rod('Areia',a,b,.098,4)
                if i%2:
                    rod('Ouro',ponto(u,base+2.14,d+.116),b,.02,4)
            peca('Marfim',u,base+2.531,d+.097,.207,.247,.147)
            if not alta:
                peca('Cantaria',u,base,d+.169,1.68,.157,.392)
                return
            peca('Cantaria',u,base-.072,d+.36,1.898,.156,.844)
            for s in (-1,1):
                haste('Pinho',(u+s*.664,base-.512,d+.055),(u+s*.664,base-.14,d+.663),.083)
                peca('Ferro',u+s*.884,base+.859,d+.429,.057,.067,.693)
                peca('Ouro',u+s*.884,base+.916,d+.747,.089,.119,.092)
            for h in (.143,.853):
                peca('Ferro',u,base+h,d+.744,1.806,.058,.061)
            for j in range(6):
                t=u+(j-2.5)*.3528
                peca('Ferro',t,base+.437,d+.744,.032,.869,.032)
                if j<5:
                    for s in (-1,1):
                        haste('Ferro',(t,base+.493,d+.744),(t+.1764,base+.493+s*.287,d+.744))
                        haste('Ferro',(t+.3528,base+.493,d+.744),(t+.1764,base+.493+s*.287,d+.744))

        def trepadeira(u,y,d,n=26):
            for i in range(n):
                h=i/n
                x=u+flores.uniform(-.451,.451)*(1-h*.763)+.084*sin(14*h)
                z=d+flores.uniform(-.096,.113)
                r=flores.uniform(.082,.188)
                v=y-h*1.53
                mat=flores.choice(('Flor','Musgo','Rosa','Folha','Rosa'))
                a,b,c=ponto(x,v,z)
                lathe(mat,a,c,[(b-r,.012),(b,r),(b+r,.016)],4)

        def letreiro(u):
            # Moldura esmaltada, rosetas nos cantos e letras com serifa.
            for d,w,h,m in [(.828,4.526,1.022,'Noz'),(.913,4.403,.947,'Ouro'),(.971,4.317,.857,'Pinho')]:
                peca(m,u,4.22,d,w,h,.096)
            for s in (-1,1):
                peca('Bronze',u+2.059*s,4.22,.54,.117,.208,.957)
                for h in (3.92,4.52):
                    peca('Ouro',u+2.008*s,h,1.028,.085,.084,.066)
            for j,letter in enumerate('HOTEL'):
                x=u+(j-2)*.74

                def stroke(a,b,c,d):
                    peca('Chama',x+(a+c)/2,4.22+(b+d)/2,1.054,
                         abs(c-a)+.071,abs(d-b)+.071,.058)

                if letter=='O':
                    ring=[(x+.255*cos(i*pi/6),4.22+.306*sin(i*pi/6),1.057) for i in range(13)]
                    for a,b in zip(ring,ring[1:]):
                        haste('Chama',a,b,.061)
                else:
                    for t in ((-.211,.211) if letter=='H' else (0,) if letter=='T' else (-.207,)):
                        stroke(t,-.29,t,.29)
                        for h in (-.29,.29):
                            stroke(t-.058,h,t+.058,h)
                    if letter in 'TE':
                        stroke(-.217,.29,.217,.29)
                    if letter in 'HE':
                        stroke(-.206,0,.186 if letter=='H' else .093,0)
                    if letter in 'EL':
                        stroke(-.208,-.29,.226,-.29)
                        stroke(.226,-.29,.226,-.19)

        if frente:
            inicio,fim = -4.08,4.453
            superiores = (-3.021,-.913,1.196,3.296)
            baixos = (1.052,3.251)
        else:
            inicio,fim = -36.18,7
            superiores = (-34.45,-31.55,-28.65,-25.75,-22.85,-19.95,-15.61,-12.566,-9.5,-6.686,-3.875,-1.111,1.354,3.593,5.866)
            baixos = (-33,-28.65,-24.3,-19.95,-15.61,-8.51,-5.35,-1.93)
        for y,h,d,m in [(4.016,.223,.152,'Cantaria'),(4.188,.114,.206,'Marfim'),
                        (7.444,.12,.112,'Corda'),(7.762,.175,.212,'Pinho')]:
            peca(m,(inicio+fim)/2,y,d,fim-inicio,h,.196)
        for u in superiores:
            janela(u,4.49)
        for u in baixos:
            janela(u,1.063,False)
        for u in ((.147,4.224) if frente else (-36,-26.95,-17.5,-10.878,-7.032,-.42,6.83)):
            peca('Areia',u,5.993,.114,.266,3.51,.168)
            for j in range(7):
                peca('Marfim',u,4.66+j*.416,.213,.315,.196,.093)
        for u in ((-3.518,2.914) if frente else (-30.1,-21.4,-8.918,-4.249,.846,6.112)):
            trepadeira(u,5.035,.763)
        letreiro(-.021 if frente else 3.424)
        t=2.15 if frente else -3.60
        haste('Bronze',(t,3.072,.102),(t,3.072,.531),.05)
        haste('Bronze',(t,3.072,.531),(t,2.851,.531),.026)
        lamp(*ponto(t,2.55,.531),.872)
        finish('Sacadas' if frente else 'Ala_do_mar')

    painel(True)
    painel(False)

    # Telhado de quatro águas com capas de barro e cumeeiras.
    base=[(-4.81,-17.515),(4.762,-17.515),(4.762,7.666),(-4.81,7.666)]
    topo=[(-.126,-12.836),(.126,-12.836),(.126,2.879),(-.126,2.879)]
    box('Noz',-.024,7.892,-4.925,9.512,.149,25.158)
    loft('Telha',[[(x,7.957,z) for x,z in base],[(x,9.946,z) for x,z in topo]])
    for j in range(4):
        a,b = base[j-1],base[j]
        c,d = topo[j-1],topo[j]
        rod('Couro',(b[0],7.961,b[1]),(d[0],9.95,d[1]),.154)
        rod('Noz',(a[0],7.874,a[1]),(b[0],7.874,b[1]),.135,4)
        n = 34 if j%2 else 88
        for k in range(n+1):
            t=k/n
            x,z = a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t
            # Conserva o espaçamento das telhas junto aos espigões.
            if j%2:
                f=1-abs(2*t-1)
                u,v=x,z+(c[1]-a[1])*f
            else:
                f=min(1,t*5.29,(1-t)*5.29)
                u,v=x+(c[0]-a[0])*f,z
            if f>.01:
                rod(flores.choice(('Telha','Vaso','Vaso','Couro')),(x,7.944,z),(u,7.944+1.98*f,v),.104,5)
    rod('Vaso',(0,9.95,-13),(0,9.95,3),.202)
    # Telhado da ala dos quartos, com a mesma inclinação, encaixado no espigão de trás.
    fundo,encaixe = -36.6,-14
    for beira in (4.762,-.65):
        poly('Telha',[(2.056,9.117,fundo),(2.056,9.117,encaixe),(beira,7.957,encaixe),(beira,7.957,fundo)],True)
        rod('Noz',(beira,7.874,fundo),(beira,7.874,-17.515),.135,4)
        for k in range(67):
            z=fundo+.143+k*.286
            rod(flores.choice(('Telha','Vaso','Vaso','Couro')),(beira,7.944,z),(2.056,9.104,z),.104,5)
    poly('Cal',[(4.17,7.9,-36.17),(-.1,7.9,-36.17),(2.056,9.1,-36.17)],True)
    rod('Vaso',(2.056,9.117,fundo),(2.056,9.117,encaixe),.17)
    for z in (-10.5,-3.12):
        box('Cal',1.72,9.297,z,.684,2.493,.973)
        box('Telha',1.72,10.565,z,.888,.183,1.154)
        for s in (-1,1):
            lathe('Vaso',1.72,z+.25*s,[(10.65,.194),(10.92,.145),(10.961,.174),(11.046,.182)])
    finish('Telhado')

    # Mirante octogonal do hotel e bandeirola no remate.
    x,z = 2.7,5.9
    for mat,perfil in [('Cal',[(7.861,1.11),(9.074,1.11)]),
                       ('Pinho',[(8.953,1.181),(9.114,1.181),(9.213,.964)]),
                       ('Vidro',[(9.197,.884),(10.317,.884)]),
                       ('Pinho',[(10.317,1.159),(10.458,1.159),(10.843,.684),(11.588,.123)]),
                       ('Ouro',[(11.555,.108),(11.693,.193),(11.815,.084)])]:
        lathe(mat,x,z,perfil)
    for i in range(8):
        a=i*pi/4
        def ponto(r,y):
            return x+r*cos(a),y,z+r*sin(a)
        rod('Verde',ponto(.899,9.154),ponto(.899,10.341),.084)
        rod('Ouro',ponto(1.161,10.458),ponto(.676,10.874),.036)
        rod('Ouro',ponto(.676,10.874),ponto(.122,11.587),.036)
    rod('Bronze',(x,11.556,z),(x,12.86,z),.038)
    for j,m in enumerate(('Tapete','Marfim','Tapete')):
        poly(m,[(x,12.721-j*.217,z),(x,12.506-j*.217,z),
                (x+1.379,12.385-j*.159,z-.406),(x+1.379,12.54-j*.159,z-.406)],True)
    finish('Mirante_do_hotel')

    # Azulejo figurativo e boia presos à parede voltada para os arcos.
    for mat,d,w,h in [('Verde',.058,1.54,1.328),('Marfim',.094,1.437,1.222)]:
        box(mat,d,2.14,2.384,.064,h,w)
    for s in (-1,1):
        poly('Cobalto',[(.134,1.989,2.386+s*.037),(.134,2.586,2.386+s*.037),
                        (.134,1.989,2.386+s*.501)],True)
    box('Pinho',.149,2.26,2.384,.018,.837,.035)
    poly('Cobalto',[(.141,1.936,1.777),(.141,1.789,1.977),
                    (.141,1.789,2.824),(.141,1.936,2.97)],True)
    for j in range(14):
        box('Azul',.144,1.687+.029*sin(j*1.327),1.797+j*.089,.018,.059,.089)
    ring=[(.174,2.048+.337*sin(i*pi/8),5.995+.337*cos(i*pi/8)) for i in range(17)]
    for j,(a,b) in enumerate(zip(ring,ring[1:])):
        rod('Marfim' if j%4<2 else 'Vaso',a,b,.085)
    for z in (1.67,3.13,5.591,6.425):
        box('Areia',.089,3.633,z,.129,.373,.199)
    finish('Marinha')
