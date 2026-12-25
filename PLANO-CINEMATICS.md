# Freyja · Plano de cinematics, eventos e animações

*21/12/2026 · Aprovado; etapa 1 (formato de dados, C01 e C02) na [spec 229](specs/229-cinematics-dados/spec.md). Fontes: [GDD](GDD.md), [plano de missões](Lore/plano_missoes.md), [bíblia de mecânicas](docs/design/biblia-mecanicas.md) e [levantamento do Dia 1](docs/design/levantamento-dia1.md).*

## 1. O que a M01 já mostra

Quadros: [Trinta e três](output/M01-Trinta-e-tres-quadros.png) · [Discussão no cais](output/M01-Discussao-no-cais-quadros.png). Os dois vídeos têm 15 s e estão sem áudio.

**Funciona.** As falas são curtas e o último plano termina no mesmo aviso que o jogador examina com **E**. A missão aparece no HUD logo depois. A discussão cria um motivo para procurar Nuno e passa direto para a conversa com ele, sem corte para preto.

**Ajustes antes de produzir as próximas:**

1. **A contagem não aparece.** No plano 1, Artur está de costas e os visitantes ficam pequenos ao fundo. Proposta: Artur em 3/4, com o gesto *Contar*, os visitantes em plano médio e o dedo passando de um a outro.
2. **Os atores ficam parados.** Nas duas cenas, todos estão em *idle* enquanto falam. Proposta: um gesto por fala (*Apontar*, *Braços abertos*, *Negar com a cabeça*) e o olhar no interlocutor.
3. **A discussão pede ação.** Quando Artur diz “Nuno, tira esse aviso daí”, ele pode estender a mão para o quadro e Nuno se pôr na frente. Encurtar também o plano geral de abertura, que dura 2,9 s.
4. **A tira azul ainda não tem cena.** O GDD a coloca na M01, mas ela é a segunda fonte de C1 e não aparece na sequência. Ela entra no evento E01.
5. **Áudio.** Mar, gaivotas, papel e passos, junto com a spec 228 da branch atual.
6. **Código.** Os planos estão fixos em corrotinas de `OpeningSequence.cs`, com coordenadas no código. Antes da terceira cena, convém separar um formato de dados (seção 5).

## 2. Regras de uso

| Tipo | Quando usar | Tira o controle? | Se o jogador perder |
| --- | --- | --- | --- |
| **Cinematic** (6–12 s, pode ser pulada) | Nova linha de investigação, mecânica nova, consequência irreversível | Sim, e o relógio pausa | Objetivo no caderno |
| **Evento no mundo** | Mudança de rotina, alguém para seguir, algo que muda num lugar conhecido | Não. A câmera isométrica só ganha um realce sonoro ou visual | Deixa evidência durável (objeto, rastro, fala de terceiros) |
| **Diálogo** | Depoimentos e confrontos | Pausa o relógio | — |

- Nenhuma cena nomeia o possuído nem confirma uma hipótese. A cena mostra o que Nilo vê.
- No máximo três ou quatro cinematics por dia, sem contar a abertura e o pôr do sol.
- Toda cena devolve o controle com o alvo visível no enquadramento isométrico ([fluxos-ux](docs/design/fluxos-ux.md)).

## 3. Sequência proposta

Legenda: ✅ existe · 🎬 cinematic nova · 🌍 evento no mundo. **P1** é o recorte jogável do Dia 1. **P2** fica para depois.

### Dia 1: Artur

| Id | Nome | Gatilho | O que mostra | Leva a | Pri. |
| --- | --- | --- | --- | --- | --- |
| C01 ✅ | Trinta e três | Depois do galo | [Resgate de Breno](specs/246-chegada-sob-chuva/spec.md), contagem e previsão de Artur | Questionar Nuno ou examinar o aviso (M01) | P1 |
| C02 ✅ | Discussão no cais | Ao fechar o aviso ou encerrar a conversa sobre quem fica a bordo, uma vez | Artur quer o aviso fora do quadro | Falar com Nuno | P1 (ajustar) |
| E01 ✅ | A tira azul | Primeira passagem pela escadaria | Ivo para de carregar pedras, ajeita a tira azul e olha o mar. Luana o chama para almoçar e ele não vai | Falar com Ivo ou Luana (C1) | P1 |
| C03 ✅ | A rede de Celina | Primeira entrada no largo depois de C02, das 7h às 17h | Rosa dobra uma rede, para ao ver os três e diz: “A Celina deixou essa por terminar. Era um dia de sol como hoje.” | Caso Celina (M04) | P1 |
| C04 ✅ | A folha rasgada | Das 11h às 15h (ou antes, ao terminar a volta da [M01](specs/233-primeira-missao-guiada/spec.md)), depois de C02, com o jogador no cais (se ele estiver longe, a folha aparece às 15h, sem câmera) | Artur rasga uma folha do caderno do cais e ordena a Caio: “Volta pro barco.” Caio: “Pai, eu moro aqui.” Ele sai cabisbaixo. A folha fica no chão | Abre a M02: comparar os riscos com quem está em terra (C3) | P1 |
| E02 ✅ | Caio na horta | Depois de C04, vista ou não, até as 19h | Caio caminha do cais ao canteiro de Mauro e se ajoelha para dar comida ao lagarto; ficam pegadas e uma fruta mordida | Seguir Caio e achar o lagarto (C4) | P1 |
| C05 ✅ | O lagarto rosa | Primeira vez que pega o lagarto | Close na folha, o lagarto sobe na mão de Nilo. Caio: “Ele não é meu. Dizem que ele só sossega na mão certa.” | Ensina a entrega | P1 |
| C06a ✅ | A cura | Entrega a Artur | O lagarto brilha e vai embora. Artur se senta num barril, olha para Caio e diz: “Desculpa, filho.” | Estado de ato: Caio conduz a rede | P1 |
| C06b ✅ | Escapou | Entrega errada | O lagarto foge da mão e a câmera o segue até sumir na direção da horta | Nova busca, sem tempo extra | P1 |
| E03 ✅ | O sino das quatro | 16h, com Artur sem cura | O sino toca e Artur deixa a rotina e caminha para perto da casa de uma das vítimas, sem chegar a ela | Urgência antes do pôr do sol | P1 |
| C07 ✅ | Pôr do sol | 18h | Variante da cura: Artur e Caio na rede. Variante da morte: porta fechada, cadeira vazia e o aviso “[nome] morreu”, fora de cena | Virada do dia (`DayTransitionSequence`) | P1 |
| C08 ✅ | O mesmo píer | M04, na enseada com Breno | Um morador rema para longe e a câmera revela que ele chega ao mesmo píer. Breno: “Ele não virou o barco.” | Primeira prova da maldição | P2 |
| C09 ✅ | Joaquim | Primeira travessia do túnel até a L4 | Joaquim acende o lampião sem se virar: “O galo não conta ninguém.” | Separar o galo do limiar (C5, C6) | P2 |

