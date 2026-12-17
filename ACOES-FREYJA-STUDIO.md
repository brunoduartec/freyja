# Ações para o Freyja Studio

Proposta de autoria para os 30 moradores · 16/12/2026

Para começar com os clipes disponíveis, priorizar **conversa e rega**. O primeiro teste de entrega completa será o pescado. O jogador pode seguir André até o galpão, ver Rosa recolher o peixe e encontrá-la depois na venda. Esse percurso testa seis ações que também servem para pão, ovos, mantimentos e encomendas.

Já existem [três definições no Studio](Freyja/Assets/_Project/Studio/Actions/Definitions). Reutilizar **Pescar** com Vítor e André na margem, **Sentar no banco** nas pausas e **Buscar Água** nas idas ao poço. Conferir a compatibilidade dos pontos antes de ligar cada ação à rotina. Caminhar e voltar para casa já são deslocamentos do jogo.

[Fila de produção dos 12 props prioritários](docs/freyja-studio/props-para-acoes.md) · Reaproveitamento, recorte, geração e teste de entrega.

## Auditoria dos clipes disponíveis · 16/12/2026

Estas medições atualizam as hipóteses de mão e movimento da matriz. Os números correspondem às ações do guia.

### Começar por aqui

- **18 • Conversar em pé** — Montar Idle_Talking_Loop com pausas em Idle_Loop. Alternar fala e escuta. HumanF@Talk01 e HumanM@Talk01 dão variação sem exigir objetos.
- **18 • Conversar sentado** — Usar Sitting_Enter, Sitting_Talking_Loop, Sitting_Idle_Loop e Sitting_Exit. Reaproveitar os bancos e testar os dois assentos.
- **22 • Regar a horta** — Farm_Watering dura 3,8 s. A mão direita avança. O Regador já está preparado. Ajustar a alça e apontar o bico para o canteiro de Mauro.
- **Já publicadas** — Pescar, sentar no banco e buscar água. Para dois pescadores simultâneos, ainda faltam as duas posições de pesca na margem.

### Testar com os props atuais

- **03 • Caminhar com carga** — Walk_Carry_Loop dura 2 s. Os punhos ficam a 39–40 cm entre si. Testar Caixa_Mudas, com 36,3 cm de largura. Conferir a outra mão nas curvas. O clipe cobre a caminhada, sem levantar ou baixar a caixa.
- **02 • Pegar uma peça leve** — PickUp_Table dura 0,83 s. A mão esquerda alcança a mesa. Testar com Muda e calibrar a altura. A caixa de duas alças exige outra pega.
- **01 e 06 • Triagem e balcão** — Testar PickUp_Table com Maco e Interact com a esquerda para indicar a mercadoria. Verificar a escala do maço. Faltam a soltura e a troca entre balcão e cliente.
- **17 • Afixar aviso** — Interact pode servir para encostar no mural. Falta preparar a folha e fixá-la no quadro no instante de contato.

### Revisar antes de usar

- **22 • Plantar** — Farm_PlantSeed dura 2,77 s. Na prévia de Ivo, o tornozelo mais baixo sobe de 12 para 57 cm. Conferir o apoio no chão antes de encaixar a Muda.
- **23 e 14 • Colher e recolher ovos** — Farm_Harvest dura 2,5 s. O tornozelo mais baixo chega a 41 cm. Testar a altura do canteiro e do ninho. Falta o gesto de soltar no cesto.
- **10, 11 e 25 • Reparar** — Fixing_Kneeling dura 5,2 s. O tornozelo mais baixo chega a 58 cm. Revisar a altura do corpo antes de usar em motor, cisterna ou mureta.
- **27 • Comer à mesa** — Consume usa a esquerda em pé. Não cobre o gesto sentado de levar a colher do prato à boca. Aproveitar apenas a sequência de sentar por enquanto.

### Onde faltam movimentos

- **04, 05, 16 e 20 • Entrega e escrita** — Faltam baixar a carga e soltá-la com as duas mãos, escrever, desenhar e estudar à mesa. A postura sentada já existe.
- **07, 08, 09, 12 e 13 • Trabalho manual** — Não encontrei gestos específicos para remendar redes, amarrar barcos, limpar pescado, amassar pão ou servir porções.
- **15, 19, 21, 24 e 26 • Outras ações** — Faltam atendimento de enfermagem, ensino no quadro, organização de livros, costura e chute de bola. Conversa e alcance só cobrem partes dessas ações.
- **Como foi verificado** — Catálogo local com 217 clipes e 8 props. Amostras de 18 clipes no Unity com Ivo e conferência das prévias de movimento. Os encaixes e as novas ações ainda precisam de teste na ilha.

