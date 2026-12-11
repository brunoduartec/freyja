# Dados das plantas baixas do Freyja.
# Coordenadas em metros. x = largura (esquerda -> direita), y = profundidade (frente -> fundos).
# A fachada principal fica em y = 0 e aparece embaixo no desenho.
# Paredes no eixo do grid de painéis (1,80 m, meio painel 0,90 m), como no kit da spec 148.

def F(nome, x, y, w, h, tipo='m'):
    """Móvel: tipo m = móvel, e = fogão/forno, p = objeto de missão ou pista, a = água."""
    return {'nome': nome, 'x': x, 'y': y, 'w': w, 'h': h, 'tipo': tipo}

def S(nome, x0, y0, x1, y1, tipo='sala'):
    """Cômodo. tipo sala = com paredes; zona = só demarcada; fechado = porta fechada, sem interior;
    vao = vão de escada no piso de cima; externo = varanda, alpendre, cercado (guarda-corpo tracejado)."""
    return {'nome': nome, 'r': [x0, y0, x1, y1], 'tipo': tipo}

def P(x, y, o, w=0.98, obs='', abre=None):
    """Porta: centro (x, y) sobre a parede, o = h (parede horizontal) ou v (vertical), w = vão."""
    d = {'x': x, 'y': y, 'o': o, 'w': w, 'obs': obs}
    if abre:
        d['abre'] = abre   # +1 ou -1: lado para onde a folha abre (eixo y em portas h, eixo x em portas v)
    return d

def J(x, y, o, w=0.9):
    return {'x': x, 'y': y, 'o': o, 'w': w}

def E(x0, y0, x1, y1, sentido, nome='sobe'):
    """Escada: retângulo e sentido de subida (+x, -x, +y, -y)."""
    return {'r': [x0, y0, x1, y1], 's': sentido, 'nome': nome}


# ---------- modelos de casa ----------

def casa_familia_terreo(porta_x=2.7, extra_salas=(), portas=(), janelas=None, moveis=(), sem_lavabo=False):
    salas = [S('Lavabo', 4.5, 5.4, 5.4, 7.2, 'fechado')] if not sem_lavabo else []
    salas += list(extra_salas)
    ps = [P(porta_x, 0, 'h')] + ([P(4.95, 5.4, 'h', 0.8)] if not sem_lavabo else []) + list(portas)
    js = janelas if janelas is not None else [J(0.9, 0, 'h'), J(4.5, 0, 'h'), J(0, 2.7, 'v'), J(5.4, 2.7, 'v'), J(0, 4.5, 'v')]
    return {'nome': 'Térreo', 'salas': salas, 'portas': ps, 'janelas': js,
            'escadas': [E(0.9, 6.3, 4.5, 7.2, '+x')], 'moveis': list(moveis)}

def casa_familia_superior_2(frente, meio, moveis=(), janelas=None):
    salas = [S(frente, 0, 0, 5.4, 3.6), S(meio, 0, 3.6, 4.5, 6.3), S('Armário', 0, 6.3, 0.9, 7.2),
             S('Circulação', 4.5, 3.6, 5.4, 7.2, 'zona'), S('Vão da escada', 0.9, 6.3, 4.5, 7.2, 'vao')]
    ps = [P(4.95, 3.6, 'h', 0.8), P(4.5, 4.95, 'v', 0.8), P(0.45, 6.3, 'h', 0.7)]
    js = janelas if janelas is not None else [J(0.9, 0, 'h'), J(4.5, 0, 'h'), J(0, 1.8, 'v'), J(5.4, 1.8, 'v'), J(0, 4.95, 'v')]
    return {'nome': 'Piso superior', 'salas': salas, 'portas': ps, 'janelas': js, 'escadas': [], 'moveis': list(moveis)}

def casa_familia_superior_3(fe, fd, fundo, moveis=()):
    salas = [S(fe, 0, 0, 2.7, 3.6), S(fd, 2.7, 0, 5.4, 3.6), S(fundo, 0, 4.5, 4.5, 6.3),
             S('Armário', 0, 6.3, 0.9, 7.2), S('Circulação', 0, 3.6, 5.4, 4.5, 'zona'),
             S('', 4.5, 4.5, 5.4, 7.2, 'zona'), S('Vão da escada', 0.9, 6.3, 4.5, 7.2, 'vao')]
    ps = [P(1.35, 3.6, 'h', 0.8), P(4.05, 3.6, 'h', 0.8), P(2.25, 4.5, 'h', 0.8), P(0.45, 6.3, 'h', 0.7)]
    js = [J(0.9, 0, 'h'), J(4.5, 0, 'h'), J(0, 1.8, 'v'), J(5.4, 1.8, 'v'), J(0, 5.4, 'v')]
    return {'nome': 'Piso superior', 'salas': salas, 'portas': ps, 'janelas': js, 'escadas': [], 'moveis': list(moveis)}

def casa_dupla_terreo(moveis=(), portas=(), janelas=None, extra_salas=()):
    js = janelas if janelas is not None else [J(0.9, 0, 'h'), J(4.5, 0, 'h'), J(0, 2.7, 'v'), J(5.4, 1.8, 'v')]
    return {'nome': 'Térreo', 'salas': [S('Lavabo', 4.5, 3.6, 5.4, 5.4, 'fechado')] + list(extra_salas),
            'portas': [P(2.7, 0, 'h'), P(4.95, 3.6, 'h', 0.8)] + list(portas), 'janelas': js,
            'escadas': [E(0.9, 4.5, 4.5, 5.4, '+x')], 'moveis': list(moveis)}

