# Prova visual: cartão-postal com memória (cais)

**Branch:** `205-prova-visual-cais`  
**Criada:** 2026-12-15 · **Revisada:** 2026-12-15  
**Estado:** aprovada pelo Bruno em 2026-12-15  
**Pedido:** Bruno, em 15/12, a partir da direção visual inspirada em Rue Valley (documento "Freyja: direção visual inspirada em Rue Valley") e da conversa "Renderização no Unity" com o ChatGPT. Na revisão, Bruno pediu que a spec inclua os efeitos que o ChatGPT propôs (ambient occlusion e os demais).  
**Número:** 205, porque as branches remotas `202-npcs-v3`, `203-interacao-v3` e `204-apagar-ilha-antiga` já usam 202 a 204.

## Objetivo

A ilha deve parecer um cartão-postal pintado à mão que fica mais escuro e mais azul conforme o dia avança. A prova monta um laboratório de renderização (Render Lab) no trecho do cais, com cada efeito em uma camada que liga e desliga, para escolher quais camadas entram no jogo. Tudo no Built-in pipeline atual, sem modelos novos.

## Origem dos efeitos

O ChatGPT propôs um pipeline em camadas e um Render Lab como primeira prova. Esta spec adota as camadas e o laboratório e adapta a técnica ao Built-in, porque o projeto não usa URP. No Built-in não há Volumes nem os efeitos nativos do URP; cada camada vira um efeito de imagem próprio (`OnRenderImage`) ou um shader de material, salvo decisão de adicionar o Post Processing Stack v2 (ver "Em aberto").

| Camada | Proposta do ChatGPT | Como entra no Freyja (Built-in) |
| --- | --- | --- |
| 01 Iluminação estilizada | Transições controladas entre luz e sombra, sombras coloridas, menos reflexo de modelo 3D | Shader de superfície com rampa de 3 faixas, sombra colorida e luz de contorno quente no fim da tarde; sombra no próprio corpo dos personagens |
| 02 Ambient occlusion | Profundidade em construções, móveis e vegetação; tirar o aspecto de objeto solto no chão | Passe de SSAO sobre a textura de profundidade e normais da câmera, com cor puxada para o violeta da sombra |
| 03 Contornos seletivos | Linhas finas por profundidade e normais, não necessariamente pretas nem em todos os objetos | Passe de contorno com profundidade e normais, cor derivada do objeto e intensidade por categoria (máscara) |
| 04 Pintura | Pinceladas, simplificação de textura, filtro Kuwahara, máscaras de pincelada, texturas procedurais | Passe Kuwahara leve mais máscara de pincelada em espaço de tela; rostos, pistas e interface protegidos pela máscara |
| 05 Halftone e hachura | Pontos ou traços nas sombras, como impressão de quadrinhos | Passe opcional aplicado só nas faixas escuras; desligado no preset padrão |
| 06 Névoa atmosférica | Névoa costeira, separação de planos, variação por horário e acontecimentos | Névoa por profundidade com cor e densidade por hora, guiada pelo `CoastalDayNight`; à noite reduz o alcance da vista |
| 07 Color grading | Paleta consistente na ilha e tratamento por momento da narrativa | LUT de 32 px por fase do dia dentro do `RetroVisualComparison`, misturada pela hora |
| 08 Composição final | Bloom, granulação e acabamento; vinheta e profundidade de campo citadas como nativas | Bloom leve nas luzes da vila, o grão fixo atual, vinheta discreta e profundidade de campo só no quadro de diálogo |
| Máscaras por categoria | Renderer Feature para separar objetos | Camadas (layers) ou um buffer de ID para personagens, pistas, cenário e céu, que dizem a cada passe onde agir |

## Perfis por momento

O ChatGPT propôs quatro perfis: dia normal (quente e acolhedor), entardecer (sombras longas e laranja), noite (azulada e com luz localizada) e possessão (distorção sutil, dessaturação e clima inquieto), com transição gradual entre eles.

- Dia, entardecer e noite entram como presets ligados à hora do `CoastalDayNight`, com mistura gradual.
- Possessão entra só como preset de teste acionado à mão no laboratório. Ele não pode ser ligado pela presença ou pela proximidade de um possuído, porque isso revelaria o culpado sem investigação. O GDD diz que a possessão aparece em pausas, olhares e desvios de rotina. O uso em jogo, se houver, fica para uma spec própria (por exemplo, após uma morte ou numa revelação).

## Render Lab

Ferramenta de depuração em Play Mode, no cais da ilha v3 em `Ilha_Principal`, seguindo a POC 01 sugerida pelo ChatGPT:

- Ligar e desligar cada camada separadamente e alterar seus parâmetros em tempo real.
- Comparar a imagem original com a processada.
- Ver os buffers intermediários (profundidade, normais, AO, contorno, máscaras).
- Capturar a tela de cada etapa.
- Salvar presets visuais (A atual, B luz pintada, C ilustrada, e os perfis de hora).
- Medir o custo de cada camada, conferindo os passes no Frame Debugger.

