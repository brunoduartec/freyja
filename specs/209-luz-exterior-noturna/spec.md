# Mais pontos de luz no exterior à noite

**Branch**: `209-luz-exterior-noturna` (criada a partir de `208-prova-visual-cais`, que traz o preset Rue Valley usado como base de comparação)
**Data**: 2026-12-15
**Estado**: aprovada em 2026-12-15; implementada, aguardando avaliação

## Objetivo

À noite o exterior da ilha fica escuro e os filtros de pós-processamento (prova 208) só levam até certo ponto. Queremos poças de luz quentes (âmbar, com toques de magenta/ciano) espalhadas pelos pontos de passagem e convivência, como nas referências noturnas de Rue Valley, para que a ilha não seja só escuridão e os personagens sejam iluminados por luz local.

## Situação atual (fatos observados no repositório)

- Entrega 138 (`f3a615bd`, `specs/138-luz-noturna`) acrescentou ≥5 pontos de luz entre cais, praça e vila, acesos entre ~17:30 e ~05:30 pelo `VillageNightLights` (luz pontual + emissivo nos vidros dos lampiões).
- `Ilha_Principal.unity` tem 88 componentes Light: 1 direcional (sol) e 87 pontuais. Só 2 referências ao `VillageNightLights` na cena; a quantidade de luzes realmente ligadas a ele e acesas às 22h **não foi medida**.
- Na captura das 22h, os postes do cais **não emitem luz** (ponto a investigar: poste sem Light, Light fora do `VillageNightLights`, intensidade/alcance baixos ou luz cortada pelo limite do Built-in).
- `pixelLightCount` varia por nível de qualidade (0, 0 e 1 em alguns níveis do `QualitySettings.asset`); o nível ativo precisa ser confirmado, pois limita quantas luzes pontuais por pixel aparecem.
- Problema pré-existente, fora do escopo: `CoastalDayNight.ApplyLighting` lança `IndexOutOfRangeException` quando a hora visual sai de 0–24. Será apenas registrado.

## Cenários e critérios de aceite

### Andar pelo exterior à noite (P1)

Como jogador, quero ver poças de luz ao longo dos caminhos principais, para me orientar e para a ilha parecer habitada.

- Cais, praça e vila: cada poste/lampião existente acende à noite com cor âmbar e raio perceptível no chão.
- Há pontos de luz também onde hoje faltam: ruas e caminhos principais entre cais, praça e casas; entradas e janelas das casas; praia (fogueira ou lanternas de pescadores). A lista final de posições é produzida no levantamento (primeira tarefa) e aprovada junto ao plano.
- Personagens que passam por uma poça de luz são iluminados por ela na câmera de gameplay.
- Entre as poças, o chão continua escuro o bastante para manter a noite, mas legível.

### Alcance maior e queda suave (P1)

Pedido do usuário: "As luzes podem emitir por mais distancia e nao tao perto como estao tbem".

- As luzes noturnas (existentes e novas) alcançam mais longe e a luz não fica concentrada perto da fonte.
- Poças de postes vizinhos se encontram ou se sobrepõem, sem círculos pequenos e isolados.
- A queda é suave (sem borda visível no limite do alcance), mantendo escuro o que fica longe de qualquer fonte.
- Alvo numérico (alcance, intensidade, espaçamento entre postes) definido no plano a partir da medição RF-007.

### Variedade e atmosfera (P2)

- Tipos de fonte: postes, lanternas, janelas acesas, fogueira/fogo na praia.
- Cor base âmbar; alguns pontos com magenta ou ciano, usados com parcimônia, como nas referências 1, 3, 6 e 10 da galeria da RPGFan.

### Dia e transição (P1)

- Tudo apaga durante o dia e acompanha o anoitecer/amanhecer existente. Aparência diurna inalterada.

### Casos-limite

- Posição sem suporte visual: escolher ponto plausível e registrar, sem trocar modelos existentes.
- Muitas luzes sobrepostas causando cintilação, saltos ou queda de desempenho: reduzir/reposicionar e registrar.

## Requisitos

- **RF-001**: Levantar e registrar (tabela curta em `specs/209-luz-exterior-noturna/`) as luzes noturnas externas existentes, quais acendem às 22h e por que os postes do cais não acendem.
- **RF-002**: Acender os postes/lampiões existentes e acrescentar novos pontos nas áreas sem luz (cais, praça, ruas, praia, casas, caminhos principais).
- **RF-003**: Priorizar custo baixo no Built-in forward: poucas luzes pontuais reais (só onde há personagem/jogador passando), e o restante por emissivo + bloom do pós-processamento, ou "poça" falsa (decal/quad aditivo no chão, cone de luz falso), sem sombras em tempo real nas luzes pontuais. Respeitar o limite de luzes por pixel do nível de qualidade ativo e registrar o orçamento (número de luzes, luzes simultâneas na câmera).
- **RF-004**: Reutilizar o `VillageNightLights`/`CoastalDayNight` para o acendimento, sem alterar o ciclo dia/noite.
- **RF-005**: Preservar casas, terreno, ilha, câmera e interações. Sem novos assets Tripo; qualquer modelo novo só com pedido prévio.
- **RF-007**: Medir alcance (`range`), intensidade, cor e distância ao vizinho mais próximo das luzes noturnas existentes (commit `f3a615bd`), e registrar a atenuação observada no chão (raio onde a luz some). Definir alvo de alcance maior com queda suave e ajustar as existentes antes de criar novas.
- **RF-008**: Registrar o custo do alcance maior: no Built-in forward, uma luz pontual atinge todos os objetos dentro do alcance, então alcance maior aumenta objetos afetados e luzes sobrepostas por pixel (acima do limite do nível de qualidade as menos importantes viram vértice/SH). Manter o orçamento (luzes reais, objetos atingidos por luz) e preferir emissivo/bloom/poça falsa nas fontes de baixa importância.
- **RF-006**: Compatível com o preset Rue Valley (F4) ligado e desligado.

## Evidência de aceite

- Capturas noturnas **antes e depois** no Editor com a câmera de gameplay às 22h (mostrando o encontro das poças entre postes vizinhos), em pelo menos quatro locais (cais, praça, rua/caminho principal, praia), com as mesmas posições e horário.
- Play Mode: percorrer cais → praça → vila → praia às 22h, sem erros novos no Console, sem cintilação ou saltos; conferir 12h (luzes apagadas) e transição ao entardecer/amanhecer.
- Registrar contagem de luzes ativas e limitações. Validação no Editor só afirmada quando realmente executada nele.

## Fora do escopo

Reconstruir casas, terreno ou ilha; gerar assets no Tripo; corrigir o `IndexOutOfRangeException` do `CoastalDayNight` (apenas anotado); novas mecânicas de jogo.

## Perguntas em aberto para aprovação

1. Fogueira na praia: pode ser um objeto novo simples (primitivos/partículas), ou prefere só lanternas nos objetos de pesca existentes?
2. Janelas acesas: emissivo nas existentes basta, ou aceita acrescentar quads emissivos simples onde faltar?
3. Cores magenta/ciano: apenas em 2 a 3 pontos de destaque (por exemplo, praça e cais), certo?
