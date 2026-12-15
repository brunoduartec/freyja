# Validação — prova visual no cais

**Data**: 2026-12-15 · **Editor**: Unity 6000.3.25f1 (MCP, projeto `Freyja/Freyja`) · **Máquina**: Apple M4 Pro, Game view 1280×720 (janela 1762×1111).

## Entregue
- `Assets/_Project/Resources/CaisVisualProof.shader` (8 passes: AO, blur H/V, aplicar; bloom prefiltro, blur H/V, compor).
- `Assets/_Project/Scripts/Debug/CaisVisualProof.cs`: componente na câmera principal da `Ilha_Principal`, **desligado por padrão**, só no Editor/build de desenvolvimento, painel em **F4**, botão "Copiar valores", custo de quadro por modo.
- Sem pacote novo; `Packages/` e `ProjectSettings/` sem diff; cena `Ilha_Principal` sem alteração.

## O que foi verificado (no Editor)
- Compilação sem erro; shader sem erros nem avisos (um aviso de loop com gradiente foi corrigido com `tex2Dlod`).
- Console após compilar, durante dois ciclos de Play Mode e ao sair: nenhum erro ou aviso novo atribuível à prova. Permanecem ruídos preexistentes (meta ausente em `org.khronos.unitygltf`, aviso de conta do assistente, "Graphics Ring Buffer" uma vez).
- Quatro modos alternam em execução sem reinício. Em Off o `CommandBuffer` é removido da câmera (0 buffers), logo a imagem é a do jogo sem a prova (verificado por contagem de buffers, não por diff de pixels, pois gaivotas e água animam).
- Câmera ortográfica (tamanho 8) com AO+Bloom renderiza sem artefato visível (`alvorecer-ortho-aobloom.png`).

## Capturas (`evidencias/`)
Menu do jogo (câmera do cais da spec 205), 1280×720, mesmo ponto: `dia-*` (hora 12), `noite-*` (hora 22), `alvorecer-*` (hora 6,35, estado original do menu) para off/ao/bloom/aobloom. Para fixar a hora usei `PreviewHour` por reflexão, só na sessão de teste (o menu fixa 6,35 e sobrepõe `SetHour`).

Diferença em relação ao Off (ruído de animação incluído):

| Cena | Modo | |Δ| médio | % pixels Δ>8 | Δ luminância |
|---|---|---|---|---|
| dia | AO | 2,94 | 9,4 | −1,54 |
| dia | Bloom | 1,93 | 3,6 | +0,12 |
| dia | AO+Bloom | 3,11 | 8,5 | −1,15 |
| noite | AO | 0,88 | 2,2 | −0,66 |
| noite | Bloom | 0,35 | 0,4 | 0,00 |
| noite | AO+Bloom | 1,14 | 2,4 | −0,67 |

Leitura: o AO é o efeito dominante e é visível (escurece encontros de estaca, deque e beirais); o bloom é sutil com os valores iniciais (limiar 0,9), quase nulo à noite. A avaliação estética é do usuário.

## Custo de quadro (inconclusivo)
Janela de 120 quadros por modo: Off 36,22 · AO 36,30 · Bloom 36,28 · AO+Bloom 36,59 ms. O Editor rodou a ~27 fps com vsync, então o número é dominado pelo Editor; só indica que o acréscimo é pequeno (≤ ~0,4 ms). Medir em build de desenvolvimento ou com o Profiler/Frame Debugger antes de qualquer decisão.

## Limitações e pendências
- **Não feito**: validação independente (T018, agente `validator`); redimensionamento da janela; teste no gameplay em movimento (só o menu/câmera do cais foi capturado); câmera experimental da spec 206 via painel F3 (testei ortográfica alterando a câmera por script).
- AO em água e superfícies transparentes não foi avaliado de perto.
- Valores iniciais são hipóteses: AO raio 0,4 m, intensidade 1, bias 0,03, 12 amostras; bloom limiar 0,9, knee 0,5, intensidade 0,6, raio 1,5, 2 iterações.
- Bloom usa prefiltro com 4 taps bilineares (não amostragem em ponto como no plano).