def casa_dupla_superior(esq, dir_, moveis=(), janelas=None, portas=(), extra_salas=()):
    salas = [S(esq, 0, 0, 2.7, 4.5), S(dir_, 2.7, 0, 5.4, 3.6), S('Armário', 0, 4.5, 0.9, 5.4),
             S('Circulação', 2.7, 3.6, 5.4, 4.5, 'zona'), S('', 4.5, 4.5, 5.4, 5.4, 'zona'),
             S('Vão da escada', 0.9, 4.5, 4.5, 5.4, 'vao')] + list(extra_salas)
    js = janelas if janelas is not None else [J(0.9, 0, 'h'), J(4.5, 0, 'h'), J(0, 2.7, 'v'), J(5.4, 1.8, 'v')]
    return {'nome': 'Piso superior', 'salas': salas,
            'portas': [P(2.7, 4.05, 'v', 0.8), P(4.05, 3.6, 'h', 0.8), P(0.45, 4.5, 'h', 0.7)] + list(portas),
            'janelas': js, 'escadas': [], 'moveis': list(moveis)}

# ---------- casas ----------

CASAS = []

CASAS.append({'id': 'casa-marcal-artur', 'nome': 'Casa Marçal (Artur)', 'quem': 'Artur, Rosa e Caio', 'base': [5.4, 7.2],
  'pisos': [
    casa_familia_terreo(extra_salas=[S('Sala-cozinha', 0, 0, 4.5, 5.4, 'zona')], moveis=[
      F('cabide', 1.85, 0.1, 0.3, 0.3), F('botas', 3.3, 0.1, 0.35, 0.3),
      F('cadeira', 0.3, 0.45, 0.5, 0.5), F('cesto de redes', 0.15, 1.05, 0.75, 0.6),
      F('relógio', 0.0, 3.9, 0.12, 0.6, 'p'), F('tábua de marés', 0.0, 4.6, 0.12, 0.7, 'p'),
      F('mesa 4', 1.8, 3.3, 1.2, 0.9), F('banco', 1.8, 2.95, 1.2, 0.3), F('banco', 1.8, 4.25, 1.2, 0.3),
      F('pia', 4.8, 2.3, 0.6, 1.2, 'a'), F('fogão a lenha', 4.5, 3.6, 0.9, 0.9, 'e'), F('louça', 4.85, 4.55, 0.55, 0.8)]),
    casa_familia_superior_2('Quarto do casal', 'Quarto de Caio', moveis=[
      F('cama de casal', 1.9, 1.6, 1.6, 2.0), F('baú', 2.2, 0.95, 1.0, 0.5), F('cômoda', 0.0, 2.3, 0.5, 1.0),
      F('cadeira (vê o cais)', 4.2, 0.2, 0.6, 0.6), F('cabeceira + caderninho', 3.55, 3.1, 0.5, 0.5, 'p'),
      F('cama', 0.05, 3.75, 0.9, 1.9), F('caixote', 3.3, 3.75, 0.9, 0.6), F('tábua de nós', 1.6, 6.15, 1.4, 0.12),
      F('cordas', 4.25, 5.5, 0.22, 0.7)])]})

CASAS.append({'id': 'casa-marcal-raul', 'nome': 'Casa Marçal (Raul)', 'quem': 'Raul e Nina', 'base': [5.4, 5.4],
  'pisos': [
    casa_dupla_terreo(moveis=[
      F('estante', 0.0, 0.6, 0.4, 1.2), F('mesa + motor', 1.8, 2.0, 1.0, 0.8), F('cad.', 1.35, 2.2, 0.4, 0.4),
      F('cad.', 2.85, 2.2, 0.4, 0.4), F('pia', 4.8, 1.0, 0.6, 1.1, 'a'), F('fogão', 4.5, 2.4, 0.9, 0.7, 'e')],
      extra_salas=[S('Sala-cozinha', 0, 0, 4.5, 4.5, 'zona')]),
    casa_dupla_superior('Quarto de Raul', 'Quarto de Nina',
      janelas=[J(0.9, 0, 'h'), J(0, 2.7, 'v'), J(5.4, 1.8, 'v')],
      portas=[P(4.5, 0, 'h', 0.9, 'para a varanda')],
      extra_salas=[S('Varanda', 0, -1.2, 5.4, 0, 'externo')],
      moveis=[F('cama', 0.1, 0.25, 0.9, 1.9), F('baú', 0.1, 2.4, 0.5, 0.9), F('macacão', 2.2, 0.15, 0.35, 0.35),
              F('cama', 4.4, 1.5, 0.9, 1.9), F('mesinha', 2.85, 0.15, 1.0, 0.5),
              F('caixa c/ cadeado', 2.85, 2.85, 0.7, 0.55, 'p'),
              F('cadeira', 0.5, -1.0, 0.5, 0.5), F('cadeira', 1.2, -1.0, 0.5, 0.5), F('varal', 2.4, -0.7, 1.4, 0.1)])]})

CASAS.append({'id': 'casa-pires', 'nome': 'Casa Pires', 'quem': 'Nuno, Lídia e Bia', 'base': [5.4, 7.2],
  'pisos': [
    casa_familia_terreo(extra_salas=[S('Sala de conferência', 0, 0, 4.5, 3.3, 'zona'), S('Cozinha', 0, 3.3, 4.5, 5.4, 'zona')], moveis=[
      F('mesa de conferência', 0.35, 0.5, 0.9, 2.0), F('balança', 1.5, 0.15, 0.5, 0.4),
      F('cestos por família', 3.4, 0.1, 1.9, 0.55), F('quadro de pedidos', 5.28, 1.0, 0.12, 1.0),
      F('pia', 4.8, 2.6, 0.6, 1.0, 'a'), F('fogão', 4.5, 3.75, 0.9, 0.7, 'e'), F('mesa 3', 1.8, 3.9, 1.1, 0.8)]),
    casa_familia_superior_2('Quarto do casal', 'Quarto de Bia', moveis=[
      F('cama de casal', 1.9, 1.5, 1.6, 2.0), F('guarda-roupa', 0.1, 3.0, 1.5, 0.55), F('cômoda', 3.6, 3.1, 0.9, 0.45),
      F('mural (3 vazios)', 1.2, 3.62, 2.0, 0.12, 'p'), F('mesa baixa', 0.1, 3.85, 0.9, 0.6),
      F('cama', 1.0, 5.35, 1.9, 0.9)])]})

