# Feature Specification: Prévia correta no Studio completo após o atalho Biblioteca → Encaixe

**Feature Branch**: `121-studio-preview-race`

**Created**: 2026-12-01

**Status**: Aprovada em 2026-12-01; diagnóstico mudou a causa, revisão do plano pendente com o usuário

**Input**: Pendência T018 da 120. Em `/avancado`, ao escolher IvoBatista + `PickUp_Table` + `WaterBucket` e usar **Encaixar prop nesta combinação**, a prévia mostra blocos gigantes, mesmo com o tamanho do encaixe correto (0,01) e o osso encontrado.

## Diagnóstico (a confirmar na primeira tarefa)

- **Fato observado:** após o atalho, a rede mostra os GLBs da combinação escolhida e, depois, `ivo.glb` + `bucket.glb` da amostra antiga, alguns abortados. O campo de tamanho mostra 0,01.
- **Fato no código:** `loadScene()` (em `app.js`) é chamada por mais de 10 caminhos: início da página, polling de revisão externa, troca de prop, desfazer/refazer, troca de amostra e o atalho. Ela não é cancelada quando outra começa. `preview.loadAssets` descarta a carga que ficou para trás e retorna `false`, mas `loadScene` ignora esse retorno e segue aplicando clip, osso e ajuste.
- **Hipótese:** duas cargas se cruzam (amostra × combinação da Biblioteca), e o ajuste de um documento é aplicado sobre o GLB de outro. Também é possível que um rascunho de amostra seja restaurado no lugar do encaixe novo.

## Resultado do diagnóstico (T001–T002, 2026-12-01)

- **Hipótese da corrida refutada.** Com registro de cada `loadScene`, o atalho logo após abrir a página gera só duas montagens, em sequência (a amostra termina em ~190 ms, e o atalho roda bem depois, em outra montagem). A segunda carrega o GLB da animação escolhida.
- **Causa real:** o servidor entregava `app.js`, `preview-scene.js`, `attachment-preview.js` etc. **sem `Cache-Control`**. O navegador reaproveitava módulos antigos do cache por heurística, misturando código anterior e posterior à 120: a página servida já tinha as correções da 120, mas a aba continuava rodando parte do JS velho (confirmado: `fetch('/app.js')` trazia o código novo enquanto a página não tinha o gancho novo). Com todos os módulos atualizados, as correções da 120 (osso com sufixo `_N` e tamanho inicial ÷ escala da mão) bastam.
- **Evidência:** 5 de 5 repetições do atalho após recarregar: personagem = GLB de `PickUp_Table`, Ivo com 1,77 m, balde com escala de mundo 1, 2 montagens sem sobreposição.
- **Consequência:** FR-001 e FR-002 (token de carga) ficam sem evidência de necessidade. A correção passa a ser `Cache-Control: no-cache` nos arquivos estáticos, mais o teste de navegador (FR-003).

## User Scenarios & Testing

### User Story 1 — Atalho abre a combinação certa (P1)

**Independent Test**: Abrir `/avancado`, escolher modelo, animação e prop na Biblioteca, usar o atalho e ver na vista **Personagem inteiro** o Ivo inteiro com o balde na mão, no tamanho real.

**Acceptance Scenarios**:

1. **Given** a página recém-aberta (ainda carregando a amostra), **When** o atalho é usado, **Then** a prévia final é a da combinação escolhida, nunca a da amostra.
2. **Given** trocas rápidas de prop ou amostra, **When** as cargas se cruzam, **Then** só a última escolha é aplicada e não sobra GLB de outra.
3. **Given** a combinação aberta pelo atalho, **When** o autor ajusta e salva, **Then** o encaixe salvo reabre igual.

## Requirements

- **FR-001**: `loadScene` só aplica o resultado se ainda for a carga mais recente (token por chamada); cargas superadas param sem tocar na prévia.
- **FR-002**: O ajuste aplicado vem do mesmo documento/manifesto cujos GLBs foram carregados.
- **FR-003**: Teste automatizado no navegador (`ui-library-shortcut.check.mjs`, no padrão dos `*.check.mjs` existentes) reproduz o atalho durante a carga inicial e verifica o tamanho do prop e o personagem no quadro.
- **FR-004**: Nenhuma mudança na tela nova de templates nem no formato `.tooluse`.

## Success Criteria

- **SC-001**: Atalho com prévia correta em 5 repetições seguidas, inclusive logo após abrir a página.
- **SC-002**: `node --test` e os `*.check.mjs` existentes continuam passando.

## Assumptions

- Fora do escopo: redesenho do Studio completo, polling e captura.
- Se a hipótese não se confirmar, a causa real é registrada aqui antes de mudar o plano.