## Atualização — seletor de hora (2026-12-15)
O painel F4 ganhou "Fixar hora" com slider 0–24 h e atalhos 6/9/12/18/22 h. Usa o `PreviewHour` do `CoastalDayNight` e devolve o valor anterior (6,35 no menu) ao soltar. Painel com rolagem para janelas pequenas. Verificado em Play Mode: 12 h (dia), 22 h (noite), 18 h (pôr do sol); capturas `seletor-*.png`. O painel F3 "Debug do jogo" (spec 133/136) já tinha Meio-dia/Meia-noite e hora da ilha.

## Atualização — bloom (2026-12-15)
Com os valores iniciais (limiar 0,9) o bloom quase não aparecia: a cena é LDR e pouco brilhante. Padrões novos: limiar 0,5, intensidade 1, raio 2, 3 iterações. Novo botão **"Só o efeito"** (AO em cinza; bloom sobre preto) para depuração.
Verificado em Play Mode: com limiar 0,02 o bloom desfoca a imagem toda (efeito funciona); **de dia** (12 h, limiar 0,55, intensidade 1,5) o brilho em paredes claras, areia e céu é visível (`bloom2-dia-*.png`); **à noite** mesmo com limiar 0,25 o efeito é mínimo (`bloom2-noite-*.png`), pois quase nada passa do limiar.
Conclusão: o bloom só rende onde há luz acima de ~0,5. Para brilho noturno (lampiões, janelas, espuma) seria preciso materiais emissivos mais fortes ou câmera HDR; fica como hipótese para decisão do usuário.

## Atualização — outros efeitos (2026-12-15)
Adicionados no mesmo shader (14 passes) e no painel F4, como efeitos independentes: **vinheta + correção de cor**, **névoa de profundidade**, **contorno** (1 px, por profundidade e normais) e **profundidade de campo** (desfoque a meia resolução por faixa de distância). Pipeline em etapas: AO → névoa → contorno → DoF → bloom → correção de cor.
Capturas (hora 12, menu do cais; `fx-base/grade/fog/outline/dof/todos.png`) com os padrões *anteriores* de névoa (início 25, fim 90, força 0,7) e DoF (força 1). Os padrões foram suavizados depois (névoa 35/140/0,55; DoF 0,8) e **não** recapturados.
- Vinheta + cor: bordas escurecidas, tom mais quente e saturado — claro.
- Névoa: casas distantes desbotam para o tom do ambiente; no menu estava forte demais (corrigido nos padrões).
- Contorno: linha escura nas bordas do deque e das paredes; sutil com os padrões.
- DoF: deque nítido, vila e mar desfocados — o mais dramático dos efeitos.
- Todos juntos: funciona, mas o conjunto fica carregado; use por efeito.
Verificado: compilação e shader sem mensagens; `Effects.None` remove o buffer (0 buffers), `All` anexa 1; Play Mode limpo sem erros novos. Custo com o Editor a ~19 fps: sem efeitos 51,4 ms, todos 52,1 ms (+0,7 ms; inconclusivo, medir em build).
Observado uma vez: rajada de `NullReferenceException` em `CoastalGrass.LateUpdate` (código existente, `submissions` nulo) durante uma recarga de scripts em Play Mode; não reproduz em Play Mode limpo.
Não verificado: efeitos em movimento no gameplay, câmera experimental perspectiva/ortográfica com os novos efeitos, redimensionamento, noite com os novos efeitos.

## Atualização — filtro pictórico (2026-12-15)
Novo efeito **Filtro pictórico (Kuwahara, 4 quadrantes)** no painel F4 (raio 1–8 px, força 0–1), pass 14 do shader, aplicado logo depois do AO e antes de névoa/contorno. Capturas na vista de exploração (hora 12): `paint-0-base.png`, `paint-1-r3.png`, `paint-2-r6.png`.
- Raio 3: suaviza o tijolo e as texturas, ainda legível; mudança modesta.
- Raio 6: pedras viram manchas com aspecto de pincelada — o efeito "pintado" aparece —, mas **o personagem e detalhes pequenos perdem legibilidade** e as bordas do pavimento ficam borradas.
- Limitação: o filtro age em toda a imagem. Para manter o personagem nítido seria preciso mascarar por camada ou profundidade.
- Custo não medido neste efeito; raio 6 faz 4×(raio+1)² ≈ 196 amostras por pixel (de ~100 no raio 4).
Console: sem erros do filtro. Observado de novo uma rajada de `NullReferenceException` em `CoastalGrass.LateUpdate` ao sair do primeiro Play Mode após recompilar; um Play/Stop seguinte, sem mudanças, saiu limpo. Código preexistente, não relacionado à prova.