CASAS.append({'id': 'casa-faria-teresa', 'nome': 'Casa Faria (Teresa)', 'quem': 'Teresa e Clara', 'base': [5.4, 7.2],
  'pisos': [
    casa_familia_terreo(porta_x=0.9,
      extra_salas=[S('Quarto de Teresa', 2.7, 0, 5.4, 3.6), S('Despensa', 4.5, 3.6, 5.4, 5.4, 'fechado'),
                   S('Cozinha de encomendas', 0, 0, 2.7, 5.4, 'zona')],
      portas=[P(2.7, 1.35, 'v', 0.8), P(4.5, 4.5, 'v', 0.7)],
      janelas=[J(2.7, 0, 'h'), J(4.5, 0, 'h'), J(0, 2.7, 'v'), J(5.4, 1.8, 'v'), J(0, 4.5, 'v')],
      moveis=[F('mesa das marmitas', 0.9, 1.4, 1.2, 1.0), F('fogão grande', 0.0, 3.6, 0.8, 1.3, 'e'),
              F('panelas', 2.25, 2.0, 0.4, 1.4), F('bancada de preparo', 1.8, 5.65, 2.4, 0.6, 'a'),
              F('cama', 4.4, 1.55, 0.9, 1.9), F('poltrona', 2.9, 2.6, 0.7, 0.7),
              F('estante de livros', 2.85, 0.1, 1.4, 0.4), F('xale', 3.8, 3.1, 0.5, 0.4)]),
    casa_familia_superior_2('Quarto de Clara', 'Sótão de livros', moveis=[
      F('cama', 0.1, 1.4, 0.9, 1.9), F('guarda-roupa', 2.0, 3.05, 1.5, 0.5), F('escrivaninha', 4.1, 0.1, 1.1, 0.5),
      F('caixas de livros', 0.2, 3.8, 1.2, 0.9), F('estante baixa', 1.4, 5.9, 2.0, 0.35)])]})

CASAS.append({'id': 'casa-faria-amelia', 'nome': 'Casa Faria (Amélia)', 'quem': 'Amélia, Sara e Tomás', 'base': [5.4, 7.2],
  'pisos': [
    casa_familia_terreo(extra_salas=[S('Sala', 0, 0, 4.5, 5.4, 'zona')], moveis=[
      F('cabideiro (chapéu à noite)', 1.8, 0.1, 0.35, 0.35, 'p'), F('quadro de chaves', 3.3, 0.0, 0.45, 0.12, 'p'),
      F('mesa de Sara', 0.1, 0.5, 0.6, 1.4), F('mapa da ilha', 0.0, 3.4, 0.12, 1.2),
      F('mesa da família', 1.5, 2.6, 1.4, 0.9), F('bola', 3.3, 1.5, 0.3, 0.3),
      F('pia', 4.8, 2.5, 0.6, 1.0, 'a'), F('fogão', 4.5, 3.6, 0.9, 0.7, 'e'), F('armário', 4.85, 4.4, 0.55, 0.9)]),
    casa_familia_superior_3('Quarto de Amélia', 'Quarto de Sara', 'Alcova de Tomás', moveis=[
      F('cama', 0.1, 0.2, 0.9, 1.9), F('cômoda', 1.6, 0.1, 0.9, 0.45), F('caixa de fotos', 1.95, 2.95, 0.6, 0.45, 'p'),
      F('cama', 4.4, 0.2, 0.9, 1.9), F('estante', 2.8, 0.1, 1.2, 0.4),
      F('cama baixa', 0.1, 4.65, 1.7, 0.8), F('caixa de tesouros', 3.4, 5.6, 0.7, 0.5)])]})

CASAS.append({'id': 'casa-neves', 'nome': 'Casa Neves', 'quem': 'Elisa, Mauro e Duda (e o quarto de Joaquim)', 'base': [5.4, 7.2],
  'pisos': [
    casa_familia_terreo(
      extra_salas=[S('Cozinha de conservas', 2.7, 0, 4.5, 5.4, 'zona'), S('Sala', 0, 0, 2.7, 4.5, 'zona')],
      portas=[P(0, 4.95, 'v', 0.9, 'para a horta')],
      janelas=[J(0.9, 0, 'h'), J(4.5, 0, 'h'), J(0, 2.7, 'v'), J(5.4, 2.7, 'v')],
      moveis=[F('prateleiras de potes', 0.05, 0.4, 0.4, 1.8), F('caixotes de legumes', 3.4, 0.1, 1.3, 0.5),
              F('bancada', 4.8, 1.0, 0.6, 1.4), F('pia', 4.8, 2.5, 0.6, 1.0, 'a'), F('fogão + tachos', 4.5, 3.6, 0.9, 0.8, 'e'),
              F('mesa 4', 1.4, 2.6, 1.2, 0.9), F('cadeira de Joaquim', 1.75, 3.6, 0.5, 0.5), F('rádio', 0.05, 2.0, 0.35, 0.5),
              F('botas e enxadas', 0.05, 5.5, 0.4, 0.9)]),
    casa_familia_superior_3('Quarto de Elisa', 'Quarto de Duda', 'Quarto de Mauro', moveis=[
      F('cama de casal', 0.6, 1.6, 1.4, 2.0), F('caixa de sementes', 0.1, 0.2, 0.6, 0.45, 'p'), F('chinelos', 2.1, 2.8, 0.4, 0.3),
      F('cama', 4.4, 0.2, 0.9, 1.9), F('livros', 2.8, 0.1, 1.0, 0.5), F('lata escondida', 4.6, 2.35, 0.4, 0.4, 'p'),
      F('cama', 0.1, 4.6, 1.9, 0.85), F('almanaque', 3.4, 5.7, 0.6, 0.45)])]})

