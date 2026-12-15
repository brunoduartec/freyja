# Prova visual: cartão-postal com memória (cais)

**Branch:** `205-prova-visual-cais`  
**Criada:** 2026-12-15  
**Estado:** proposta para aprovação  
**Pedido:** Bruno, em 15/12, a partir da direção visual inspirada em Rue Valley (documento "Freyja: direção visual inspirada em Rue Valley") e da comparação com a proposta de pipeline em camadas do ChatGPT.  
**Número:** 205, porque as branches remotas `202-npcs-v3`, `203-interacao-v3` e `204-apagar-ilha-antiga` já usam 202 a 204.

## Objetivo

A ilha deve parecer um cartão-postal pintado à mão que fica mais escuro e mais azul conforme o dia avança. A prova compara três versões do mesmo trecho do cais em três horas do dia, sem trocar de pipeline e sem modelos novos, para escolher quanto da camada "ilustrada" entra no jogo.

## Cenários de uso e testes

### 1. Comparar as versões (P1)

Como responsável pela direção do jogo, quero ver o mesmo enquadramento do cais em três versões e três horas, para escolher a direção visual com base em imagens equivalentes.

**Aceite:** nove quadros da câmera real no cais da ilha v3 em `Ilha_Principal`, um por versão e hora, no mesmo enquadramento.

### 2. Avaliar em jogo (P1)

Como jogador, quero caminhar e conversar na versão escolhida sem perder a leitura de rostos, pistas e interface.

**Aceite:** em cada versão, uma caminhada no cais e um diálogo próximo gravados, com rosto do interlocutor, uma pista pequena existente e a interface legíveis.

### Casos-limite

- Se a pista ou o diálogo não estiverem no trecho do cais, usar o local existente mais próximo e registrar o enquadramento.
- Se um efeito cintilar nas bordas em movimento ou apagar rosto ou pista, registrar e manter a versão marcada como inadequada até correção ou decisão do responsável.

## Versões

| Versão | O que muda |
| --- | --- |
| A, atual | Filtro "memória em fita" como está hoje (`RetroVisualComparison`) |
| B, luz pintada | Tabela de cor (LUT) por fase do dia dentro do `RetroVisualComparison`, guiada pela hora do `CoastalDayNight`; sombreamento em 3 faixas no galpão, em uma casa, no protagonista e no interlocutor; sombra no próprio corpo dos personagens; luz de contorno quente só no fim da tarde |
| C, ilustrada | Tudo da B, mais contorno fino por profundidade e normais e um filtro Kuwahara leve, como passes de imagem extras |

## Horas e paleta

- Horas: 9h, 17h30 e 21h, fixadas com `CoastalDayNight.SetHour` e o relógio pausado (`IsPaused`).
- Paleta de partida (proposta, ajustar na câmera real): reboco creme #E9DCC0, terracota #C0643E, venezianas #3F6B57, mar turquesa #3FA7A3, pedra #B8AFA2, sombra do dia #6E6A9A, luz do pôr do sol #E8955A, noite #1E2A4A.
- O azul saturado da tira de Ivo (#2E5FB8) fica reservado ao que toca a maldição.

## Requisitos

- **RF-001:** usar só o Built-in pipeline do Unity 6000.3, com efeitos de imagem (`OnRenderImage`) e a textura de profundidade e normais da câmera. Sem URP e sem pacotes novos.
- **RF-002:** não trocar nem remodelar malhas; só materiais, shaders e efeitos de câmera.
- **RF-003:** alternar A, B e C em Play Mode por uma tecla de depuração, como o antigo F8, e voltar à A sem perda.
- **RF-004:** nenhum objeto comum do trecho usa o azul reservado da tira de Ivo em nenhuma versão.
- **RF-005:** nenhuma versão muda a imagem por causa de possessão; os perfis são só por hora do dia (GDD: a possessão aparece em pausas, olhares e desvios de rotina).
- **RF-006:** a câmera continua renderizando direto na resolução da tela (spec 164).

## Critérios de sucesso

1. Nove quadros comparáveis (3 versões × 3 horas) no mesmo enquadramento.
2. Caminhada e diálogo gravados por versão, com rosto, pista e interface examinados.
3. Cintilação nas bordas em movimento registrada, principalmente nos contornos da versão C.
4. Custo em milissegundos de cada versão, medido no Profiler, e passes conferidos no Frame Debugger.
5. Console sem erros novos depois de compilar e no Play Mode.

## Etapas previstas (para o plan e as tasks, após aprovação)

1. Criar uma LUT de 32 px por fase (manhã, meio-dia, fim da tarde, noite).
2. Ampliar o `RetroVisualComparison` para misturar as LUTs pela hora do `CoastalDayNight`.
3. Escrever o shader de superfície com rampa de 3 faixas e luz de contorno e aplicar no galpão, em uma casa e em dois personagens.
4. Ligar "Receive Shadows" nos personagens e ajustar o viés de sombra.
5. Escrever o passe de contorno (profundidade e normais) e o passe Kuwahara da versão C.
6. Criar a tecla de depuração que alterna A, B e C.
7. Capturar quadros, gravações e custos e montar a comparação.

## Fora de escopo

Migração para URP, repintura das texturas da ilha, halftone, névoa costeira, novos quadros de conversa, o resto da ilha e push ou merge na `main` antes da avaliação do Bruno.

## Em aberto

- Se o contorno da versão C deve ficar só em personagens e pistas, o que pede uma máscara por objeto.
- Qual hora vira a referência padrão para as próximas specs de cenário.
