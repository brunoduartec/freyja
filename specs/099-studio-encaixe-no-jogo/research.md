# Pesquisa · Freyja Studio R2

## Estado da base

**Decisão.** Executar a R2 na `main`, depois de integrar a atividade 097, a prova e o código R1 da 098, e a spec 099. A cena e os arquivos de jogo estão sob `Freyja/Assets/_Project/`. Os GLBs e o documento local estão presentes no diretório ignorado do viewer.

**Evidência.** O `NpcUnityActivityPorts` da base usa `activityPropHand` compartilhado para os props comuns e mantém posição, Euler e escala do balde em campos específicos. A receita `collect_water` usa `equip_prop` e `unequip_prop`. A prova R1 persiste `bone.semanticId` e `bone.nodePath`, mas só exportava `RightHand`; o exportador R2 está sendo ampliado e ainda depende de export real no Editor para confirmar a mão esquerda.

**Decisão de mão.** O exportador deve incluir as mãos Humanoid resolvidas para o Avatar, e o viewer oferece apenas as opções presentes no manifesto. Isso evita montar um caminho esquerdo por substituição textual e detecta rigs sem mão compatível.

## Reuso no serviço

**Decisão.** Estender o documento de encaixe e a validação já existente em `Tools/FreyjaStudioProof/server.mjs`. Preservar `ETag`, `If-Match`, `If-None-Match`, validação de GUID/file ID e a raiz local. O mesmo contrato atende UI e cliente programático.

**Alternativa avaliada.** Criar um serviço novo ou novo esquema de armazenamento. Rejeitado porque a R1 já grava atomicamente um documento JSON local com revisão concorrente e a R2 usa um único encaixe.

## Aplicação no Unity

**Decisão.** Manter a seleção de mão e TRS do balde em configuração própria de `collect_water`. Adicionar uma ação de Editor que valida revisão, destino, Avatar, mão e valores antes de modificar a configuração. Usar Undo e exibir antes/depois. Reaplicar a mesma revisão é no-op.

**Alternativa avaliada.** Alterar `activityPropHand` compartilhado. Rejeitado porque a pesca e outros props usam essa configuração.

## Validação

**Decisão.** Usar testes determinísticos existentes do simulador para o ciclo da atividade e testes Unity Edit Mode/Play Mode para binding, reversão e execução nas duas mãos. Verificar a cena principal no Unity 6000.3.25f1. Os GLBs da prévia não são reimportados como assets de runtime.

**Risco delimitado.** A seleção de mão esquerda depende do Avatar Humanoid real. A ação do Editor deve apresentar erro específico se `GetBoneTransform(LeftHand)` não resolver. As permissões do clip de pesca e sua distribuição permanecem restritas ao uso local já descrito na R1.
