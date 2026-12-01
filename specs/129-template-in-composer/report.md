# Relatório de implementação · 129 Templates no Composer e reprodução da ação

Data: 2026-12-01 · Branch: `129-template-in-composer` (a partir da `main` @ 1cbdab7, com 109 e 114–118) · Implementado por subagente (Haiku), verificado pela sessão coordenadora (Sonnet).

**Estado: implementada; aguarda avaliação e testes manuais.**

## O que entrou

- **Template na aba Ação**: "Template de ferramenta" insere um template `.tooluse` como "clip e prop" ou "só o prop", na fase escolhida. Clip em loop só na Execução; prop diferente do já existente é recusado com oferta de "só o clip" (até a 119). O encaixe vindo de template fica **somente leitura** com "Editar no Template" (`/?template=<arquivo>`). A ação guarda cópia do ajuste com `source { kind: "tooluse", templateId, revision }` (segmento e prop, v5) e avisa quando o template muda (Atualizar/Manter).
- **Conversão única** template → ação em `template-fit.js`, usada pelas abas Template e Ação e igual, em C#, a `ToolUseTemplate.ToBoneLocal` (vetores compartilhados).
- **Escala da mão**: exportada pelo Unity no catálogo (`handScale`); navegador e servidor leem do catálogo, com a medição da prévia como reserva (Ivo: 100,000015 no Unity × 100,0000058 no navegador).
- **API e MCP**: `POST /api/actions/{id}/templates` (If-Match) e ferramenta `add_template_to_action` (22 ferramentas).
- **Tocar a ação**: prévia carrega ao abrir/alterar a ação; botão "Pré-visualizar sequência" removido; timeline com Reproduzir/Pausar, Parar, Repetir, régua clicável/arrastável, espaço/Home/End (←/→ só sem clip focado) e cursor único.

## Equivalência do prop em Play Mode (Player de template × ação importada)

| Template | Mão · pivô · tamanho | Antes (posição, rotação) | Depois |
|---|---|---|---|
| Pescar com vara | direita · (−0,22; −0,08; 0,72) · 1,087 | 822,08 mm, 0° | **0,00 mm, 0,000°** |
| Pegar balde | esquerda · (0; 0; 0,18) · 1,488 | 262,50 mm, **90°** | **0,00 mm, 0,000°** |

Tamanho mundial igual (1,0020 m e 0,4248 m). A divergência estava no **runtime das ações** (`NpcUnityActivityPorts.ApplyActionEvent`): não aplicava o deslocamento do pivô `R·(pivô⊙escala)` à raiz e mantinha a rotação de raiz do prefab. Corrigido para a mesma conta do `ToolUseTemplatePlayer` e da prévia. **Efeito colateral:** ações com pivô diferente de zero ou prefab com rotação de raiz agora ficam diferentes (corretas) no jogo; as ações publicadas hoje têm pivô zero e não mudam.

Limite: comparação em pose de repouso, e não por amostragem de instantes da animação; a igualdade com a prévia do Studio é por convenção de código, não medida visualmente.

## Verificação

| Suíte | Antes | Depois |
|---|---|---|
| `npm test` | 171/171 | **204/204** (coordenação) |
| Unity Play Mode | 39/39 | **41/41** (coordenação; +2 equivalência) |
| Unity Edit Mode | 158/158 | 161/161 (subagente; +3 conversão) |
| Smoke MCP | 12/12 | 16/16 (subagente) |
| Checks `ui-*` em `/avancado` | — | timeline 18, lifecycle 16, prop-preview 22, prop-events 13, segment-timing 15, workspaces 32, shell 17, sequence-playback 39, save-apply 20, **template-in-action 16, action-playback 17** (subagente); template-in-action 15/15 e action-playback 17/17 repetidos pela coordenação |
| Build Player macOS | — | Succeeded, 0 erros (subagente) |

`Definitions/` termina só com o caso real; `check-cleanup.mjs` novo faz os checks limparem as ações que criam.

## Decisões fora do plano (a avaliar)

1. `source` no segmento **e** no prop (v5), porque "só o prop" não tem segmento; v1–v4 não aceitam `source`.
2. Correção de equivalência no runtime (e não na conversão), pois Player e prévia concordavam entre si.
3. `handScale` do catálogo atual preenchido por **backfill** (nova geração invalidaria as ações); a próxima preparação já grava pelo exportador.
4. `template-action.js` é a regra única de adicionar template (aba Ação e rota).
5. Corrigidos: v5 com prop não salvava pela UI (`localTimeSeconds` × `clipTimeSeconds`); `template-fit.js` fora da lista estática derrubava as abas; corrida na recarga da prévia; mensagens do composer sobrescritas.

## Limitações e pendências

- Flake de carga em `ui-action-lifecycle` (passa sozinho); o Unity regrava `StudioActionLibrary.asset` de forma assíncrona após importações de check (restaurar com `git checkout` se sujar).
- `handScale` só para o Ivo; outros modelos precisam ser preparados de novo.