CASAS.append({'id': 'casa-batista', 'nome': 'Casa Batista', 'quem': 'Ivo, Helena, Luana e o bebê', 'base': [5.4, 7.2],
  'pisos': [
    casa_familia_terreo(extra_salas=[S('Sala de costura', 0, 0, 4.5, 3.0, 'zona'), S('Cozinha', 0, 3.0, 4.5, 5.4, 'zona')], moveis=[
      F('ferramentas de Ivo', 3.3, 0.1, 0.7, 0.4), F('máquina de costura', 0.1, 0.4, 0.55, 1.0), F('manequim', 1.0, 0.4, 0.45, 0.45),
      F('cesto de tecidos', 0.1, 1.7, 0.6, 0.6), F('roupas p/ conserto', 4.65, 0.2, 0.7, 1.7, 'p'),
      F('pia', 4.8, 2.4, 0.6, 1.0, 'a'), F('fogão', 4.5, 3.6, 0.9, 0.7, 'e'), F('mesa 4', 1.6, 3.6, 1.2, 0.9)]),
    casa_familia_superior_2('Quarto do casal', 'Quarto de Luana', moveis=[
      F('cama de casal', 1.9, 1.55, 1.6, 2.0), F('berço', 0.25, 0.25, 1.2, 0.65, 'p'), F('mesinha de Helena', 3.55, 3.1, 0.5, 0.5, 'p'),
      F('guarda-roupa', 0.05, 1.9, 0.55, 1.5), F('estante', 0.05, 3.75, 0.4, 1.4), F('mesa', 3.0, 3.75, 1.0, 0.6),
      F('cama', 1.0, 5.35, 1.9, 0.9)])]})

CASAS.append({'id': 'casa-seixas', 'nome': 'Casa Seixas', 'quem': 'Dalva e Osvaldo (galinheiro no quintal)', 'base': [5.4, 5.4],
  'pisos': [
    casa_dupla_terreo(janelas=[J(0.9, 0, 'h'), J(4.5, 0, 'h'), J(0, 2.7, 'v'), J(5.4, 0.9, 'v')],
      portas=[P(5.4, 2.7, 'v', 0.9, 'para o quintal')],
      extra_salas=[S('Sala', 0, 0, 2.7, 4.5, 'zona'), S('Cozinha', 2.7, 0, 4.5, 4.5, 'zona')],
      moveis=[F('poltrona', 0.15, 0.25, 0.7, 0.7), F('poltrona', 1.0, 0.25, 0.7, 0.7), F('mapa das calhas', 0.0, 1.0, 0.12, 1.2, 'p'),
              F('peças de calha', 1.0, 3.7, 0.9, 0.5), F('mesa 2', 2.4, 1.8, 0.9, 0.8),
              F('pia', 4.8, 0.3, 0.6, 1.0, 'a'), F('cestos de ovos', 4.85, 3.25, 0.5, 0.35), F('fogão', 3.5, 3.8, 0.9, 0.65, 'e')]),
    casa_dupla_superior('Quarto de Dalva', 'Quarto de Osvaldo', moveis=[
      F('cama', 0.1, 0.2, 0.9, 1.9), F('baú', 1.6, 0.1, 0.9, 0.5),
      F('cama', 4.45, 1.5, 0.9, 1.9), F('prateleira', 2.8, 0.1, 1.2, 0.35), F('caderninho de barulhos', 2.85, 2.9, 0.6, 0.5, 'p')])]})

CASAS.append({'id': 'casa-nogueira', 'nome': 'Casa Nogueira', 'quem': 'Bento, Joana e Rita (padaria ao lado)', 'base': [5.4, 7.2],
  'pisos': [
    casa_familia_terreo(extra_salas=[S('Sala-cozinha', 0, 0, 4.5, 5.4, 'zona')], moveis=[
      F('aparador (contas da venda)', 0.05, 0.4, 0.45, 1.5), F('sofá', 0.1, 3.6, 0.8, 1.5), F('mesa 3', 1.7, 2.7, 1.2, 0.9),
      F('pia', 4.8, 2.5, 0.6, 1.0, 'a'), F('fogão', 4.5, 3.6, 0.9, 0.7, 'e'), F('cesto de pão', 4.85, 4.45, 0.5, 0.5)]),
    casa_familia_superior_2('Quarto do casal', 'Quarto de Rita', moveis=[
      F('cama de casal', 1.9, 1.55, 1.6, 2.0), F('guarda-roupa', 0.1, 3.0, 1.5, 0.55), F('despertador', 3.55, 3.1, 0.45, 0.45),
      F('cadernos de pedidos', 0.05, 3.75, 0.45, 1.0, 'p'), F('mesa', 3.0, 3.75, 1.0, 0.6), F('cama', 1.0, 5.35, 1.9, 0.9)])]})

CASAS.append({'id': 'casa-costa', 'nome': 'Casa Costa', 'quem': 'Inês e Marina', 'base': [5.4, 5.4],
  'pisos': [
    casa_dupla_terreo(extra_salas=[S('Sala', 0, 0, 4.5, 2.4, 'zona'), S('Cozinha', 0, 2.4, 4.5, 4.5, 'zona')], moveis=[
      F('armário de enfermagem', 0.0, 0.4, 0.5, 1.5, 'p'), F('bancada + frasco "Helena"', 0.95, 0.1, 1.15, 0.5, 'p'),
      F('bancada de lampiões', 4.85, 0.2, 0.55, 1.4, 'p'), F('mesa dobrável', 1.6, 2.6, 0.9, 0.7),
      F('pia', 4.85, 2.4, 0.55, 1.0, 'a'), F('fogão', 3.5, 3.8, 0.9, 0.65, 'e')]),
    casa_dupla_superior('Quarto do casal', 'Depósito', moveis=[
      F('cama de casal', 0.05, 1.5, 2.0, 1.4), F('cômoda', 0.1, 0.1, 1.0, 0.45), F('livros', 1.9, 3.5, 0.7, 0.4),
      F('caixas de curativos', 2.8, 0.1, 2.4, 0.5), F('peças elétricas', 4.85, 0.7, 0.5, 2.0)])]})

