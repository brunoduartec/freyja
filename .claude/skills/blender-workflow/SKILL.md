---
name: blender-workflow
description: Uso econômico do Blender MCP/CLI no Freyja: consultas compactas e scripts bpy em lote com retorno JSON mínimo. Acionar ao inspecionar ou alterar a cena Blender ou preparar assets.
---
Complementa `freyja-blender-export` (pipeline de export). Servidor `blender` em `.mcp.json` (mesmo `blender-mcp` do Codex, bridge `localhost:9876`).

1. Confirme arquivo e cena abertos antes de agir; se o Blender não estiver conectado, não invente resultados: reporte e siga com o que for independente.
2. Consulte só objetos relevantes: nome, tipo, transforms, dimensões, materiais, contagens de vértices/faces, bounding box. Nunca serialize vértices, faces, UVs, node trees, ossos ou a cena inteira.
3. Operações relacionadas em um único script bpy, com pré-condições e erro por item; retorne JSON compacto, p.ex. `{"status":"ok","processed":24,"modified":21,"skipped":3,"errors":[]}`. Evite `print` de estruturas grandes.
4. Trabalho independente da sessão visual: `blender -b <arquivo> --python <script>` em modo background, sem sobrescrever `.blend` com alterações não salvas nem duplicar o processo da bridge.
5. Valide escala, origem/pivô, orientação, topologia, materiais, nomes e export conforme o pipeline Unity. Não aplique transforms nem altere rig/animações indiscriminadamente; confirme caminho antes de salvar/exportar e preserve a fonte em `Source/Blender/`.
6. Render/screenshot só quando necessário, uma perspectiva. Sem geração paga (Tripo, Hyper3D etc.) sem autorização expressa.