## Atualização — caminho "pixel + atmosfera" (2026-12-15)
Três efeitos novos no painel F4, sem borrar a imagem: **Rampa de cor por hora** (passe 15), **Bandas de sombra** (16) e **Contorno de tinta** (17: espessura em pixels inteiros, oscilação por bloco de 4 px, falhas no traço e "boil" a 10 quadros/s). Capturas `ink-*.png` (vista de exploração às 10 h e cais do menu).
- **Tinta sozinha** (`ink-6-tinta-v2.png`): o melhor resultado — linhas escuras irregulares nas casas, janelas e beirais, com falhas, sem tocar na cor nem na nitidez do personagem.
- **Bandas** (`ink-2-bandas.png`): visual gráfico e ilustrado, mas achata a textura da areia e deixa pontilhado onde a luminância cai perto de um limiar; padrão de suavidade subiu para 0,3.
- **Rampa** (`ink-1-rampa.png`): com força 0,45 desbotava as cores; padrão baixou para 0,3. Efeito discreto, mais útil à noite/entardecer.
- **Os três juntos** (`ink-5-combinado-v2.png`): sombras muito escuras, fachadas claras estouradas e cor perdida — passa do ponto. Recomendável usar a tinta sozinha ou com rampa leve.
Console: sem erro novo dos efeitos. Medição de custo não refeita para estes passes.

## Contorno de tinta com fade por distância (ref. Sable) — 2026-12-15
- Novo `_ProofInkFade` (início 20 m, fim 90 m, opacidade mín. 0,1) no passe de tinta; 3 sliders no painel F4 e no "Copiar valores".
- Shader e componente compilam sem erro; Console sem erros após Play limpo (o flood de `CoastalGrass.cs:81` só aparece no primeiro Play após recompilar, pré-existente).
- Evidência: `evidencias/ink-7-fade.png` (com fade) vs `evidencias/ink-7-sem-fade.png` (opacidade mín. 1). Com fade, a vila e a colina ao fundo perdem o traço; o píer segue marcado.
- Não medido: custo em ms; câmera de gameplay isométrica; noite.

## Dithering + paleta limitada (ref. Obra Dinn) — 2026-12-15
- Novo passe 18 `fragDither`: Bayer 8×8, níveis por canal (2–16, padrão 4), bloco 1–4 px, força, mistura "duas tintas" (mono) e opção de ancorar o padrão na cena (desloca o padrão pelo ponto de tela da origem do mundo, em pixels inteiros; exato só para pan em câmera ortográfica).
- Compila sem erro; Console sem erros do nosso código após o Play.
- Evidências: `evidencias/dither-1-cores4.png` (4 níveis, cores) e `evidencias/dither-2-mono-tinta.png` (mono + tinta, 3 níveis).
- Achados: em cores, lê como impressão retrô e preserva a cena; em mono, as sombras viram mancha azul e o contorno de tinta se perde.
- Não verificado: estabilidade em movimento (câmera de gameplay), perspectiva (ancoragem aproximada), custo em ms, noite.

## Dithering — padrões mais sutis (feedback: "muito forte, não dá pra ver nada") — 2026-12-15
- Padrões trocados de níveis 4 / bloco 2 / força 1,0 para **níveis 8 / bloco 1 / força 0,5**. Para o look forte, é só subir os sliders no F4.
- Evidência: `evidencias/dither-3-suave.png` (cena legível, padrão só como textura fina nas sombras e na água).
- Mesmas limitações da seção anterior (movimento, perspectiva, custo, noite).

