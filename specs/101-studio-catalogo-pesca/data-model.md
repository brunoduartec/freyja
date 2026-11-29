# Modelo de dados · Freyja Studio R4

| Entidade | Campos e relações | Invariantes |
|---|---|---|
| Amostra do catálogo | `id` fixo `collect_water` ou `fish`, rótulos de personagem/clip/prop, identidade dos assets, mãos compatíveis, estado, referências faltantes e apontador para o manifesto disponível. | Um item por id. O rótulo renomeado mantém a identidade. Referência faltante, incompatível ou sem permissão tem diagnóstico. |
| Geração da amostra | Manifesto com `generationId`, rig, clips autorizados, ossos, prop, caminhos e hashes de seus GLBs. | Publicada como unidade. A chave do asset preserva GUID e ID local decimal em strings. O índice nunca aponta para uma publicação parcial. |
| Documento | `schemaVersion` existente, `id`, `revision`, `generationId`, referências de personagem, clip e prop, mão semântica e caminho do osso, TRS local e baseline. | Id fixo por amostra. TRS finito, quaternion normalizado, escala positiva. O mesmo arquivo de balde permanece no lugar. ETag deriva dos bytes do arquivo e só governa aquele documento. |
| Vínculo de jogo | Cena, NPC, atividade, GlobalObjectId, prefab, mão, TRS, revisão e hash aplicado. | A coleta preserva seus campos. A pesca só usa o novo prop quando seu binding explícito existe. A observação de aplicação verifica identidade, atividade, revisão e hash. |
| Estado da sessão | Amostra ativa, documento salvo, rascunho, ETag, histórico, geração validada e estado de carregamento. | A troca pede decisão em rascunho sujo. Polling, captura e respostas de carregamento são associados à amostra que os iniciou. |
| Captura | Document ID, revisão salva ou hash do rascunho, geração, clip, instante, câmera, dimensões, PNG e hash. | A captura se refere à amostra que originou o pedido e usa o fluxo da R3. |

## Estados e transições

- **Amostra pronta.** Referências e integridade válidas. Pode editar, salvar e aplicar conforme a revisão.
- **Referência indisponível.** Uma falha é identificada por amostra. O documento continua legível e o rascunho fica disponível. Gravação, captura e aplicação dessa amostra exigem recuperar as referências.
- **Documento de geração anterior.** Reabrir com os mesmos valores e mostrar o aviso. Validar novamente identidade de rig, prop, clip e osso. Mediante confirmação, preparar a revisão sobre a nova geração e gravar com ETag. Uma referência realmente substituída exige remapeamento explícito.
- **Conflito.** Uma revisão externa no mesmo documento exige reler ou rebasear o rascunho. Uma revisão da outra amostra não causa conflito.
- **Aplicado.** Somente a observação válida da atividade selecionada para o documento, revisão e geração atuais pode confirmar. Uma revisão anterior observada pode aparecer como histórico. O selo exige confirmação da revisão atual.