CASAS.append({'id': 'casa-gomes', 'nome': 'Casa Gomes', 'quem': 'Vítor e André', 'base': [5.4, 5.4],
  'pisos': [
    {'nome': 'Térreo (depósito de pesca)',
     'salas': [S('Depósito de pesca', 0, 0, 5.4, 5.4, 'zona'), S('Banheiro', 3.6, 3.6, 5.4, 5.4, 'fechado')],
     'portas': [P(2.7, 0, 'h', 0.98, 'porta baixa'), P(4.5, 3.6, 'h', 0.8)],
     'janelas': [J(0, 2.7, 'v'), J(4.5, 0, 'h')],
     'escadas': [E(5.4, 0, 6.3, 3.6, '-y', 'escada externa sobe')],
     'moveis': [F('remos', 0.05, 0.3, 0.3, 2.0), F('redes', 0.1, 3.8, 1.5, 1.4), F('boias', 1.9, 4.6, 1.0, 0.6),
                F('cesto de apetrechos', 3.6, 0.2, 0.6, 0.6), F('suporte de varas', 5.12, 0.5, 0.25, 2.2, 'p')]},
    {'nome': 'Piso superior',
     'salas': [S('Sala-cozinha', 0, 0, 5.4, 2.7), S('Quarto de Vítor', 0, 2.7, 2.7, 5.4), S('Quarto de André', 2.7, 2.7, 5.4, 5.4),
               S('Varanda', 0, -1.2, 6.3, 0, 'externo')],
     'portas': [P(2.7, 0, 'h'), P(2.0, 2.7, 'h', 0.8), P(3.4, 2.7, 'h', 0.8)],
     'janelas': [J(0.9, 0, 'h'), J(4.5, 0, 'h'), J(0, 4.05, 'v'), J(5.4, 4.05, 'v'), J(0, 1.35, 'v')],
     'escadas': [E(5.4, 0, 6.3, 3.6, '-y', 'chegada')],
     'moveis': [F('pia', 0.0, 0.4, 0.55, 0.9, 'a'), F('fogão', 0.0, 1.6, 0.7, 0.9, 'e'), F('mesa 2', 3.3, 1.3, 0.9, 0.8),
                F('prego vazio (chapéu)', 5.28, 0.3, 0.12, 0.4, 'p'), F('tábua de marés', 5.28, 1.0, 0.12, 0.9),
                F('cama', 0.1, 3.4, 0.9, 1.9), F('baú', 1.6, 4.8, 0.9, 0.5),
                F('cama', 4.45, 3.4, 0.9, 1.9), F('estojo de facas', 2.9, 4.85, 0.7, 0.4),
                F('banco', 0.5, -1.0, 1.2, 0.4), F('rede secando', 2.4, -0.7, 1.6, 0.1)]}]})

CASAS.append({'id': 'casa-moura', 'nome': 'Casa Moura', 'quem': 'Cecília', 'base': [5.4, 5.4],
  'pisos': [
    casa_dupla_terreo(extra_salas=[S('Escritório de avisos', 0, 0, 4.5, 2.4, 'zona'), S('Cozinha', 0, 2.4, 4.5, 4.5, 'zona')], moveis=[
      F('escrivaninha', 0.3, 0.1, 1.2, 0.6), F('quadro de escalas', 0.0, 0.9, 0.12, 1.3, 'p'), F('avisos', 3.4, 0.1, 0.9, 0.45),
      F('estante de atas', 4.95, 0.3, 0.45, 1.3), F('mesa', 1.6, 2.6, 0.8, 0.7),
      F('pia', 4.85, 2.4, 0.55, 1.0, 'a'), F('fogão', 3.5, 3.8, 0.9, 0.65, 'e')]),
    casa_dupla_superior('Quarto', 'Arquivo pessoal', moveis=[
      F('cama', 0.1, 0.2, 0.9, 1.9), F('poltrona', 1.7, 0.2, 0.7, 0.7), F('guarda-roupa', 1.2, 2.3, 0.5, 1.3),
      F('caixas de atas', 2.8, 0.1, 2.4, 0.5), F('caixas', 4.85, 0.7, 0.5, 1.8)])]})

# ---------- serviços ----------

SERVICOS = []

SERVICOS.append({'id': 'padaria', 'nome': 'Padaria dos Nogueira', 'quem': 'Joana e Rita', 'base': [5.4, 5.4],
  'pisos': [{'nome': 'Térreo', 'salas': [], 'portas': [P(2.7, 0, 'h')],
    'janelas': [J(0.9, 0, 'h'), J(4.5, 0, 'h'), J(0, 2.7, 'v')], 'escadas': [],
    'moveis': [F('cestos de entrega', 0.25, 0.15, 1.6, 0.6, 'p'), F('lousa da rota', 3.4, 0.0, 0.9, 0.12, 'p'),
               F('sacos de farinha', 0.1, 1.0, 0.6, 1.0), F('masseira', 1.3, 2.4, 2.2, 0.9),
               F('prateleira de fermentação', 0.0, 3.2, 0.5, 2.2), F('lenha', 1.0, 4.9, 1.6, 0.5),
               F('forno a lenha', 3.6, 3.6, 1.8, 1.8, 'e'), F('pá', 3.2, 4.85, 0.2, 0.5),
               F('grade de resfriamento', 4.9, 0.9, 0.5, 1.8)]}]})

