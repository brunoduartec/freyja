# Separar modelos e criar prefabs

**Branch**: `199-separar-modelos-prefabs`  
**Data**: 2026-12-12  
**Estado**: proposta para aprovação

## Cenários e testes

### P1 — Objetos individuais utilizáveis

Como criador de cenários, quero cada objeto identificado no inventário como um prefab independente, para poder posicioná-lo e reutilizá-lo no jogo.

**Aceite**: para cada item separável dos modelos `existente-1.glb` a `existente-20.glb`, existe um prefab identificável, com geometria e materiais visíveis, orientação coerente e pivô utilizável. Cada prefab pode ser aberto individualmente no editor.

### P2 — Rastreabilidade e revisão

Como responsável pelo inventário, quero identificar a origem e o estado de cada objeto e revisar a aparência dos resultados.

**Aceite**: o inventário aponta para os resultados e distingue itens prontos, ausentes e itens cuja separação exige intervenção; há imagens de revisão dos objetos entregues.

### Casos de borda

- Geometria fundida ou fragmentada: separar e corrigir quando possível; registrar itens danificados ou impossíveis de isolar sem apresentá-los como concluídos.
- Objeto ausente ou diferente da referência: registrar a divergência e manter o item pendente.
- Partes de um mesmo objeto e texturas compartilhadas: preservar a integridade visual e as dependências do prefab.

## Requisitos

- **FR-001**: Examinar os 20 modelos recebidos e associar seus itens às linhas correspondentes do inventário.
- **FR-002**: Separar cada objeto aproveitável e produzir um prefab individual, preservando a estética, materiais e orientação adequados.
- **FR-003**: Preservar os arquivos de origem; manter fontes editáveis e os artefatos do projeto nos locais apropriados.
- **FR-004**: Usar geometria e texturas adequadas ao jogo, sem impor perda de qualidade arbitrária; registrar contagens e limitações relevantes.
- **FR-005**: Registrar no inventário o caminho e o estado de cada item, sem marcar como pronto um item ausente ou com problemas impeditivos.
- **FR-006**: Validar importação, materiais e apresentação no editor e fornecer imagens de revisão. Não modificar o cenário existente nesta entrega.

### Entidades

- **Modelo de origem**: arquivo recebido contendo um ou mais objetos.
- **Item**: entrada de inventário associada a um objeto esperado e sua origem.
- **Prefab**: objeto reutilizável individual, com suas dependências e estado de revisão.

## Critérios de sucesso

- **SC-001**: 100% das entradas dos 20 modelos foram analisadas e têm resultado ou impedimento documentado.
- **SC-002**: Cada item marcado como pronto possui um prefab individual que abre com geometria e materiais visíveis.
- **SC-003**: Os originais permanecem intactos e há imagens que permitam revisar todos os itens entregues.

## Premissas

- O pedido abrange os 20 arquivos `existente-1.glb` a `existente-20.glb` relacionados na planilha; itens em uso sem modelo nesses arquivos ficam fora do escopo.
- A criação dos prefabs não implica substituir instâncias nem posicionar os itens no cenário.
- Nenhuma geração Tripo adicional é necessária.
