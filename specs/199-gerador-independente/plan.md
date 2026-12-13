# Plano — gerador independente da ilha antiga

## Contexto e constituição
Unity 6000.3.25f1, Built-in, C# e JSON existente; cena principal e assets próprios em `Freyja/Assets/_Project/`. A mudança preserva a direção visual, referências e GUIDs. O Editor via MCP será usado para extrair e validar assets. A cena principal não deve ser salva alterada.

## Implementação
1. Confirmar projeto, estado do Editor e gerar referência em cópia protegida, preservando assets do terreno e relatório anteriores.
2. Extrair dados da ilha antiga em prefabs/presets e referências de assets; registrar poses relativas no layout.
3. Substituir leituras de cena antiga no gerador, mantendo parâmetros e comportamento. Preservar buscas da própria raiz v3 quando necessárias.
4. Em cópia da cena sem raízes antigas, gerar e comparar com referência: contagens, posições, materiais e relatório; repetir para verificar determinismo. Conferir compilação e Console no Editor, preservando a cena principal.
5. Registrar evidências e limitações, revisar diff, integrar à main apenas após aceite técnico completo.

## Riscos
Geração pode sobrescrever TerrainData e relatório compartilhados mesmo em cena copiada: fazer backup e restaurar ou isolar esses arquivos. Prefabs podem perder referências de cena; verificar referências e transformações. Comparação deve detectar divergências além de contagens.
