# Relatório · Referência de escala para props

## Entrega

A tabela está em **Freyja → Studio Proof → Export sample**, seção **Escala dos props**. O Unity mede os modelos em relação à raiz de preparo. A coluna **% de Ivo** divide a maior dimensão final pela altura do personagem em pose de referência. O fator salvo usa GUID e ID local do modelo.

A preparação produz um prefab de raiz neutra e um GLB com a mesma hierarquia visual. A escala de preparo é interna ao prefab. Um encaixe pode aplicar seu TRS na raiz de forma independente. O exportador avulso e o da R4 compartilham a política de visibilidade e de material neutro temporário.

## Medições no Unity 6000.3.25f1

| Prop de teste | Origem X/Y/Z | Fator de demonstração | Prefab e GLB finais X/Y/Z |
| --- | --- | --- | --- |
| Balde | 0,14861 / 0,14167 / 0,19843 | 0,5× | 0,07431 / 0,07084 / 0,09922 |
| Vara | 0,48633 / 0,22481 / 0,75000 | 0,015× | 0,00729 / 0,00337 / 0,01125 |
| Terceiro modelo após editar a geometria | 2 / 2 / 2 | 2× | 4 / 4 / 4 |

Valores em unidades Unity. Os limites foram lidos dos vértices do GLB com a hierarquia aplicada e conferidos com tolerância de 1% por eixo. A comparação usou 1,77 unidade Unity como altura de Ivo. Os fatores são exemplos das cópias de validação.

## Verificações

- Inspeção da janela real do Unity com os dois props, medidas legíveis e fator padrão. [Captura local](../../../Tools/FreyjaStudioProof/previews/prop-scale-table.png)
- Reabertura do registro após guardar fatores do balde e da vara. Nova exportação do balde repetiu as mesmas dimensões com o fator salvo. O terceiro modelo começou em 1×, recuperou seu fator após renomear e atualizou as medidas após mudança da geometria.
- Prefab vazio e fatores zero, negativo e não finitos foram rejeitados. A malha sem material exportou com volume correto e o prefab conservou o material de origem. A geometria `EditorOnly` ficou fora da medição. Colisão no destino preservou o GLB concorrente e removeu o prefab parcial e o arquivo temporário.
- A variante da vara foi exportada pelo catálogo R4 em raiz descartável. O documento anterior de pesca retornou HTTP 409 por geração incompatível e o da água continuou válido. Após arquivar o documento da cópia, a abertura direta criou o rascunho correto de pesca. Ivo e a vara foram vistos em contexto, o gizmo alterou X para 2,0756628343 e o novo encaixe reabriu com esse valor.
- Compilação final do Unity em modo de edição passou com zero erros e avisos de compilação. O Console ficou sem erros novos nessa validação e a cena principal continuou limpa. Uma recompilação anterior durante Play Mode disparou `NullReferenceException` em `CoastalGrass.LateUpdate`. As ocorrências cessaram ao sair do Play Mode. Este componente está fora da alteração.
- `npm test` passou 16/16. `node --check` e `git diff --check` passaram.

## Integração

Entrega integrada por fast-forward local à `main`. Os perfis e derivados de demonstração foram gerados em destinos descartáveis. O arquivo de perfis do projeto será criado quando o autor salvar o primeiro fator na janela.