## Dithering — segundo ajuste (feedback: "no jogo ainda está muito forte") — 2026-12-15
- Padrões agora **níveis 16 / bloco 1 / força 0,3** (eram 8 / 1 / 0,5). Evidência: `evidencias/dither-4-minimo.png` (padrão só visível de perto, nas sombras escuras).
- Limitação: a captura é da câmera do menu. Não rodei na câmera de gameplay, onde o usuário viu o excesso. A causa provável é o tamanho do pixel na tela, o que não confirmei.

## Meio-tom + hachura nas sombras (ref. Spider-Verse / quadrinho) — 2026-12-15
- Novo passe 19 `fragHalftone`: grade de pontos girada 45° cujo raio cresce com a escuridão (limiar de luminância), mais hachura diagonal cruzada nas sombras profundas. Padrão ancorado na cena como o dither (mesmo deslocamento). Roda antes do Grade.
- Padrões: célula 5 px, limiar 0,45, força 0,8, hachura 0,6. Sliders no F4 e em "Copiar valores".
- Compila sem erro; Console sem erros do nosso código após o Play.
- Evidências: `evidencias/halftone-1.png` (sozinho) e `evidencias/halftone-2-com-tinta.png` (com tinta).
- Achados: pontos nas fachadas à sombra, na água e na areia sombreada; com a tinta, o conjunto lê como quadrinho. A hachura quase não aparece, pois poucas áreas passam do limiar de 0,55 de escuridão.
- Não verificado: câmera de gameplay, movimento, custo em ms, noite, legibilidade dos personagens.

## Preset "Rue Valley" (filtros + câmera + escala do personagem) — 2026-12-15
- Botões novos no F4: **Preset Rue Valley** (`ApplyRueValley()`) e **Câmera original** (`RestoreOriginalCamera()`). O preset ajusta os filtros e liga a câmera experimental da spec 206 (reversível) via `CaisCameraRig`.
- **Câmera**: ortográfica, 35,26°/45° (config A da spec 206), **tamanho 5** em vez de 8. Medido no Editor: o personagem (1,84 m) passa de **9,3% para 15,0%** da altura da tela. Os valores de câmera e de escala são hipóteses nossas: o ângulo, o FOV e a proporção da câmera de Rue Valley não são publicados e não foram verificados.
- **Filtros ligados**: AO (0,4), bloom, vinheta + correção de cor (exposição 1,12), névoa 0,35, rampa de cor 0,12, meio-tom (limiar 0,2, força 0,35, hachura 0,7) e tinta (normal 0,55, boil 8 fps, fade 25/100 m). **Desligados**: bandas, contorno por profundidade, Kuwahara, dither e profundidade de campo.
- **Iteração** (evidências `rue-0` a `rue-7` em `evidencias/`): o primeiro ajuste, com bandas, rampa 0,35 e meio-tom 0,35, esmagou a cena e o personagem virou silhueta (`rue-1`). Isolando por partes, as bandas e a rampa forte escureciam e dessaturavam (`rue-5`); tinta + grade + névoa sozinhos ficaram bons (`rue-4`). O resultado final é `rue-7-preset-final.png`.
- Não verificado: noite e outras horas, outras áreas (praia, interior, ruas estreitas), movimento (estabilidade do meio-tom e do boil), custo em ms, legibilidade de rostos de NPCs e UI.
- Observação do ambiente: havia dois processos do Unity abertos no mesmo projeto (PIDs 42825 e 47112); não foram iniciados por mim e não foram alterados. Algumas chamadas do MCP responderam com um assembly desatualizado até forçar a recompilação.