### Dias 2 e 3, e epílogo (P2, em linhas gerais)

| Id | Nome | Momento | Ideia |
| --- | --- | --- | --- |
| C10 ✅ | Trinta e um | Amanhecer do dia 2 | Nuno e Artur contam no cais. Bento cobra de Nilo a noite em terra |
| C11 ✅ | A voz de Ivo | M05 | A voz de Ivo chama da janela da escola, e um corte mostra Ivo trabalhando longe, na escadaria |
| E04 ✅ | A calha seca | M06 | A água para no canal e alguns canteiros escurecem |
| C12 ✅ | Dalva se oferece | M06, no largo | Dalva oferece a própria manga para a tira, e a vila se cala |
| C13 ✅ | A mala no cais | Amanhecer do dia 3 | Ivo espera o barco e Artur o dispensa com um gesto |
| C14 ✅ | O casaco do bebê | Cura de Ivo (M07) | Helena alcança Ivo com o casaco e eles se abraçam |
| C15 ✅ | Lado a lado | M07, à tarde | Nuno põe o aviso e o registro lado a lado na mesa. O aviso volta ao quadro como “embarque adiado” |
| C16 ✅ | O segredo | M08 | Joaquim conta a Nilo em particular |
| C17 ✅ | A mesa | Festa | Montagem de 2 s por morador, cada um trazendo sua contribuição |
| C18 ✅ | Além da cabeça de pedra | Epílogo | Vítor cruza a enseada e volta. Ivo atravessa por escolha. Ao amanhecer, 30 pessoas em terra |

## 4. Animações necessárias

Conferir no Freyja Studio quais já existem antes de gerar.

| Animação | Cenas | Situação |
| --- | --- | --- |
| Contar (apontar várias vezes), Apontar | C01, C10 | Nova |
| Falar A/B, Braços abertos, Negar, Assentir | Todas | Nova (pacote de gestos genérico) |
| Olhar o interlocutor (look-at da cabeça) | Todas | Código, sem clip |
| Rasgar papel, Largar folha | C04 | Feita por código (231) |
| Dobrar rede | C03, C06a | Conferir `Fishing01_Loop` |
| Carregar pedra, Ajeitar a manga | E01 | `Walk_Carry_Loop` existe; Ajeitar é nova |
| Agachar no canteiro, Pegar do chão | E02, C05 | `Fixing_Kneeling` e `Farm_Harvest` existem |
| Sentar abatido | C06a | Nova |
| Remar | C08, C18 | Nova (personagem e barco a remo) |
| Abraço (par) | C14 | Nova, com dois rigs alinhados |
| Lagarto: subir na mão, fugir e brilho da cura | C05, C06 | Novas (o andar já existe) e VFX |

O pacote de gestos genérico tem o maior retorno, porque toda cena usa. A cena C04 é a que mais pede animação própria.

## 5. Como produzir

1. **Formato de dados** (antes da C03). Um asset por cena com âncora, planos (câmera relativa, FOV e duração), atores (clone ou NPC real, posição, clip e alvo do olhar), falas, gatilho (zona, hora ou marcador), estado final e objetivo de fallback. O executor reaproveita `CameraRig.ShowConversation`, a legenda e o pulo da `OpeningSequence`. A Timeline 1.8.13 já instalada é uma alternativa se a edição pelo Editor pesar mais do que a edição por MCP.
2. **Ajustar C01 e C02** com o pacote de gestos, para validar o formato.
3. **Fluxo do Dia 1:** E01, C03, C04 com E02, C05, C06a/b, E03 e C07. Fecha o piloto descrito em `Lore/plano_missoes.md`: entender por que ficar, identificar Artur sem indicação, recuperar o lagarto e ver a consequência.
4. Seguir para os dias 2 e 3 depois do playtest do Dia 1.

## Divergência registrada

`Lore/plano_missoes.md` propõe reiniciar o dia quando a cura falha. O GDD e a bíblia aprovaram a morte persistente (v0.7). A C07 segue o GDD.
