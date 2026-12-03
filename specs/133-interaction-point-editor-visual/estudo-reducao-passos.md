# Estudo: reduzir os passos de autoria no editor de pontos de interação

**Data**: 03/12/2026 · **Escopo**: `Tools/FreyjaStudioProof/interaction.{html,js}` e `interaction-editor-view.js` · **Alimenta**: SC-005 / T010 (passos e tempo vs Inspector). Estimativas por leitura do código; **nenhuma foi cronometrada** e nada foi implementado.

## 1. Fluxo atual (banco, "Sentar no banco", ver o personagem sentado)

| # | Ação do autor | Tipo |
|---|---|---|
| 1 | Escolher o objeto em "Novo perfil" | seleção |
| 2 | Digitar o Id (obrigatório, regex própria) | digitação |
| 3 | (opcional) digitar o Nome | digitação |
| 4 | Clicar "Criar rascunho" | clique |
| 5 | Escolher a ação do slot (`actionSelect`) | seleção |
| 6 | Escolher as atividades (`activitySelect`, múltipla) | seleção |
| 7 | Conferir o personagem (pré-selecionado só se o rig da ação existir no catálogo) | verificação |
| 8 | Clicar "Carregar reprodução" | clique |
| 9 | Repetir 5–8 no 2º slot (`sit_right`) | repetição |
| 10 | Ajustar poses: alternar rádio Aproximação/Uso, rádio Mover/Girar, arrastar ou digitar | vários |
| 11 | Clicar "Salvar perfil" | clique |

Mínimo para ver o personagem: **7 ações** (1, 2, 4, 5, 6, 8 + conferir). Para o banco inteiro (2 slots): **~12 antes de mexer em qualquer pose**.

Custos escondidos no código:
- `actionSelect` chama `unloadPlayback()`: trocar a ação sempre derruba a reprodução e exige novo "Carregar reprodução".
- `createDraftProfile` e `openSelectedProfile` também descarregam a reprodução.
- O rádio "Ponto ativo" nasce sem escolha efetiva até o usuário marcar; alternar aproximação/uso é um clique de painel, o que o roteiro do T010 conta como "troca de painel".
- Id e Nome pedem digitação mesmo quando derivam do objeto.

## 2. Propostas, em ordem de ganho por esforço

| ID | Mudança | Passos que remove | Esforço | Risco |
|---|---|---|---|---|
| **P1** | **Id e Nome sugeridos** a partir do objeto (`bench-east` → `banco-leste`; sufixo `-2` se já existir). Campos viram opcionais e editáveis. | 2–3 (digitação) | Baixo (função pura + teste) | Colisão de id: tratar com sufixo e teste |
| **P2** | **Um botão "Editar este objeto"**: se já existe perfil para o objeto, abre; senão cria o rascunho. Elimina escolher entre Abrir e Criar. | 4 (e a decisão) | Baixo | Dois perfis para o mesmo objeto: definir regra (abrir o mais recente ou perguntar) |
| **P3** | **Ação sugerida por slot**: se há exatamente uma ação publicada cuja `capability` bate com a capacidade do slot, pré-preencher a ação e as atividades (gesto único, desfazível, visível). | 5–6 | Médio | Preencher intenção sem o autor pedir: mitigar com o aviso "sugerido" e Ctrl+Z; nunca preencher se houver ambiguidade |
| **P4** | **Reprodução automática**: ao ter slot com ação e uso, carregar a reprodução sozinha (pausada no frame 0); o botão vira "Remover personagem". Trocar de ação recarrega em vez de descartar. | 8 e a repetição em cada troca | Médio | Latência de GLB/clipes e erro de ação mascarado: manter a mensagem de falha e o cache de `fetchActionDoc` |
| **P5** | **Slot espelhado**: "Duplicar espelhado" cria o assento oposto refletindo aproximação e uso no plano de simetria do objeto (X local), já com ação e atividades copiadas. | 9 e as poses do 2º slot | Médio | Simetria só vale para objetos simétricos; marcar como proposta editável, não regra |
| **P6** | **Escolher o ponto no viewport**: clicar no marcador (aproximação/uso) o ativa; `Tab` alterna; `1`/`2` e `W`/`E` (mover/girar) como atalhos. | cliques de rádio (≥ 2 por ajuste) | Médio | Conflito com atalhos existentes (setas, R, PageUp/Down) e foco do viewport |
| **P7** | **"Alinhar aproximação ao uso"**: botão que recoloca a aproximação a N cm à frente do uso (valor ajustável), útil para o ajuste inicial. | arrastos/digitações de posição | Baixo | Valor padrão arbitrário: expor o N e mostrar a frente (seta já existe) |
| **P8** | **Salvar com Ctrl+S** e **"Salvar e pedir aplicação"** (usa o `apply-request` que a API já expõe). | 1 clique no ciclo salvar → aplicar | Baixo | Pedir aplicação altera o prefab: exigir confirmação explícita, nunca implícita |
| **P9** | **Memória por objeto** (`localStorage`): último personagem e última ação por objeto; reabrir já traz personagem. | 7 (conferir) em sessões seguintes | Baixo | Estado fora do perfil: documentar que não é gravado no servidor |
| **P10** | **Dica de próximo passo** na tela ("escolha a ação", "carregue a reprodução", "salve"), derivada do estado. | tentativa e erro | Baixo | Nenhum |

## 3. Efeito estimado

Mesmo cenário (banco com 2 slots, personagem visível, nenhuma pose ajustada):

| Estado | Ações | Digitações |
|---|---|---|
| Hoje | ~12 | 1–2 |
| Com P1 + P2 | ~8 | 0 |
| + P3 + P4 | ~3 (escolher objeto, confirmar sugestão, salvar) | 0 |
| + P5 | ~3 para os dois slots | 0 |

O ganho de P6/P7 aparece na medição de T010 (ajuste de pose), não na criação.

## 4. O que não reduzir

- **Nada que grave sem o autor ver**: P3 e P8 só ajudam se o resultado for visível e desfazível. Sem isso, trocam passos por surpresas.
- **Troca de personagem continua sem alterar o perfil** (US1 cenário 3).
- **Aplicar no Unity continua explícito** (decisão da 132: perfil = intenção, Unity = projeção).
- **Erros de catálogo, ação ausente e 412 continuam visíveis**; P4 não pode engolir falha de carregamento.

## 5. Recomendação

Primeiro pacote, baixo esforço e sem risco de comportamento: **P1 + P2 + P10 + P8 (só Ctrl+S)**. Segundo pacote, onde está a maior parte do ganho: **P3 + P4 + P9**. Terceiro, condicionado à medição do T010: **P5, P6, P7**.

Qualquer pacote cabe numa **spec curta própria** (ex.: "fluxo guiado do editor"), não na 133: a 133 já está implementada e aguarda validação, e mexer na tela agora mudaria o objeto que o usuário está testando. A medição de T010 deve registrar o fluxo **antes** de qualquer pacote, para ter linha de base.

## 6. A confirmar antes de implementar

- Como P3 deriva a capacidade do slot: pelo `activityIds` semeado do Unity ou pela `activityCapabilities` do catálogo (hoje o seed de slots do Unity não traz atividades; verificar em `newProfileState`).
- Regra para P2 quando houver mais de um perfil por objeto.
- Se a página de captura/paridade (v5–v7) depende de a reprodução ser carregada só por clique (P4).
