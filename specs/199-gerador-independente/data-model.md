# Dados — gerador independente

- Layout da ilha: posições, rotações e referências dos elementos, inclusive poses relativas aos lotes e píer.
- Assets de origem: TerrainLayers, material, prefabs de barcos, luminárias e anexos; referências estáveis com seus metadados Unity.
- Presets: parâmetros serializados de grama e iluminação originalmente lidos da cena antiga.
- Saída: hierarquia v3, terreno e relatório determinísticos; nenhuma referência de geração deve depender das raízes antigas.
