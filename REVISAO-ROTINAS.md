# Revisão das rotinas e dos gestos — 24/12/2026

Origem da [spec 245](specs/245-oficios-da-vila/spec.md). As quatro etapas foram feitas em 24/12 e aguardam o Unity: [prancha dos ofícios](output/Oficios245/Oficios-Prancha.jpg) e [tarefas](specs/245-oficios-da-vila/tasks.md). O texto abaixo é o diagnóstico de antes.

**O que ficou diferente da tabela:** Lídia pesa a carga na beira do cais, e não no galpão, que já tem Artur, Raul e André. André pesca com Vítor até 9h13. Duda e Mauro trabalham na roça nova do leste. Na M01, Mauro espera na horta de casa até receber o recado. Marina conserta o lampião num caixote, com a escada ao lado. Inês visita Helena e Clara.

**Como foi feito.** Leitura das 31 agendas e do código que toca as ações, posições medidas em Play Mode em 20/12, 62 capturas do mesmo dia e medição dos clipes no Blender, com os cortes que o código faz. **Limite:** sem Unity nesta sessão. As capturas são anteriores aos consertos de mãos de 22/12, e as medidas usam o boneco original dos clipes, não cada morador.

## Por que parecem andar em bando

![Quem está onde às 14h](output/Oficios245/Quem-Esta-Onde-14h.jpg)

Contei 29 moradores, sem Lara, Breno e Bento.

- **Três montinhos.** Das 11h às 17h, 18 ou 19 dos 29 estão no galpão do cais, no salão ou no largo. Até 7 ficam num raio de 6 m (8 no salão durante a aula).
- **Conversar virou turno.** Seis passam a tarde de pé, conversando com o mesmo gesto: Caio, Cecília, Clara, Inês, Joana e Raul. Às 17h são oito.
- **Todos trocam juntos.** As trocas caem em hora cheia. Às 11h, seis mudam ao mesmo tempo, três deles rumo ao largo.
- **O ofício quase não aparece.** O jogo abre às 8h. Dalva recolhe ovos até 8h15, Joana amassa pão até 9h e Inês cuida dos remédios até 9h.
- **Eles andam pouco.** São cerca de dez deslocamentos de mais de 8 m por dia. O bando é mais gente parada junto do que gente caminhando. Lara e Breno seguem Nilo de propósito (244).
- **Hipótese, a conferir no jogo:** quando um ponto falha, o morador volta para casa e tenta de novo, o que daria a impressão de perambular.

## Por que os gestos parecem malfeitos

**1. Toda troca de clipe é um corte seco**, inclusive a volta do laço, a entrada e a saída (`SetActionSegment`, em `NpcAnimatorBindings.cs`). [Vídeo: conversa hoje e com transição](output/Oficios245/Conversa-Hoje-e-Transicao.mp4).

| Ação | Salto da mão em um quadro |
|---|---|
| Jogar bola | 70 cm |
| Dar aula · enfermagem | 46 cm |
| Conversar | 45 cm, a cada 2,5–2,9 s |
| Trabalhos ajoelhados | 7 cm, com 49° no cotovelo |
| Separar, organizar, porções, anotar, atender | 4 cm |
| Regar, colher, sentar | sem salto |

**2. O morador é teleportado para o posto.** Se chega a até 1,35 m, pula direto para a posição (`Align`, em `NpcUnityActivityPorts.cs`).

**3. A postura é de luta.** Nos clipes em pé, os tornozelos ficam a 53 cm um do outro (35% da altura). Nos clipes Kevin Iglesias, que já temos, são 16% a 22%, sem salto no laço.

**4. Quem senta ou ajoelha vira estátua.** O corpo sentado se move no máximo 0,1 cm por quadro, e a mão fica presa a um ponto fixo.

**5. O gesto não é o do ofício.** Quase tudo em pé repete dois clipes, `Interact` e `PickUp_Table`. O pão usa o clipe de empurrar, com as mãos na altura do rosto. [Vídeo: hoje e um teste de gesto próprio](output/Oficios245/Amassar-Hoje-e-Teste.mp4), feito no Blender com boneco neutro.

**6. Falta o objeto certo, e nenhum trabalho tem efeito.** Não há partícula em nenhuma tarefa.

## Morador por morador