## Preset Rue Valley — cena escura demais para 10h30 (feedback do usuário) — 2026-12-15
- Medido nas capturas (luminância média / p10 das sombras): base sem efeitos **0,40 / 0,23**; preset anterior **0,30 / 0,07** (pretos esmagados, queda de 25%); tentativa com `levantar sombras 0,2` e exposição 1,15 **0,57 / 0,49** (lavado, sem contraste).
- Novo parâmetro de correção de cor **"Levantar sombras"** (`gradeLift`, no F4 e em "Copiar valores"): `rgb += lift·(1−rgb)·(1−lum)`.
- Preset final: lift 0,1, exposição 1,05, contraste 1,08, vinheta 0,3, névoa 0,2, meio-tom 0,25. Medido em `evidencias/rue-9-meio-termo.png` (hora 10,5): **média 0,46 / p10 0,33 / p90 0,62**, mais claro que a base e com contraste preservado. `rue-7` (antes) e `rue-8` (lavado) ficam como comparação.
- Ocorrência do ambiente: a cena `Ilha_Principal` apareceu carregada com 0 objetos no Editor (arquivo no disco intacto, 13,8 MB, sem diff); reabri a cena do disco (`OpenScene`, sem alterações pendentes) e voltou com 18 raízes. Causa não investigada; havia dois processos do Unity no projeto.
- Não verificado: outras horas (entardecer/noite) com o novo lift, outras áreas, movimento, custo em ms.

## Preset Rue Valley — noite escura demais (feedback do usuário) — 2026-12-15
- **Causa**: a correção de cor aplica o contraste com pivô em 0,5. À noite a imagem, antes do acabamento retrô, está bem abaixo disso, e o contraste 1,08 esmagava os pretos (p10 de 0,10 na base para 0,03 só com a correção de cor, `noite-10`). Nenhuma exposição recuperava isso. O meio-tom (limiar 0,2) também escurece quase tudo à noite.
- **Correção**: fator de noite (0..1) calculado da luminância do ambiente (meio-dia ≈ 0,53, 18 h ≈ 0,40, 22 h ≈ 0,38). Com `nightBoost` ligado no preset: pivô do contraste desce de 0,5 para `nightPivot` 0,12; exposição ×(1+0,5); levantar sombras vai de 0,1 (dia) para 0,03 (noite) por interpolação; bloom com limiar menor e intensidade maior. Todos aparecem no F4 ("Reforço à noite (auto)") e em "Copiar valores".
- **Bug meu corrigido no caminho**: `gradeLift` e os ganhos noturnos não entravam na assinatura que decide reconstruir o buffer de comandos, então ajustes ao vivo não surtiam efeito. Isso invalidou as capturas `noite-4` e `noite-5`. Foram adicionados à assinatura.
- **Medido no mesmo ponto às 22 h** (luminância média / p10): base `noite-7` **0,17 / 0,10**; preset com reforço `noite-11` **0,26 / 0,20** (+50%, sem lavar). Às 10h30 o dia ficou **igual** ao anterior (`dia-final-10h30`: 0,459 / 0,333).
- Tentativas descartadas: `noite-2` a `noite-5` (reforço aditivo forte, lavado e enevoado), `noite-8` (levantar sombras 0,16 somado, média 0,42, lavado).
- Limitações: o personagem fica pouco marcado à noite (a tinta é fraca no escuro); só testei às 22 h neste ponto (sem entardecer, sem outro ponto com luz acesa); não medi custo em ms; o meio-tom segue desligado de fato à noite apenas por ser escuro (não há ajuste automático dele).

## Preset Rue Valley — ajustes noturnos a partir das referências — 2026-12-15
- Referências vistas: galeria da RPGFan (capturas 1, 2, 3, 6 e 10 são noturnas). Leitura (não medição): sombras azul-violeta saturadas, poças de luz coloridas (magenta, ciano, âmbar), bloom forte nas luzes, personagem legível por luz local/contorno claro, personagem ~20–25% da altura da tela nas cenas próximas, perspectiva leve em vez de ortografia pura.
- Aplicado ao preset (todos escalam com o fator de noite e aparecem no F4): saturação +25%, rampa violeta +0,35, bloom noturno 0,2, **contorno claro** (a tinta vira luz de borda no escuro, `nightInkLight` 0,6) e **câmera tamanho 4** (era 5; personagem ≈19% da altura em vez de 15%).
- Evidência: `evidencias/noite-12-referencia-rue.png`. Medido no mesmo ponto às 22 h: média 0,27 / p10 0,19 (igual ao ajuste anterior, 0,26 / 0,20; base sem efeitos 0,17 / 0,10), saturação média 0,53 (base 0,78).
- Achado: os postes de luz do cais **não emitem luz** à noite; o ganho que falta é de iluminação de cena, não de filtro. Pedido do usuário (mais postes e pontos de luz externos) registrado como nova entrega, fora desta spec.
- Não verificado: dia com a câmera tamanho 4 (a média não deve mudar, só o enquadramento); entardecer; ponto com luzes acesas; custo em ms.
- Ocorrência: `CoastalDayNight.ApplyLighting` (linha 151, `Palettes[index]`, arquivo não alterado por mim) lançou `IndexOutOfRangeException` em enxurrada (cerca de 1.870 no contador da sessão) por volta de 20:45; causa não determinada; ocorre quando a hora visual sai de 0–24. Não corrigido.

