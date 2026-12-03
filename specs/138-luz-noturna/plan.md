# Plano — Iluminação noturna da ilha

**Spec**: [spec.md](spec.md) · **Branch**: `138-luz-noturna`

## Contexto
Unity 6000.3.25f1, Built-in, cena principal `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`. `CoastalDayNight` controla paleta ambiente e relógio; `VillageNightLights` interpola fontes existentes ao anoitecer e amanhecer. Há trabalho prévio integrado e um erro preexistente de NPC no Console. Sem novas dependências, mudanças de modelos ou de mecânica.

## Solução e constituição
Primeiro capturar linha de base em três locais com câmera real, hora e visual consistentes. Identificar fontes e geometria plausíveis; acrescentar cinco ou mais luzes noturnas distribuídas nos percursos e conectá-las ao ciclo existente. Aumentar moderadamente iluminação ambiente noturna sem modificar a paleta diurna; preservar transições. Ajustar dentro da cena por API do Editor, preservando GUIDs. Cuidado com limite de luzes Built-in e iluminação de grama customizada; medir comportamento e observar desempenho no trecho. A constituição mantém pixelização, legibilidade e referências existentes.

## Validação
Play Mode com câmera de jogo: antes/depois nos mesmos três locais e hora, verificar piso, obstáculos, rosto, pista, andar, crepúsculo, noite e dia; medir tempos ou FPS comparáveis e registrar limitações. Compilação, Console e restauração do estado do Editor. Avaliação independente e integração à main apenas após validação concluída. Não há contratos externos.
