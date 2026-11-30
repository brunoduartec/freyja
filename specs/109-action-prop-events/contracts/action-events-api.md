# Contrato da API: Ação com prop e eventos

## Versões e operações

- API permanece `/api/actions`; endpoints existentes de criar, validar, ler, atualizar por `If-Match` e exportar são reutilizados.
- **v1** conserva exatamente um segmento; **v2** conserva sequência sem prop/eventos; **v3** define sequência com prop opcional e eventos. Escrita/leitura não converte versões silenciosamente.
- `POST /api/actions` e `PUT /api/actions/{id}` validam o documento integral, catálogo e referências antes da gravação atômica.
- `POST /api/actions/validate` executa as mesmas regras sem escrever.
- `GET /api/actions/{id}` retorna documento completo e ETag atual.
- `PUT` exige `If-Match`; revisão obsoleta retorna `412` com revisão atual e preserva documento e rascunho.
- `GET /api/actions/{id}/export?revision={revision}` exporta apenas revisão atual após validar cada clip e o prop referenciado.

## Validação v3

1. Validar campos conhecidos, versão, identidade/revisão, rig e segmentos conforme a v2 aceita.
2. `prop` é `null` ou um único objeto com UUID, referência GUID/localFileId, anchor e fit válidos.
3. Prop deve existir como item `prop` `ready` da geração corrente e sua identidade original deve coincidir com o catálogo; o rig/anchor precisa resolver contra a assinatura da ação.
4. Sem prop, `events` deve ser vazio. Com prop, aceitar exatamente um `attach` e um `detach`, cada um com ID único e `propInstanceId` igual ao da instância.
5. Ambos os eventos devem referenciar segmento existente e tempo local finito dentro de sua duração. `attach` deve preceder `detach` no tempo global; tempos globais duplicados são rejeitados.
6. Segmentos, referências, ordem, prop, fit e eventos integram a revisão canônica. Reordenar segmentos recalcula tempo global, mantendo os eventos associados por ID de segmento.
7. Erros identificam campo e causa; referência obsoleta, evento inválido, exportação falha ou conflito nunca substituem a última revisão válida.

## Identidade e armazenamento

- GUID/local file ID permanecem strings; nomes e caminhos são rótulos, não identidades.
- Usar revisão SHA-256/ETag e persistência atômica já empregadas na API de ações.
- Não aceitar caminho absoluto, `previewPath` ou prefab escolhido pelo browser como referência de gameplay. O serviço valida identidade no catálogo publicado; Unity resolve o asset original no Editor.
- Regras de autenticação local, contenção de raiz, writer por raiz e status de erro da API atual continuam valendo.