## Diagnóstico: "o jogo está sempre escuro e sem detalhes" vs Rue Valley — 2026-12-15
- **Método**: métricas calculadas em recortes das capturas (referências de Rue Valley vistas na galeria da RPGFan, analisadas só localmente e sem guardá-las no projeto) e nas nossas capturas sem filtros. Luminância média, razão realce/sombra (p99/p10), variedade de matiz (entropia 0..1 ponderada por saturação×valor), % de pixels claros (>0,45) e detalhe (gradiente médio).
- **Achado 1: não é só brilho.** À noite a luminância média de Rue Valley (0,14–0,25) é igual ou **menor** que a do Freyja (0,17–0,21); de dia também (0,33–0,36 contra 0,40). O que muda é a **faixa dinâmica e a cor**: razão p99/p10 de **7,6–11,1** em Rue Valley contra **2,7** no Freyja sem luzes (4,5 com janelas acesas); variedade de matiz **0,63–0,65** (cenas com várias luzes) contra **0,29**; pixels claros 2–7% contra 0,2%.
- **Achado 2: o preset noturno piorou isso.** Com o "levantar sombras" a razão caiu para 2,1 e a variedade de matiz para 0,21, ou seja, a imagem ficou mais plana. Filtros não criam luz; o ganho de exposição e de sombras achata. Recomendação: reduzir o reforço noturno do preset assim que houver luzes de cena (não removido ainda).
- **Teste em Play Mode, sem salvar nada** (`evidencias/luz-0-antes-camera4.png` e `luz-1-depois-camera4.png`, câmera tamanho 4, 22 h, sem filtros): 3 luzes pontuais criadas em memória perto do jogador (2 âmbar com alcance 14 e intensidade 2,2–2,4, 1 ciano com alcance 9 e intensidade 1,4, sem sombra). Resultado: média 0,15 → 0,30; razão p99/p10 2,3 → 3,5; variedade de matiz **0,28 → 0,64** (Rue Valley 0,63–0,65); pixels claros 0 → 7,5% (bar de Rue Valley 6,9%); detalhe do piso, flores e personagem passam a aparecer. A razão p99/p10 (3,5) ainda fica abaixo da de Rue Valley (7–11), porque o nosso ambiente é claro demais: o próximo passo seria escurecer o ambiente noturno junto com as luzes.
- **Rosto do personagem**: com a luz, o personagem passa a mostrar pele, cabelo, mochila e botas, mas a cabeça tem só ~10 px de largura (câmera tamanho 4 ≈ 19% da altura da tela) e as feições não aparecem. Para ver o rosto como nas referências, o personagem precisa ficar maior na tela (provavelmente 25%+ da altura, câmera em tamanho ~3) e a textura/malha do rosto precisa suportar isso; ambos não foram testados nem verificados nos assets.
- As luzes do teste foram criadas em um `GameObject` temporário e descartadas ao sair do Play; nenhuma cena ou prefab foi alterado.

## Preset Rue Valley priorizando detalhe — 2026-12-15
- Pedido: "quero que dê pra ver mais detalhes, tira os efeitos que estão tirando o detalhe".
- Medição na mesma cena (10 h 30, câmera tamanho 4, `evidencias/detalhe-*.png`), em % do jogo sem efeitos (bordas = gradiente médio; nitidez = variância do laplaciano; contraste local em blocos de 8 px):
  - preset antigo (AO, bloom, grade, névoa, rampa, halftone, tinta): bordas 85%, nitidez 67%, contraste local 82%;
  - tirar só halftone, só rampa ou só névoa não resolve (81–85% de bordas, ±2 pontos); só o Grade antigo já dava 75%;
  - **o véu vinha do conjunto**: levantar sombras (0,1), vinheta 0,3, névoa, rampa e halftone sobre superfícies lisas.
