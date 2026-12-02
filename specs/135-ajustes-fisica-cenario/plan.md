# Plano: ajustes de cenário e colisão

**Branch**: `135-ajustes-fisica-cenario` | **Spec**: [spec.md](spec.md)

## Resumo

Investigar os objetos e sistemas existentes na cena principal; corrigir escala, posicionamento e colisões no menor escopo necessário. Verificar a geometria de apoio e o movimento real dos personagens no Editor.

## Contexto técnico

Unity 6000.3.25f1, Built-in, C# e cena `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`. Preservar assets, GUIDs, pacotes, diálogos e navegação. Testar em Play Mode, com câmera real e observação lateral; checar compilação e Console quando houver alterações de código.

## Constituição

A entrega respeita as decisões do GDD e a direção visual; usa a cena e ferramentas do projeto, preserva a distinção entre relato e diagnóstico e registra evidências e limitações. Verificação após design: sem exceções identificadas.

## Estrutura

- `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`: objetos e cena.
- `Freyja/Assets/_Project/`: prefabs e scripts existentes afetados conforme diagnóstico.
- `specs/135-ajustes-fisica-cenario/`: especificação, plano, tarefas e evidências.

## Estratégia

Identificar componentes e causas antes de escolher correções; ajustar objetos estáticos e superfície conforme geometria visível; compatibilizar colisão de personagens com movimentação e interação existentes. Não adicionar dependências. Validar cada fluxo e registrar resultados antes da integração.