## 1 · Entregas e comércio

| Ação a criar | Gesto visível e objeto | Primeiros usos |
|---|---|---|
| 01 · Separar produtos | Retirar uma unidade por vez de uma caixa e formar lotes na bancada | Rosa, André, Duda, Dalva |
| 02 · Pegar um volume | Inclinar o tronco e levantar uma caixa ou cesta com as duas mãos | Rosa, Joana, Nuno, Mauro |
| 03 · Transportar um volume | Sustentar a carga junto ao corpo durante a caminhada | Rosa, Caio, Clara, Joana |
| 04 · Depositar um volume | Apoiar a carga na bancada, soltar e recuar as mãos | André, Rosa, Joana, Elisa |
| 05 · Conferir e anotar | Alternar o olhar entre mercadoria e caderno, escrever e conferir a lista | Artur, Lídia, Rita, Bento |
| 06 · Atender no balcão | Voltar-se para o cliente, indicar um produto e aproximá-lo da borda | Bento, Rita |

**Primeiro teste na ilha.** Às 14h, André deposita o lote no galpão e Rosa o recolhe. Às 15h30, Rosa parte para a venda. Usar a bancada como ponto de troca evita exigir que duas mãos se encontrem no mesmo quadro. Validar que a carga acompanha a caminhada, aparece uma única vez e sai das mãos quando a rotina é interrompida. A continuidade do objeto entre moradores precisa ser testada no jogo.

## 2 · Dar identidade aos 16 novos moradores

| Ação a criar | Gesto visível e objeto | Moradores |
|---|---|---|
| 07 · Remendar rede | Esticar a malha no colo, passar a agulha e puxar o fio | Rosa |
| 08 · Amarrar barco | Abaixar junto ao cabeço do cais, enrolar o cabo e testar a tensão | Caio, Artur |
| 09 · Limpar pescado | Segurar o peixe na tábua, limpar e transferir à caixa | André, Vítor |
| 10 · Trabalhar na bancada | Firmar a peça, ajustar e examinar o resultado. Variar motor e madeira | Raul, Nina |
| 11 · Inspecionar instalação | Examinar, ajustar e testar. Variar a altura para luminária, calha e cisterna | Marina, Osvaldo |
| 12 · Amassar pão | Pressionar a massa, dobrar e girar sobre a mesa | Joana |
| 13 · Preparar porções | Mexer a panela e servir em vasilhas ou potes | Clara, Elisa |
| 14 · Recolher ovos | Agachar, alcançar o ninho e acomodar cada ovo no cesto | Dalva |
| 15 · Fazer visita de enfermagem | Abrir a bolsa, separar material e fazer anotações junto à pessoa visitada | Inês |
| 16 · Desenhar de observação | Olhar os barcos, baixar os olhos e riscar o caderno | Bia |
| 17 · Afixar aviso | Alinhar a folha no quadro, prender os cantos e reler | Cecília |
| 18 · Conversar em pé | Alternar fala com gestos breves e escuta com acenos | Todos, começando por Cecília e Osvaldo |

## 3 · Escola, casas e encosta

| Ação a criar | Gesto visível e objeto | Moradores |
|---|---|---|
| 19 · Dar aula | Apontar para o quadro e voltar-se para os alunos | Sara, Luana |
| 20 · Estudar à mesa | Abrir o caderno, escrever e erguer o olhar para a professora | Bia, Duda, Tomás |
| 21 · Organizar livros e arquivos | Folhear, conferir a capa e guardar na estante | Teresa, Amélia, Luana |
| 22 · Cuidar da horta | Ajoelhar, abrir espaço na terra e acomodar a muda | Mauro, Joaquim |
| 23 · Colher verduras | Afastar folhas, colher e encher o cesto | Duda, Mauro |
| 24 · Costurar roupa | Alisar a peça sobre o colo e dar pontos curtos | Helena |
| 25 · Reparar mureta | Abaixar, assentar uma pedra e conferir o alinhamento | Ivo |
| 26 · Jogar bola | Dominar, mirar e chutar no largo | Tomás |
| 27 · Comer à mesa | Levar a comida à boca, pousar o talher e olhar para a companhia | Rosa e Caio, Raul e Nina |

## Props, animações e SmartObjects

**Primeira entrega sugerida — uma caixa de peixe, duas bancadas e dois moradores.** Começar com André e Rosa no galpão. Só depois de validar a troca, levar a mesma caixa até Bento na venda. O ensaio revela se o encaixe nas mãos continua correto ao sair da bancada, virar e caminhar.