## Presets comparados

| Preset | Camadas ligadas |
| --- | --- |
| A, atual | Filtro "memória em fita" como está hoje |
| B, luz pintada | 01, 02, 06, 07 e 08 |
| C, ilustrada | Tudo da B mais 03 e 04 |
| C+, quadrinho | Tudo da C mais 05 |

## Cenários de uso e testes

### 1. Comparar no laboratório (P1)

Como responsável pela direção do jogo, quero ver o mesmo enquadramento do cais com cada preset e em três horas, para escolher as camadas com base em imagens equivalentes.

**Aceite:** quadros da câmera real no cais às 9h, 17h30 e 21h para cada preset, no mesmo enquadramento, mais uma captura isolada de cada camada.

### 2. Avaliar em jogo (P1)

Como jogador, quero caminhar e conversar com o visual escolhido sem perder a leitura de rostos, pistas e interface.

**Aceite:** em cada preset, uma caminhada no cais e um diálogo próximo gravados, com rosto do interlocutor, uma pista pequena existente e a interface legíveis.

### Casos-limite

- Se a pista ou o diálogo não estiverem no trecho do cais, usar o local existente mais próximo e registrar o enquadramento.
- Se uma camada cintilar nas bordas em movimento, borrar rosto ou pista, ou custar demais, registrar e marcá-la como inadequada até correção ou decisão do responsável.

## Requisitos

- **RF-001:** usar o Built-in pipeline do Unity 6000.3, com efeitos de imagem e a textura de profundidade e normais da câmera. Sem URP.
- **RF-002:** não trocar nem remodelar malhas; só materiais, shaders, efeitos de câmera e a ferramenta de laboratório.
- **RF-003:** cada camada liga e desliga sozinha, e o preset A volta ao visual atual sem perda.
- **RF-004:** nenhum objeto comum do trecho usa o azul reservado da tira de Ivo (#2E5FB8) em nenhum preset.
- **RF-005:** nenhum perfil é acionado automaticamente por possessão (ver "Perfis por momento").
- **RF-006:** a câmera continua renderizando direto na resolução da tela (spec 164), e a interface fica fora dos passes.
- **RF-007:** horas fixadas com `CoastalDayNight.SetHour` e relógio pausado (`IsPaused`) durante as capturas.

## Paleta de partida

Proposta, ajustar na câmera real: reboco creme #E9DCC0, terracota #C0643E, venezianas #3F6B57, mar turquesa #3FA7A3, pedra #B8AFA2, sombra do dia #6E6A9A, luz do pôr do sol #E8955A, noite #1E2A4A.

## Critérios de sucesso

1. Quadros comparáveis de todos os presets nas três horas, no mesmo enquadramento, e uma captura por camada.
2. Caminhada e diálogo gravados por preset, com rosto, pista e interface examinados.
3. Cintilação nas bordas em movimento registrada, principalmente em contornos, Kuwahara e halftone.
4. Custo em milissegundos de cada camada e de cada preset, medido no Profiler, e passes conferidos no Frame Debugger.
5. Console sem erros novos depois de compilar e no Play Mode.

## Etapas previstas (para o plan e as tasks, após aprovação)

1. Montar o Render Lab: lista de camadas, parâmetros, comparação, visualização de buffers, capturas, presets e custo.
2. Criar as máscaras por categoria (personagens, pistas, cenário, céu).
3. Camada 07: LUTs por fase dentro do `RetroVisualComparison`.
4. Camada 01: shader com rampa, sombra colorida e luz de contorno; sombra no próprio corpo dos personagens.
5. Camada 02: SSAO.
6. Camada 06: névoa por profundidade guiada pela hora.
7. Camadas 03 e 04: contorno e Kuwahara com máscara de pincelada.
8. Camada 05: halftone e hachura.
9. Camada 08: bloom, vinheta e profundidade de campo no diálogo.
10. Perfis de hora e o preset de teste de possessão.
11. Capturar quadros, gravações e custos e montar a comparação.

## Fora de escopo

Migração para URP, Shader Graph, repintura das texturas da ilha, novos quadros de conversa, uso do perfil de possessão na campanha, o resto da ilha e push ou merge na `main` antes da avaliação do Bruno.

## Em aberto

- Escrever as camadas 02 e 08 à mão ou adicionar o Post Processing Stack v2, que traz AO, bloom, vinheta e profundidade de campo para o Built-in. Adicionar o pacote muda o manifesto e precisa de aprovação.
- Se o contorno deve ficar só em personagens e pistas.
- Qual hora vira a referência padrão para as próximas specs de cenário.
- Qual tecla abre o Render Lab (o antigo F8 é uma opção).