SERVICOS.append({'id': 'venda', 'nome': 'Venda', 'quem': 'Bento, Rita e Lídia', 'base': [7.2, 5.4],
  'pisos': [{'nome': 'Térreo', 'salas': [S('Loja', 0, 0, 7.2, 3.6, 'zona'), S('Estoque', 0, 3.6, 7.2, 5.4)],
    'portas': [P(2.7, 0, 'h'), P(6.3, 3.6, 'h', 0.9)],
    'janelas': [J(0.9, 0, 'h'), J(4.5, 0, 'h'), J(6.3, 0, 'h'), J(0, 2.7, 'v')], 'escadas': [],
    'moveis': [F('prateleiras', 0.05, 0.5, 0.4, 2.9), F('mesa de produtos', 1.2, 1.0, 1.2, 0.8), F('sacos de grão', 0.9, 2.8, 1.3, 0.6),
               F('balcão + livro de fiado', 3.5, 2.0, 2.8, 0.6, 'p'), F('prateleiras', 3.5, 3.15, 2.6, 0.4),
               F('barris', 6.6, 0.3, 0.55, 1.2), F('caixas do continente', 0.2, 3.8, 2.5, 1.3), F('estrados', 3.0, 4.4, 1.8, 0.9),
               F('querosene', 5.0, 4.75, 0.8, 0.5), F('banca externa', 4.2, -1.0, 2.4, 0.7)]}]})

SERVICOS.append({'id': 'salao-comunitario', 'nome': 'Salão comunitário', 'quem': 'Sara, Luana, Amélia, Teresa e Cecília', 'base': [10.8, 7.2],
  'pisos': [{'nome': 'Térreo',
    'salas': [S('Sala de aula', 0, 0, 4.5, 7.2), S('Hall', 4.5, 0, 6.3, 5.4, 'zona'), S('Banheiro', 4.5, 5.4, 6.3, 7.2, 'fechado'),
              S('Reuniões e livros', 6.3, 0, 10.8, 4.5), S('Arquivo de Amélia', 6.3, 4.5, 10.8, 7.2)],
    'portas': [P(5.4, 0, 'h', 1.6, 'porta dupla'), P(4.5, 1.6, 'v', 0.98, abre=-1), P(6.3, 1.6, 'v', 0.98, abre=1), P(5.4, 5.4, 'h', 0.8),
               P(9.45, 4.5, 'h', 0.9, 'trancada')],
    'janelas': [J(0.9, 0, 'h'), J(2.7, 0, 'h'), J(8.1, 0, 'h'), J(9.9, 0, 'h'), J(0, 2.7, 'v'), J(0, 4.5, 'v'),
                J(10.8, 2.7, 'v'), J(10.8, 6.3, 'v')],
    'escadas': [],
    'moveis': [F('quadro-negro', 0.9, 7.05, 2.7, 0.15), F('mesa de Sara', 1.5, 5.5, 1.4, 0.7), F('globo', 3.0, 6.4, 0.4, 0.4),
               F('carteira', 0.7, 3.6, 0.9, 0.5), F('carteira', 2.5, 3.6, 0.9, 0.5), F('carteira', 0.7, 2.2, 0.9, 0.5), F('carteira', 2.5, 2.2, 0.9, 0.5),
               F('armário de Luana', 4.05, 3.4, 0.4, 1.6), F('mapa da ilha', 4.35, 5.4, 0.12, 1.3),
               F('mural de avisos', 4.55, 2.4, 0.12, 2.2, 'p'), F('cabides', 6.15, 2.5, 0.12, 1.6),
               F('banco', 7.1, 1.0, 2.8, 0.35), F('mesa comprida (12)', 7.1, 1.45, 2.8, 0.9), F('banco', 7.1, 2.45, 2.8, 0.35),
               F('fotografia de consulta', 10.65, 0.25, 0.15, 0.9, 'p'), F('estante da troca (vão)', 6.5, 4.0, 2.2, 0.45, 'p'),
               F('caderno de empréstimos', 9.9, 3.45, 0.8, 0.6, 'p'),
               F('armários de arquivo', 6.45, 6.65, 3.1, 0.5), F('caixas de fotos', 10.2, 4.75, 0.5, 1.1), F('mesa de consulta', 7.0, 5.0, 1.4, 0.8)]}]})

SERVICOS.append({'id': 'igreja', 'nome': 'Igreja', 'quem': 'Todos; o sino', 'base': [7.2, 12.6],
  'pisos': [{'nome': 'Térreo',
    'salas': [S('Nave', 0, 0, 7.2, 12.6), S('Presbitério', 0.9, 9.9, 6.3, 12.6, 'zona'), S('Torre do sino', 1.8, -3.6, 5.4, 0),
              S('Sacristia', 7.2, 9.0, 10.8, 11.7)],
    'portas': [P(3.6, -3.6, 'h', 1.6, 'entrada'), P(3.6, 0, 'h', 1.6), P(7.2, 10.35, 'v', 0.9)],
    'janelas': [J(0, 2.7, 'v'), J(0, 6.3, 'v'), J(0, 9.9, 'v'), J(7.2, 2.7, 'v'), J(7.2, 6.3, 'v'), J(10.8, 10.35, 'v')],
    'escadas': [],
    'moveis': [F('banco', 0.45, 1.5 + 1.2 * i, 2.4, 0.45) for i in range(6)] +
              [F('banco', 4.35, 1.5 + 1.2 * i, 2.4, 0.45) for i in range(6)] +
              [F('altar', 2.6, 10.8, 2.0, 0.9), F('castiçal', 2.1, 11.05, 0.3, 0.3), F('castiçal', 4.8, 11.05, 0.3, 0.3),
               F('armário', 7.35, 11.1, 1.8, 0.5), F('mesa', 8.0, 9.2, 1.0, 0.7), F('livro de batismos e óbitos', 9.8, 10.2, 0.85, 0.7, 'p'),
               F('corda do sino', 3.5, -1.9, 0.25, 0.25, 'p'), F('escada de mão', 4.6, -3.4, 0.5, 1.3)]}]})

SERVICOS.append({'id': 'oficina-nina', 'nome': 'Oficina da Nina', 'quem': 'Nina', 'base': [5.4, 5.4],
  'pisos': [{'nome': 'Térreo', 'salas': [S('Jirau a 2,1 m', 0, 3.9, 5.4, 5.4, 'vao')],
    'portas': [P(2.7, 0, 'h', 1.8, 'porta dupla')], 'janelas': [J(0, 2.7, 'v'), J(5.4, 2.7, 'v')], 'escadas': [],
    'moveis': [F('bancada + morsa', 0.0, 1.2, 0.8, 2.6), F('lanterna desmontada', 0.12, 1.4, 0.55, 0.5, 'p'),
               F('caixa de peças (falta 1)', 0.12, 3.05, 0.55, 0.55, 'p'), F('cavalete + porta', 2.0, 1.9, 1.8, 0.8),
               F('ripas', 5.05, 0.4, 0.3, 2.0), F('escada', 4.5, 3.3, 0.5, 0.5)]}]})