### O que já existe

Na consulta à `Ilha_Principal` em Play Mode, havia quatro SmartObjects com seis posições habilitadas. Os 56 pontos de encontro das rotinas novas servem para deslocamento. Eles não reservam assentos, bancadas ou ferramentas.

| SmartObject observado | Posições e capacidade | Decisão proposta |
|---|---|---|
| `npc_world_bench_east` e `npc_world_bench_west` | Dois lugares por banco, `sit` | Manter. Reaproveitar a sequência de sentar para leitura, desenho e conversa, recalibrando assento e pés. |
| `water_source_square` | Uma posição, `collect_water` | Manter a coleta com balde na esquerda. Dar a Osvaldo uma posição de manutenção própria se houver espaço lateral. |
| `pier_fishing` | Uma posição, `fish` | Manter. Criar duas posições na margem oeste para Vítor e André. A receita publicada de pesca usa `in_place`, com vara na direita. Para reservar as posições, publicar e testar a variante `at_slot` com `fish`. |

Os nomes de clipes abaixo foram encontrados no Unity. São candidatos para testar no Studio. Apenas pescar, sentar e buscar água já têm definições publicadas identificadas. **Novo** indica um movimento a produzir ou localizar. As mãos são propostas para a primeira prova, exceto vara e balde, que seguem as definições existentes. D e E são a direita e a esquerda do personagem.

### Matriz de produção das 27 ações

