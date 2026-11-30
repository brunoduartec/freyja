# Guia de validação · Fundação de ações

Este guia descreve verificações futuras; nada aqui foi executado nesta fase.

1. Confirmar branch, alterações locais de outras entregas e Unity 6000.3.25f1; verificar conexão por `Tools/MCP/README.md`. Escolher rig e clip real compatíveis e registrar origem, GUID, local file ID, geração e licença no relatório. Usar raiz isolada para os testes de serviço.
2. Em `Tools/FreyjaStudioProof/`, executar `npm test` após implementação. Criar ação pela API, ler ETag, atualizar com `If-Match`, reiniciar, reler e exportar revisão. Em paralelo tentar duas atualizações com mesmo ETag: uma vence; repetir com IDs distintos. Verificar erro de schema, ID duplicado, referência e geração inválidos, edição externa e preservação de dados.
3. No Unity, executar compilação, consultar Console e rodar testes Edit Mode do importador. Validar diff, confirmação, aplicação, segunda importação sem duplicação, Undo/rollback, destino alterado e referência ausente.
4. Em Play Mode, executar ação de um clip no NPC fixture; registrar estado anterior, início, conclusão, cancelamento durante clip, falha e desativação. Confirmar restauração de Animator e recursos, além de uma atividade legada. Não persistir mudanças temporárias na cena principal.
5. Comprovar que um Player/build ou teste específico fora do Editor carrega e usa a referência serializada ao clip original, sem `AssetDatabase`; guardar comando, logs, asset e resultado. Se não houver ambiente, marcar gate bloqueado, não aprovado.
6. Registrar evidências, versões, ações testadas, falhas e limitações em `report.md`, atualizar `tasks.md` com o que realmente passou e preservar alterações de outras entregas. Revisar a spec seguinte somente após avaliação desta entrega.