SERVICOS.append({'id': 'galpao-cais', 'nome': 'Galpão do cais', 'quem': 'Artur, Raul, André, Nuno e Caio', 'base': [9.0, 7.2],
  'pisos': [{'nome': 'Térreo',
    'salas': [S('Carga', 0, 0, 3.6, 3.0, 'zona'), S('Reparo', 0, 3.6, 3.6, 7.2, 'zona'), S('Faixa livre', 3.6, 0, 5.4, 7.2, 'zona'),
              S('Pescado', 5.4, 0, 9.0, 2.7, 'zona'), S('Registro', 5.4, 4.5, 9.0, 7.2, 'zona')],
    'portas': [P(4.5, 0, 'h', 1.8, 'rua'), P(4.5, 7.2, 'h', 1.8, 'píer')],
    'janelas': [J(0.9, 0, 'h'), J(8.1, 0, 'h'), J(0, 2.7, 'v'), J(0, 4.5, 'v'), J(9.0, 4.5, 'v')], 'escadas': [],
    'moveis': [F('caixas do continente', 0.2, 0.2, 1.8, 1.2), F('balança grande', 2.4, 0.4, 0.9, 0.9), F('lista de carga', 0.0, 1.6, 0.12, 1.0),
               F('bancada', 0.05, 4.9, 0.7, 2.0), F('motor no cavalete', 1.2, 4.5, 1.3, 0.9),
               F('estante de ferramentas', 0.9, 6.7, 1.6, 0.45), F('caixa de peças de Raul', 2.6, 6.55, 0.8, 0.55, 'p'),
               F('caixas c/ gelo', 5.6, 0.2, 1.0, 0.5), F('mesa de limpeza', 6.1, 0.9, 1.8, 0.8, 'a'), F('tanque', 8.3, 0.2, 0.6, 1.2, 'a'),
               F('suporte de redes', 8.45, 2.8, 0.5, 1.6),
               F('mesa de registro + caderno de chegadas', 5.9, 6.35, 1.9, 0.75, 'p'), F('banco alto', 6.6, 5.8, 0.4, 0.4),
               F('calendário', 8.0, 7.06, 0.8, 0.12)]}]})

# ---------- lugares menores ----------

MENORES = []

MENORES.append({'id': 'casinha-joaquim', 'nome': 'Casinha de Joaquim (ilhota)', 'quem': 'Joaquim', 'base': [3.6, 5.4],
  'pisos': [{'nome': 'Térreo', 'salas': [S('Alpendre', 0, -1.8, 3.6, 0, 'externo')],
    'portas': [P(0.9, 0, 'h')], 'janelas': [J(2.7, 0, 'h'), J(0, 2.7, 'v'), J(3.6, 2.7, 'v')], 'escadas': [],
    'moveis': [F('prateleira de mudas', 1.95, 0.1, 1.5, 0.4), F('mesa', 1.4, 2.2, 0.9, 0.7), F('lampião', 1.7, 2.4, 0.3, 0.3, 'p'),
               F('cadeira', 0.9, 2.3, 0.45, 0.45), F('banquinho', 2.45, 2.35, 0.35, 0.35),
               F('lembranças da bruxa', 3.15, 3.3, 0.4, 0.9, 'p'),
               F('cama', 0.05, 3.4, 0.9, 1.9), F('baú', 1.05, 4.85, 0.9, 0.5), F('fogareiro', 2.85, 4.7, 0.7, 0.65, 'e'),
               F('viveiro de mudas', 1.9, -1.6, 1.5, 1.2), F('banco', 0.2, -1.5, 1.0, 0.4)]}]})

MENORES.append({'id': 'bote-visitantes', 'nome': 'Bote dos visitantes', 'quem': 'Os três visitantes', 'base': [9.0, 3.0],
  'casco': [[0, 0.3], [6.4, 0], [9.0, 1.5], [6.4, 3.0], [0, 2.7]],
  'pisos': [{'nome': 'Convés e cabine (pé-direito 1,9 m)',
    'salas': [S('Popa', 0, 0.3, 3.0, 2.7, 'zona'), S('Cabine', 3.0, 0.4, 6.6, 2.6), S('Proa', 6.6, 0.5, 8.4, 2.5, 'zona')],
    'portas': [P(3.0, 1.5, 'v', 0.7)], 'janelas': [J(4.5, 0.4, 'h', 0.6), J(4.5, 2.6, 'h', 0.6), J(6.6, 1.5, 'v', 0.6)], 'escadas': [],
    'moveis': [F('motor', 0.05, 1.1, 0.4, 0.8, 'e'), F('leme', 1.8, 1.2, 0.5, 0.6), F('caixa térmica', 0.6, 0.55, 0.7, 0.5),
               F('fogareiro', 3.1, 0.5, 0.5, 0.45, 'e'), F('mesa + caderno', 3.3, 1.2, 0.8, 0.6, 'p'), F('mochilas', 3.1, 1.95, 0.7, 0.5),
               F('beliche (2 camas)', 4.6, 0.5, 1.9, 0.7), F('banco-cama', 4.6, 1.8, 1.9, 0.7),
               F('defensas', 7.0, 1.2, 0.9, 0.6)]}]})

