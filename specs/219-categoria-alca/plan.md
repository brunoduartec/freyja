# Plano 219 · Categoria de pega "alça"

[Spec](spec.md) · 17/12/2026

## Abordagem

O Studio **gera** um `.tooluse` comum para cada combinação de template da categoria e objeto. O Unity, as ações e o formato dos templates não mudam, então o que já funciona continua igual (R4, R5).

## Dados

Um arquivo, `Studio/Templates/alca.toolcategory` (JSON). Fica na pasta já montada no Docker.

- **Categoria:** mão e pose da alça na mão (posição e rotação).
- **Templates:** nome e animação (`PickUp_Table`, `Idle_Loop`, `Walk_Loop`).
- **Objetos:** prop, ponto de pega `g`, orientação da alça `G` e tamanho `s`.

Os gerados levam o campo `category` (o Unity ignora) e ID fixo por combinação. Nomes: "Alça · Pegar · Balde".

## Conta

Para cada objeto, com a pose da categoria (`c_p`, `c_R`):

- rotação `R = c_R · G⁻¹`
- posição `p = c_p − R·(s ⊙ g)`
- pivô `= g`

É a mesma conta que o Studio e o `AttachProp` já usam. A inversa permite ajustar pela prévia: no modo **categoria** o arraste altera `c_p`/`c_R`, e no modo **objeto** altera `g`/`G`.

## Mudanças (em `Tools/FreyjaStudioProof/`)

| Arquivo | O que faz |
|---|---|
| `category-fit.js` (novo) | Compor e decompor a pose. Funções puras, com testes. |
| `tool-categories.mjs` (novo) | Ler, validar e salvar a categoria e regenerar os `.tooluse`. Reusa `buildTemplate`, inclusive o limite de tamanho. |
| `server.mjs` | `GET /api/categories/alca` e `PUT` com `If-Match`. Servir o módulo novo. |
| `templates.html` / `templates.js` | Escolher "Categoria: alça", a animação e o objeto de prévia. Alternar entre ajustar categoria e objeto. Incluir objeto. Abrir um gerado leva à categoria. |

## Valores iniciais

- Categoria: derivada do "Pegar balde". A alça tem Y para cima, e no balde o eixo para cima é Z.
- Balde: ponto e tamanho do ajuste atual (1,488×).
- Cesto e regador: centro do topo, tamanho 1. A orientação será o seu ajuste.

## Salvar sem deixar pela metade

Valida e monta todos os gerados antes de escrever qualquer um. Se um falhar (ex.: tamanho acima do limite), nada muda. Gerados de um objeto ou template removido são apagados. Só se apagam arquivos com `category: "alca"`.

## Verificação

- Testes Node: compor e decompor voltam ao mesmo valor; R1, R2, R3 (quarto objeto de teste) e R5; balde gerado igual ao "Pegar balde" (até 1 mm e 1°).
- Navegador: ajustar categoria e objeto na tela, salvar e reabrir.
- Unity: Console sem erros novos e Play Mode com `ToolUseTemplatePlayer` nos três objetos, sem salvar a cena.
- Reconstruir o container do Studio para publicar a tela.

## Riscos

- Balde, cesto e regador têm tamanhos muito diferentes. Uma pose só pode fazer o cesto ou o regador atravessar o corpo. É o que o teste precisa responder.
- Ações criadas a partir de um gerado copiam o ajuste e não se atualizam sozinhas.