- Nova configuração (v3): efeitos AO, Bloom, Grade e Tinta; levantar sombras 0,05, vinheta 0,1, contraste 1,10, exposição 1,12, AO 0,35, tinta de 1 px com força 0,8. Resultado: média 0,42 (original 0,40), sombras p5 0,21 (igual ao original), bordas 106%, nitidez 98%, contraste local 106%. Uma variante mais dura (contraste 1,15, lift 0,02) chegou a 139% de bordas, mas esmagou as sombras (p5 0,04) e foi descartada.
- Consequência: sem a rampa, o violeta noturno do commit anterior (`nightRamp`) deixa de agir; o reforço noturno de saturação, exposição, bloom e contorno claro continua. O halftone, a névoa e a rampa seguem no painel F4.
- Não verificado: à noite com esta configuração, movimento, interiores. Nitidez real (sharpen) não foi adicionada: ficou como próxima opção.

## Linhas claras ("fantasma") à noite — 2026-12-15
- Queixa: de noite o personagem aparecia com linhas brancas, como um fantasma. Causa: o **contorno claro noturno** (`nightInkLight`, 0,6) que eu adicionei no ajuste anterior, que troca a tinta escura por uma linha clara em toda borda detectada. `evidencias/noite-13-fantasma-contorno-claro-0.6.png` mostra as pernas e o corpo do personagem com esse traço.
- Rue Valley: essa decisão foi minha leitura de uma captura (personagem legível por luz local), não algo confirmado. Não verifiquei que o jogo tenha linha clara em volta dos personagens, então não deve ser tratado como fato.
- Correção: padrão de `nightInkLight` agora 0 (slider no F4 continua). Compila sem erro. **Não consegui capturar o resultado final**: o Unity é compartilhado com a sessão da spec 209, que está editando `Ilha_Principal.unity` e voltou a cena para a câmera de abertura durante o teste.

## Preset Rue Valley: luzes definidas, noite legível, tudo nítido — 2026-12-15
- Critério do usuário: luzes nítidas, noite não muito escura, personagens e cenário nítidos. Criação de efeitos novos autorizada.
- Referências: galeria da RPGFan (capturas 1, 2, 3, 4, 6, 10). Leitura visual: sombra azul-violeta, poça de luz colorida, só o núcleo da fonte quase branco.
- **Causa 1**: `VillageNightLights` lia `clock.Hour` e o F4 muda `PreviewHour`; "Fixar hora" mostrava a noite com os lampiões apagados. Agora usa `CoastalDayNight.VisualHour`. O mesmo ajuste limita o índice da paleta (provável origem do `IndexOutOfRange` em 24 h; não reproduzi o erro original).
- **Causa 2**: o acabamento retrô roda depois dos filtros, em espaço linear, e soma azul e grão às sombras. `_FreyjaCleanFinish` o neutraliza só com o preset ligado (padrão 0 = imagem de antes).
- **Efeitos novos (F4)**: Tom nítido (passe 20), Nitidez de 1 px sem halo (21), Luz dos personagens (direcional por SH, camada 31 só em execução, só à noite) e HDR para o bloom. O Grade antigo saiu do preset.
- Medido no cais, 22 h, sem filtros → preset: média 0,33 → 0,38; p10 0,14 → 0,21; pixels estourados 0%; gradiente mediano (grão em áreas lisas) 0,0087 → 0,0012.
- Verificado em Play Mode: 10h30, 18 h e 22 h; cais, vila e praia; ao desligar, HDR, camadas, buffer e acabamento voltam ao original; Console sem erros.
- Evidências: `nitido-*.png` (vila e entardecer com luz dos personagens 1,6; o preset ficou em 1,2).
- Não verificado: personagem andando, interiores, mina, diálogos, custo em ms.