| Nº | Prop móvel, mão e ponto de pega | Animação e momento de encaixe | SmartObject e posição de uso propostos |
|---|---|---|---|
| 01 | Peixe, pão, ovo ou hortaliça na E para PickUp_Table. D estabiliza o recipiente. | Testar `PickUp_Table`. Prender ao fechar a mão, soltar quando a unidade tocar o destino. | Mesa de triagem, com entrada e saída distintas na superfície. |
| 02 | Caixa ou cesta rígida pela alça D. E encontra a alça oposta. | Novo levantamento bilateral. Prender quando as duas palmas tocarem as pegas, antes de erguer. | Bancada de origem, posição frontal livre para recuar. |
| 03 | Mesma caixa da ação 02, mesma orientação e altura. Para cesto de uma alça, D no arco. | Testar `Walk_Carry_Loop` com partida, curva e parada. Manter a carga até 04. Criar variante com uma mão para cesto. | Sem posição reservada no caminho. Liberar a origem após recuar e reservar a entrega antes de entrar. |
| 04 | Caixa ou cesta ainda nas mãos. | Novo gesto de baixar. Soltar no contato da base com o tampo, antes de abrir os dedos. | Bancada de destino, com marca para pousar o volume. |
| 05 | Lápis na D perto da ponta. Caderno na E pela lombada ou apoiado no tampo. | Novo ciclo de escrita. Encostar a ponta no papel, levantar para conferir, guardar ao fechar. | Mesa de registro do cais, venda e mesa de pedidos em B2. |
| 06 | Produto apoiado no balcão. E livre para Interact. | Testar `Interact` e `Talk01`. Soltar na borda do balcão. | Balcão da venda, atendente por dentro e cliente por fora. |
| 07 | Agulha de rede na D pelo corpo. E mantém a malha esticada. | Novo ciclo de remendo. Prender a agulha ao pegá-la, manter durante os pontos e guardar ao levantar. | Suporte de rede com assento e rede fixa à altura do colo. |
| 08 | Ponta do cabo na D e folga guiada pela E. | Novo gesto de puxar e enrolar. Alternar mãos só no contato, liberar com a volta assentada. | Cabeço de amarração do cais, com trecho de cabo preso ao barco. |
| 09 | Utensílio de limpeza na D pelo cabo. E firma o peixe sobre a tábua. | Novo ciclo curto de preparo. Guardar o utensílio antes de pegar o peixe. | Tábua do galpão, separada da área de entrega. |
| 10 | Chave de oficina ou lixa na D. E apoia a peça. | Testar `Fixing_Kneeling` para motor baixo. Novo ciclo em pé para bancada de madeira. | Cavalete do motor e bancada da oficina, uma posição por peça. |
| 11 | Ferramenta de ajuste na D, estojo apoiado. E estabiliza a tampa. | Testar `Fixing_Kneeling` para cisterna. Novo alcance alto para luzes e calhas. | Posição de inspeção junto a cada instalação, fora da passagem. |
| 12 | Mãos livres sobre massa apoiada. | Novo ciclo bilateral de pressionar e dobrar. A massa permanece sobre a mesa. | Masseira em L1, posição frontal. |
| 13 | Concha na D pelo cabo. E segura a vasilha ou a mantém apoiada. | Novo gesto de mexer, erguer e servir. Soltar a concha de volta na panela. | Fogão e bancada de porções em B3 e A1. |
| 14 | Ovo na D pelo centro, cesto apoiado ou na E pela alça. | Testar `Farm_Harvest` para alcançar o ninho. Soltar dentro do cesto. | Ninho em A4, com espaço para agachar. |
| 15 | Maleta pela alça D na chegada. Após pousar, gaze na D e bloco apoiado. | Testar `Interact` para abrir e 05 para registrar. Separar transporte e atendimento. | Mesa de apoio na casa visitada e cadeira independente para o morador. |
| 16 | Caderno na E pela borda inferior, lápis na D. | Novo ciclo de desenhar, olhar a enseada e retomar o traço. | Assento orientado para os barcos na margem, adaptado à altura de Bia. |
| 17 | Folha pela borda na D. E alisa e fixa com Interact. | Testar `Interact`. Trocar a folha móvel pela afixada ao encostar no quadro. | Mural do largo com superfície livre para o aviso. |
| 18 | Mãos livres. | Testar `Idle_Talking_Loop`, `Talk01` e `Sitting_Talking_Loop` com pausas de escuta. | Duas posições frente a frente para encontros marcados. Conversas ocasionais podem ocorrer no local. |
| 19 | Giz na D pela extremidade, livro apoiado. | Novo gesto de escrever no quadro, virar e apontar. | Quadro do salão, posição da professora sem bloquear as carteiras. |
| 20 | Lápis na D, caderno aberto na carteira sob a E. | Testar `Sitting_Enter`, novo ciclo de escrita e `Sitting_Exit`. Guardar o lápis antes de levantar. | Uma posição por carteira, com cadeira e tampo alinhados. |
| 21 | Livro, pasta ou fotografia na D pela lateral. E apoia a base. | Testar `PickUp_Table` para retirar. Novo gesto para devolver na altura da prateleira. | Estante e arquivo do salão com posições por trecho acessível. |
| 22 | Muda na D pelo torrão. Regador pela alça em etapa separada, conforme a mão do clipe. | Testar `Farm_PlantSeed` e `Farm_Watering`. Soltar a muda ao tocar a terra. | Canteiro com acesso lateral e marca de plantio. |
| 23 | Hortaliça na D pela base, cesto no chão. | Testar `Farm_Harvest`. Trocar a planta do canteiro pela peça na mão e soltar no cesto. | Mesmo canteiro de 22, compartilhando a reserva da faixa de terra. |
| 24 | Agulha na D, tecido sobre o colo guiado pela E. | Novo ciclo de costura sentado. A agulha fica na mão entre pontos. | Cadeira de Helena junto à cesta, com apoio para a roupa. |
| 25 | Pedra entre as duas mãos na colocação. Depois, colher de pedreiro na D pelo cabo. | Testar `Fixing_Kneeling` para o acabamento. Separar o gesto de assentar a pedra. | Trecho de mureta ou degrau com aproximação lateral. |
| 26 | Bola no chão, sem encaixe na mão. | Novo chute. A bola parte no quadro de contato com o pé e precisa voltar à área de jogo. | Área livre no largo, uma bola por brincadeira. |
| 27 | Colher na D pelo cabo, prato apoiado. E ao lado do prato. | Novo ciclo sentado de colher e comer. Pousar o talher antes de levantar. | Mesa de refeição com uma posição por cadeira e marca para o prato. |

### Inventário para reaproveitar antes de modelar

Os códigos abaixo identificam modelos em [PropsInventario199](Freyja/Assets/_Project/Art/PropsInventario199/Models). Conferir se as peças móveis podem ser separadas da decoração, se têm verso e se o tamanho serve à mão. Um cesto cheio no cenário pode exigir versões vazia, parcial e cheia.

