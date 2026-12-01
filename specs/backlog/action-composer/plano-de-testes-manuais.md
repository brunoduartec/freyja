# Plano de testes para fechar as specs do Action Composer

**Atualizado:** 01/12/2026 · Mantido pela sessão de planejamento a cada entrega. Lista o que **você** precisa rodar ou decidir para fechar cada spec — testes humanos e verificações que a automação deixou pendentes. Marque `[x]` ao concluir e anote data/observação.

## Preparação comum

1. Unity 6000.3.25f1 aberto no projeto `Freyja/`, **em primeiro plano** (em segundo plano o Editor para de responder ao MCP), sem diálogos abertos e com a cena principal sem alterações.
2. Studio no Docker: `cd Tools/FreyjaStudioProof && docker compose --env-file .env.studio up -d --build studio` → `http://127.0.0.1:18009`. Conectar a autoria com a chave de `.env.studio`.
3. Na branch da spec a fechar (`git switch <NNN>-…`). Ao terminar, voltar a cena com `git checkout -- Freyja/Assets/_Project/Scenes/Ilha_Principal.unity` se algum teste a modificou.
4. Se aparecer erro "has no meta file, but it's in an immutable folder" do UnityGLTF quebrando testes: apagar pastas vazias em `Freyja/Library/PackageCache/org.khronos.unitygltf@*/Runtime/Plugins/UnityGLTF` (cache regenerável).

## 107 · Sequência simples — fechada em 01/12 (automação)

- [ ] **Catálogo atual**: as pastas de origem foram trocadas durante a 109 (`Art/Animations/Tools`, sem `Punch_Jab`). Decidir se volta a pasta da UAL ou se adapta `ui-sequence-playback.check.mjs` e `api-actions.check.mjs` para os clips atuais.

## 108 · Biblioteca e aplicação

- [ ] **T020 · usabilidade com 5 pessoas** sem README: localizar personagem, animação e prop, preparar e salvar/aplicar. Registrar tempo, erros e ajuda por pessoa em `specs/108-studio-selection-ux/report.md`. Sucesso = 5/5 sem ajuda.
- [ ] **Conflito Manter/Substituir**: aplicar um encaixe; mudar à mão a escala do balde em `world_ivo` no Inspector e salvar a cena; salvar outra revisão no Studio → deve aparecer "Conflito"; testar **Manter Unity** (destino não muda) e depois **Substituir** (aplica a revisão).
- [ ] **Cena suja**: mexer em qualquer objeto da cena sem salvar e clicar Salvar no Studio → deve mostrar "Não aplicado · Salve ou descarte…" sem alterar nada.
- [ ] **Editor indisponível**: com o Unity fechado, Salvar → documento salvo, estado "Não aplicado/sem confirmação" e retry funciona ao reabrir.
- [ ] **Decidir**: cada Salvar sem mudança gera revisão nova e regrava a cena. Aceitar ou abrir correção.

## 109 · Prop e eventos

- [ ] **Visual no jogo**: importar uma ação v3 com a vara (FishingRod) e ver no Game View, câmera real, se a vara aparece na mão no attach e some no detach, com pivô/encaixe iguais à prévia.
- [ ] **Escala não uniforme**: decidir se a página deve editar escala por eixo (hoje regrava uniforme ao salvar).
- [ ] **Porta de atividade (T021/T022)**: execução por receita com prop e reserva por `ExecutionId`, `schedule_end`, interrupção com prop anexado, dois NPCs. Coberto pelos testes Play Mode da 114 se ela passar; senão vira tarefa automatizada pendente.

## 112 · Seletores de pasta

- [ ] **T015**: clicar "Escolher pasta de modelos…" no Studio e escolher a pasta no diálogo do Unity; conferir caminho e "N encontrados". Repetir escolhendo a pasta de props como modelos (nada listado) e `Assets` (mensagem, pasta anterior mantida).
- [ ] **T031**: iniciar uma seleção e clicar "Cancelar espera" (escolher depois no Unity não altera); fechar o Unity e tentar escolher uma pasta → falha/expiração na linha.
- [ ] **T033**: reabrir e aplicar um encaixe e uma ação salvos **antes** da 112 (se existir algum fora desta árvore; senão marcar como não aplicável).

## 114 · Ciclo de vida da ação

_Preenchido após a implementação._