| Morador | Hoje, das 8h às 18h | Problema visto | Proposta: um ofício, um posto |
|---|---|---|---|
| **Artur** | registro; corda às 14h | anota de braços caídos, sem lápis; amarra um bloco, sem corda | caderno do cais, com lápis, o dia todo |
| **Nuno** | carga; lista às 14h | separa carga com um maço de verdura na mão | leva caixas do estrado ao galpão · poeira ao pousar |
| **Lídia** | lista; inspeção às 13h | gesto genérico | pesa a carga na balança e anota |
| **Raul** | motor; conversa às 12h | sem ferramenta | motor na bancada, com chave · faísca e fumaça curta |
| **André** | pesca; peixe às 10h | pesca bem; limpa sem faca | limpa peixe na mesa, com faca · escamas e água |
| **Vítor** | pesca; separa às 11h | pesca bem; separa peixe com verdura na mão | pesca no píer o dia todo · boia e respingo |
| **Rosa** | rede; triagem às 14h | remenda de braços esticados, sem agulha | remenda no varal da praia, com agulha |
| **Caio** | corda; conversa às 9h | passa 9 h conversando | entregador: caixa do cais à venda, ida e volta |
| **Bento** | balcão, por um roteiro próprio | não medido nesta revisão | balcão da venda |
| **Rita** | pedidos; atende às 13h | gesto genérico | anota pedidos ao lado do pai |
| **Joana** | massa; conversa às 9h | mãos no rosto, longe da massa | amassa, enforna e leva uma fornada por dia à venda · farinha e vapor |
| **Dalva** | ovos; conversa; banca às 11h45 | 3h30 de conversa | galinheiro de manhã, banca à tarde · palha |
| **Tomás** | aula; bola às 11h | corre parado, com a bola imóvel | aula; depois chuta contra o muro, e a bola volta · poeira |
| **Bia** | aula; desenho às 11h | desenha a baía dentro da sala | aula; depois desenha sentada, de frente para os barcos |
| **Duda** | aula; colheita às 10h30 | colhe na calçada, longe das mudas | aula; depois colhe no canteiro · terra |
| **Sara** | aula; preparo às 13h | braço salta ao gesticular | aula com giz; corrige cadernos à tarde · pó de giz |
| **Luana** | estante; material | gesto genérico | livros do salão, numa estante só |
| **Amélia** | arquivo; livros às 12h | gesto genérico | fotos e arquivo, na mesa |
| **Teresa** | livros; estante às 11h | se amontoa com Luana e Amélia | troca de livros numa mesa à porta do salão |
| **Cecília** | mural; conversa às 11h | passa a tarde conversando | mural e escalas, no salão |
| **Nina** | bancada | trabalha no pé da bancada, sem ferramenta | aplaina madeira na oficina · cavacos |
| **Osvaldo** | mureta da cisterna | sem ferramenta | conserta a cisterna, com ferramenta · pingos |
| **Marina** | luz; poste às 12h | “conserta luminárias” sob um balcão de cozinha | escada junto aos lampiões do largo · faísca e luz que pisca |
| **Clara** | porções; conversa às 11h | passa a tarde conversando | mexe a panela e serve, em casa · vapor |
| **Elisa** | conservas; caixas às 14h | separa com verdura errada na mão | enche e fecha potes, em casa |
| **Mauro** | colhe; rega às 13h | boa rega | enxada de manhã, rega à tarde · terra e água |
| **Ivo** | degraus; família às 17h | mão presa ao ponto | assenta pedra com a colher; família às 17h · poeira |
| **Helena** | costura; família às 17h | mãos dentro da cesta, sem tecido | costura com pano e agulha; família às 17h |
| **Inês** | remédios; conversa às 9h | passa 9 h conversando | visita Helena e mais uma casa, com a maleta |
| **Joaquim** | rega; colhe às 13h | bom posto | planta e rega na ilhota · água |

Lara e Breno continuam com Nilo.

## Peças

Já temos lápis, giz, peixe, pão, bola, atadura, colher de pedreiro, kit da horta, balança, motor, forno, masseira, máquina de costura, maleta, escada de mão, varal e estrado. Faltam peças pequenas: faca, agulha, chave, plaina, panela com concha, pote, pano de costura e caderno. São simples de modelar no Blender, sem gastar créditos no Tripo.