| Grupo | Modelos disponíveis para avaliar | Peças a localizar, separar ou produzir |
|---|---|---|
| Entrega e venda | INT-020 cesto de pão, 060 balança, 061 triagem, 064 balcão, 106 cesto, 111–113 caixas, 114 estrado, 123 cesto de ovos | Caixa de peixe com duas pegas, peixe avulso, pão, ovo, embrulho, caixa vazia e cargas removíveis. |
| Cais e oficina | INT-066 cavalete, 070 motor, 071 painel, 075 ferragens, 076–078 caixas de reparo, 110 suporte de rede | Rede de remendo, agulha de rede, trecho de cabo, tábua, utensílio de limpeza, chave, lixa e peça de madeira. |
| Cozinha e refeição | INT-009 bancada, 013 masseira, 019 utensílios, 043 mesa, 044 cadeira | Massa, panela, concha, prato, colher, pote, vasilha e bolsa de entrega. |
| Papelaria e escola | INT-046 fotos, 055 papéis, 058 mesa, 059 arquivo, 062 mural, 072 quadro de escalas, 091 carteira, 104 estante, 117 cadernos | Caderno aberto e fechado, lápis, giz, quadro escolar, livro, pasta, fotografia solta, aviso solto e afixado. |
| Casas e cuidados | INT-079 cesta de costura, 080 maleta, 085 roupas, 087 bancada de frascos | Maleta aberta e fechada, gaze, agulha de costura, tecido de colo e ninho. |
| Horta, caminhos e largo | [Kit da horta](Freyja/Assets/_Project/Art/Props/Gameplay/Horta) com canteiro, muda, hortaliça, maço, cesto e regador | Pedra solta, colher de pedreiro e bola. |

### Ordem de configuração dos SmartObjects

1. **Galpão e venda.** Começar com `galpao_triagem`, `galpao_entrega` e `venda_balcao`. No galpão, separar preparo e retirada. Na venda, prever dois postos internos para Bento e Rita e um externo para o cliente. O local onde a caixa pousa é uma marca do cenário, não uma posição de NPC.
2. **Cais e margem.** Configurar pesca para dois, amarração, suporte de rede, mesa de registro e assento de desenho. Orientar os pescadores para a água e conferir o arco das varas.
3. **Oficina, casas e largo.** Configurar os pontos das ações 10–15, 17, 24, 25 e 27. Para 18, usar pares de posições somente nos encontros marcados. Para 26, afastar a bola da rota de pedestres.
4. **Salão e horta.** Configurar quadro, carteiras, estante, arquivo e canteiros. Plantar e colher na mesma faixa usam o mesmo lugar físico. Criar uma posição por pessoa que realmente caiba no espaço.

Para cada instância, definir `objectId` único e `regionId`. Em cada posição, preencher `slotId`, `activityIds`, `approach` e `pose`. A aproximação precisa ser navegável e a pose deve alinhar pés e direção do corpo com o móvel. Ligar a capacidade da receita ao lugar correto. Testar reserva simultânea, aproximação, ocupação, saída e liberação por cancelamento. Se a casa não for acessível, manter a espera externa até existir uma posição interna válida.

### Como calibrar e aprovar cada combinação

- **No Studio**, registrar clipe, trecho, personagem de referência, mão, pivô na pega, posição, rotação e escala locais. Marcar o tempo de prender, trocar de mão e soltar no quadro de contato. Medir esses valores no preview de cada combinação.
- **Com duas mãos**, prender uma única instância na mão principal e conferir se a outra acompanha a segunda pega. Se houver deslizamento, ajustar clipe ou largura do prop e avaliar correção da mão auxiliar. Para escrita, começar com caderno apoiado e só depois combinar dois props móveis.
- **No mundo**, conferir se o objeto sobre a mesa some quando aparece na mão e reaparece no destino. A troca entre NPCs, a persistência na caminhada e o estado de carga exigem testes próprios. Prender e soltar o prop de uma ação, por si só, não transfere o item entre moradores.
- **Na câmera do jogo**, comparar adulto alto, adulto baixo e criança nas ações aplicáveis. Conferir dedos, punhos, cotovelos, pés e colisão com roupa e móveis no início, no meio e no fim. Cancelar durante a pega, o transporte e a entrega. Nenhum objeto pode ficar flutuando, duplicado ou preso à mão.

## Critérios para publicar

- Conferir na câmera de jogo se o gesto e o objeto distinguem a atividade à distância.
- Testar entrada, repetição e saída, inclusive ao interromper a ação para conversar ou trocar de horário.
- Verificar a altura das mãos e dos apoios em adultos e crianças. Reservar posições distintas em encontros.
- Para ações com parceiro, prever uma espera curta e uma saída se a outra pessoa faltar. Testar transporte, troca de objetos e bola separadamente, pois dependem de comportamento além do clipe.

Base da proposta em [GDD.md](GDD.md), [rotinas da ilha](Freyja/Assets/_Project/NpcScheduling/Data/npcs/world_integration) e [receitas de execução](Freyja/Assets/_Project/NpcScheduling/Data/execution/recipes.json).
