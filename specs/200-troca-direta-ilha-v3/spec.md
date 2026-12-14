# Troca direta de objetos na ilha nova

**Branch**: `200-troca-direta-ilha-v3`  
**Estado**: proposta para aprovação  
**Data**: 2026-12-12

## Objetivo

Fazer uma primeira passada rápida de substituição dos objetos procedurais pelos prefabs existentes, exclusivamente na ilha nova, aproveitando as posições e orientações já montadas. Ajustes finos de composição ficam para uma revisão posterior.

## Cenário e aceite

Dada uma instância procedural na hierarquia `Ilha v3 — teste` com correspondente identificável e disponível, substituir sua aparência pelo prefab correspondente no mesmo local e orientação, mantendo dimensões compatíveis, função, interações e demais referências necessárias. Revisar apenas problemas evidentes que impeçam a troca ou o funcionamento, sem reposicionar manualmente cada objeto.

## Requisitos

- **R01**: Inventariar instâncias reais da ilha v3 e associar aos prefabs individuais usando evidências dos arquivos e da cena; não confiar apenas em nomes ou contagens históricas.
- **R02**: Substituir em lote as correspondências inequívocas, conservando posição, orientação, escala aparente e hierarquia adequada. Registrar exceções de pivô ou escala que não possam ser tratadas de forma confiável.
- **R03**: Manter lógica, colisões e referências de interação necessárias; não alterar a ilha antiga. Não sobrescrever assets de origem compartilhados.
- **R04**: Preservar objetos finais já aprovados, salvo correspondência clara com o objetivo de substituição; não acrescentar objetos sem instância correspondente.
- **R05**: Tratar pisos, paredes, escadas, divisórias e outras peças estruturais como exceções até confirmar encaixe e circulação; não sacrificar geometria funcional por uma troca cega.
- **R06**: Deixar sem troca e registrar itens ausentes ou ambíguos, incluindo a poça INT-153, sem marcá-los como instalados.
- **R07**: Atualizar o inventário com quantidades e locais realmente alterados, pendências e capturas representativas; verificar visualmente em câmera de jogo, Console e Play Mode.
- **R08**: Delegar tarefas apropriadas a subagentes `gpt-6-luna`, preservando coordenação e evitando edições simultâneas conflitantes na mesma cena.

## Critérios de sucesso

- Todas as correspondências inequívocas e elegíveis identificadas na ilha v3 são substituídas ou têm impedimento registrado.
- 100% das substituições permanecem dentro da ilha nova, com localização e função preservadas na primeira passada.
- A planilha registra quantidades reais e pendências. Há imagens de revisão e verificação de percurso funcional; ajustes finos posteriores são separados desta entrega.

## Casos de borda

- Prefab novo com pivô, escala ou orientação diferente: correção objetiva para preservar o encaixe; se não for confiável, registrar pendência.
- Item aninhado em prefab ou com componentes de interação: preservar referências e componentes, sem alterar o asset original globalmente.
- Vários objetos correspondem ao mesmo nome: confirmar pela origem e contexto antes de substituir.
- Modelo ausente ou visual já aprovado: manter e registrar; não gerar modelos ou gastar créditos.