MENORES.append({'id': 'ruina', 'nome': 'Ruína (entrada da mina)', 'quem': '', 'base': [7.2, 5.4], 'ruina': True,
  'muros': [[0, 0, 2.5, 0], [4.0, 0, 7.2, 0], [0, 0, 0, 5.4], [0, 5.4, 5.2, 5.4], [7.2, 0, 7.2, 3.0]],
  'pisos': [{'nome': 'Sem telhado; muros de 1 a 2 m', 'salas': [], 'portas': [], 'janelas': [], 'escadas': [],
    'moveis': [F('lareira caída', 0.1, 2.0, 0.6, 1.4), F('ferramentas de mineração', 2.5, 3.9, 1.3, 0.6),
               F('entulho', 4.6, 1.2, 1.2, 0.9), F('porta pregada da mina', 5.5, 4.75, 1.5, 0.55, 'p')]}]})

MENORES.append({'id': 'mina', 'nome': 'Mina (esquema; comprimento fora de escala)', 'quem': '', 'base': [30.6, 5.4], 'sem_paredes': True,
  'pisos': [{'nome': 'Da ruína à ilhota',
    'salas': [S('Túnel 1,8 m', 3.6, 1.8, 12.6, 3.6, 'tunel'), S('Sala do meio', 12.6, 0, 18.0, 5.4, 'tunel'),
              S('Túnel 1,8 m', 18.0, 1.8, 27.0, 3.6, 'tunel')],
    'portas': [], 'janelas': [],
    'escadas': [E(0, 1.8, 3.6, 3.6, '-x', 'descida da ruína'), E(27.0, 1.8, 30.6, 3.6, '+x', 'sobe à ilhota')],
    'moveis': [F('vagonete virado', 6.5, 1.95, 1.2, 0.8), F('poça', 9.4, 2.0, 1.4, 1.2, 'a'), F('poça', 21.5, 1.95, 1.6, 1.3, 'a'),
               F('placa antiga da mineração', 14.4, 4.95, 1.8, 0.3, 'p'), F('escoras', 15.0, 0.4, 1.0, 0.4),
               F('trilhos', 19.0, 2.55, 5.0, 0.1)]}]})

MENORES.append({'id': 'galinheiro', 'nome': 'Galinheiro (quintal dos Seixas)', 'quem': 'Dalva', 'base': [5.4, 6.3], 'sem_paredes': True,
  'pisos': [{'nome': 'Térreo', 'salas': [S('Cercado', 0, 0, 5.4, 3.6, 'externo'), S('Abrigo', 0, 3.6, 3.6, 6.3)],
    'portas': [P(2.7, 0, 'h', 1.0, 'portão'), P(1.8, 3.6, 'h', 0.8)], 'janelas': [J(0, 4.95, 'v', 0.6)], 'escadas': [],
    'moveis': [F('tramela quebrada', 1.95, -0.12, 0.35, 0.22, 'p'), F('comedouro', 0.6, 1.5, 0.8, 0.4), F('bebedouro', 3.8, 2.3, 0.5, 0.5, 'a'),
               F('poleiros', 0.2, 5.0, 2.0, 1.1), F('6 ninhos', 2.35, 5.75, 1.1, 0.45), F('cesto de ovos', 2.9, 3.9, 0.45, 0.45)]}]})

MENORES.append({'id': 'cisterna', 'nome': 'Cisterna', 'quem': 'Osvaldo', 'base': [6.3, 3.6], 'sem_paredes': True,
  'pisos': [{'nome': 'Térreo', 'salas': [S('Tanque de pedra', 0, 0, 3.6, 3.6, 'tanque'), S('Ferramentas', 4.5, 0, 6.3, 1.8)],
    'portas': [P(5.4, 1.8, 'h', 0.8)], 'janelas': [], 'escadas': [],
    'moveis': [F('tampa', 1.2, 1.2, 1.2, 1.2), F('calha entupida + ninho', 0.0, 3.95, 3.6, 0.22, 'p'),
               F('bomba manual', 3.75, 1.1, 0.5, 0.5, 'a'), F('escada de mão', 3.75, 2.0, 0.4, 1.4),
               F('peças', 4.6, 0.1, 1.6, 0.4)]}]})

MENORES.append({'id': 'mirante', 'nome': 'Mirante', 'quem': '', 'base': [3.6, 3.6], 'sem_paredes': True,
  'pisos': [{'nome': 'Plataforma de madeira', 'salas': [S('Plataforma', 0, 0, 3.6, 3.6, 'externo')],
    'portas': [P(1.8, 0, 'h', 1.0, 'acesso')], 'janelas': [], 'escadas': [],
    'moveis': [F('binóculo → ilhota', 1.5, 2.9, 0.6, 0.5, 'p'), F('banco', 0.25, 1.2, 0.4, 1.2), F('placa', 2.9, 1.2, 0.6, 0.15)]}]})

MENORES.append({'id': 'galpaozinho-horta', 'nome': 'Galpãozinho da horta', 'quem': 'Mauro', 'base': [2.7, 1.8],
  'pisos': [{'nome': 'Térreo', 'salas': [], 'portas': [P(1.35, 0, 'h', 0.9)], 'janelas': [], 'escadas': [],
    'moveis': [F('bandejas de mudas', 0.1, 0.2, 0.55, 1.0, 'p'), F('enxadas', 0.75, 1.35, 1.0, 0.35),
               F('regadores', 1.9, 1.3, 0.6, 0.4), F('prateleira', 2.25, 0.2, 0.4, 0.9)]}]})

MENORES.append({'id': 'esconderijo', 'nome': 'Esconderijo das crianças (mata leste)', 'quem': 'Duda, Tomás e Bia', 'base': [1.8, 1.8], 'sem_paredes': True,
  'pisos': [{'nome': 'Tábuas e lona', 'salas': [S('Lona', 0, 0, 1.8, 1.8, 'externo')], 'portas': [P(0.9, 0, 'h', 0.8, 'entrada')],
    'janelas': [], 'escadas': [],
    'moveis': [F('caixote de tesouros', 0.15, 1.05, 0.75, 0.55, 'p'), F('desenhos', 1.0, 1.62, 0.7, 0.12), F('lanterna', 1.3, 0.4, 0.3, 0.3)]}]})

TODAS = CASAS + SERVICOS + MENORES
