# Tarefas — acesso ao mirante

## Preparação
- [X] T001 Confirmar branch e cena principal em `specs/198-degrau-mirante/plan.md` (Editor correto, cena limpa e fora de Play Mode).
- [ ] T002 Medir colisores e perfil inicial e investigar origem em `specs/198-degrau-mirante/research.md`.

## US1 — Acesso contínuo ao mirante
- [X] T003 [US1] Corrigir fonte em `Freyja/Assets/_Project/Editor/Terrain174/BuildTerrain174.cs` ou `specs/174-terreno-ilha-v3/layout.json` conforme diagnóstico. Corredor com proteção de lotes e menu de atualização localizada.
- [X] T004 [US1] Aplicar alteração localizada à cena `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity` preservando os demais elementos. Atualizado o `Terrain174.asset` já referenciado, sem alterar a cena ou GUID; 985 amostras, x 5,27–18,16 e z 37,05–51,01. Uma segunda aplicação manteve SHA-256 `be9a6ec039bdd1939b1cef65231d4e8d8420061bb4b93b452d39d44bb28bab02`.
- [ ] T005 [US1] Medir acesso e 21 lotes e largo, e testar percurso a pé em Play Mode; registrar evidência em `specs/198-degrau-mirante/`.

## Finalização
- [X] T006 Verificar compilação e Console e registrar limitações em `specs/198-degrau-mirante/tasks.md`. Recompilação no Editor: zero erros e avisos de compilação; Console ao final: zero erros, dois avisos. Editor fora de Play Mode.

Dependências: T001 → T002 → T003 → T004 → T005 → T006. A entrega é uma única história, validada pelo acesso completo e pelas medições.

Estado: perfil por raio de (12; 44) a (10; 50), 27 pontos a cada 0,2433 m: variação máxima 0,1395 m, todos no terreno v3. Comparação com backup do asset, 25 amostras por lote e largo: diferença máxima zero. A planicidade absoluta anterior não atende 0,10 m em todos os lotes nessa grade (por exemplo, Venda 1,773 m e largo 0,749 m); a mudança preservou esses valores e não há base para afirmar o aceite absoluto.

O primeiro corredor falhou no trecho real (14,5; 45,5) → (10,5; 47,5), com variação de 0,4047 m por 0,2485 m. Após ampliar o corredor, raios nos dois segmentos de `rota_fundos` mediram máximos de 0,0967 m e 0,0892 m, com passos de 0,2404 m e 0,2485 m; o eixo inicial ficou em 0,1395 m por 0,2433 m. As amostras estão em `evidencias/perfis-raios.txt`.

Novo percurso pelos vértices reais, com `CaisPlayerController`, sessão e câmera reais e Gamepad simulado: 43,7 s, 16/16 pontos, posição final (410,38; 25,54; 49,08), zero travadas detectadas em janelas de três segundos e zero recuperações. Em amostras de 0,25 s, houve zero recuos superiores a 0,08 m (máximo observado 0 m) e zero quedas superiores a 0,35 m (máximo 0,001 m). Script e resultado em `evidencias/teste-percurso-instrumentado.cs` e `evidencias/teste-percurso-instrumentado-resultado.txt`; câmera real em `evidencias/mirante-camera.png`. Os limiares e intervalos delimitam o que esse teste consegue detectar. T005 permanece aberta pela planicidade absoluta preexistente; T002, pela origem histórica específica indeterminada. A reconstrução completa da ilha não foi executada, para preservar as alterações posteriores; a atualização localizada foi verificada como idempotente.
