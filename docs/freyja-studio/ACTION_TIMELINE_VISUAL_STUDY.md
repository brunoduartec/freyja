# Estudo · visualização de ações e rotinas

**Data:** 01/12/2026 · **Estado:** proposta para avaliação. Mockup: [`action-timeline-mockup.html`](action-timeline-mockup.html) e [`.png`](action-timeline-mockup.png). A referência é a imagem enviada pelo usuário (faixas Enter/Loop/Exit, Animation, Fishing rod e Events).

## Por que

Hoje o Composer mostra a ação como **lista** de segmentos com seletores de fase e campos numéricos de evento. Para ler a ação é preciso montar a linha do tempo de cabeça: onde a vara entra, quanto dura o loop, o que acontece no fim da agenda. Na agenda do NPC, a leitura é por JSON ou pelo Schedule Editor em lista. O objetivo deste estudo é mostrar **o que acontece quando** em uma só vista, em dois níveis de zoom.

## O que já existe ou está planejado

| Item | Situação |
|---|---|
| Timeline da ação (segmentos proporcionais, marcadores arrastáveis, faixa de presença do prop, Parar) | Spec **117 US2**, a implementar agora. Desenhada como uma faixa única de segmentos. |
| Fases, repetição e término (dados) | 114, entregue (v4) |
| Vários props por ação | 119, planejada (exige uma faixa por instância) |
| Visão da rotina do dia | **Não existe.** O backlog "Migração do Schedule Editor" fala em escolher bloco e atribuir, sem visual |

**Conclusão:** a manipulação visual da ação está prevista (117), mas não no formato de **faixas paralelas** da imagem. A visão da rotina do dia não existe em nenhuma spec.

## Nível 1 · Timeline da ação em faixas

Uma régua de tempo comum e faixas empilhadas, todas alinhadas. O cursor de reprodução e o pedido de término atravessam todas as faixas.

| Faixa | Conteúdo | Edição |
|---|---|---|
| **Fase** | Blocos Entrada · Loop · Saída. O Loop tem selo de repetição ("↻ até o término", "×3"). | Clique abre a repetição e o prazo de término no inspetor. |
| **Animação** | Um bloco por clip, com largura proporcional à duração. No Loop, a 1ª iteração é sólida e as seguintes ficam **esmaecidas** (janela da prévia, só leitura). | Arrastar para reordenar dentro da fase; teclado faz o mesmo; soltar fora da fase é recusado. |
| **Prop** (uma por instância) | Barra do attach ao detach com o rótulo "FishingRod · mão direita". Repete-se esmaecida por iteração; tracejada quando é desanexo sintético no corte (114). | Arrastar as bordas move os eventos; clique abre o encaixe. |
| **Eventos** | Losangos com rótulo (Attach/Detach), presos a segmento + tempo local. | Arrastar ou digitar o valor; fora do segmento, recusa com explicação. |

Sob as faixas, um **inspetor** de uma linha mostra o item selecionado com valores numéricos exatos. O mesmo inspetor serve para edição por teclado e leitores de tela.

Regras de leitura:
- Uma cor por tipo de faixa, fixa (fase cinza/verde, clip azul, prop âmbar, evento verde-água, término vermelho). As cores não carregam significado sozinhas: todo bloco tem texto.
- Só a 1ª iteração é editável. Editá-la muda todas, porque elas são a mesma definição.
- O pedido de término simulado aparece como linha vermelha tracejada com o texto do resultado ("termina a iteração" ou "corte para a saída").
- Com vários props (119), surge uma faixa por instância, sem mudar o resto.

Dados: tudo sai do documento v4 e das funções puras que já existem (`action-sequence-state.js`, `action-event-state.js`, `action-lifecycle-state.js`). **Nenhuma mudança de contrato.**

## Nível 2 · Rotina do dia

Uma linha por NPC e as horas na horizontal, com os blocos da agenda.

- **Atividade existente:** bloco cinza com o nome.
- **Ação do Studio** (`studio_*`): bloco verde com a **miniatura das fases** (entrada · repetições · saída), que deixa ver de longe onde o NPC estará com ferramenta na mão. Clique abre o Nível 1 da ação.
- **Conflito:** sobreposição, destino não resolvido ou receita ausente aparecem em vermelho com o motivo do loader.
- **Hora atual:** em Play Mode, uma linha marca a hora do relógio do jogo, para comparar o planejado com o executado.

Edição (fase seguinte): arrastar a borda de um bloco ajusta horário; soltar uma ação publicada sobre um bloco propõe a troca, mostra o diff da agenda e grava pelo mesmo caminho validado do Schedule Editor. Isso resolve o item manual da 115 ("escolher o bloco da agenda").

Dados: `NpcScheduling/Data/npcs`, `templates`, `overrides`, `activities.json` e `recipes.json`, lidos pelo mesmo `ScheduleDataLoader`. O Studio precisa de rota somente leitura para isso, e a gravação passa pelo Unity (ponte), como nas aplicações de encaixe.

## Recomendação

1. **Agora, dentro da 117:** trocar a US2 de "timeline de uma faixa" para **faixas paralelas** (Fase, Animação, Prop, Eventos), com iterações esmaecidas, pedido de término e inspetor. É a mesma quantidade de interação já planejada, organizada como na imagem. Sem mudança de dados.
2. **Nova spec depois da 117 (proposta: "Rotina do dia no Studio"):** Nível 2 primeiro em **somente leitura** (visualizar agendas, conflitos e ações do Studio, abrir o Nível 1); a edição da agenda fica numa segunda etapa, que absorve a "Migração do Schedule Editor" do backlog.
3. Manter as cores e componentes do mockup como referência visual para as duas.
