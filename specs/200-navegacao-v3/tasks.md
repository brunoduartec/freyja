# Tarefas — navegação v3

## Preparação
- [x] T001 Confirmar aprovação, branch e integrações em `specs/200-navegacao-v3/spec.md`; 198 e 199 integradas com validações abertas.
- [x] T002 Confirmar projeto/cena pelo Unity CLI no checkout `Freyja/Freyja` (6000.3.25f1; `Ilha_Principal`) e inventariar raiz, terreno, lotes, cais, muros e mina em `research.md`.

## US1 — Rede navegável v3

Teste: gerar rede v3 sem ler ilha antiga e demonstrar caminhos das portas aos destinos previstos.
- [x] T003 [US1] Coletar colisores físicos sob “Ilha v3 — teste”, ignorar triggers, usar volume Not Walkable abaixo de y=0 e manter prédios/lotes não caminháveis.
- [x] T004 [US1] Gerar `Freyja/Assets/_Project/Data/NavegacaoV3.asset` com os parâmetros aprovados; GUID novo `2416937d8f5204f1e849d3e932ce8b00`.
- [x] T005 [US1] Gerar destinos, 13 acessos (12 conectados e um classificado como isolado) e 312 pontos de distribuição via `layout.json` e instâncias da v3.
- [x] T006 [US1] Medir ilhota e mirante: Ilhota→Largo parcial; Mirante→Largo completo (62,10 m, mínimo y=7,04 m), conflito com o aceite de isolamento preservado sem forçar desconexão.
- [x] T007 [US1] Registrar 43 caminhos/tempos em `evidencias/caminhos.json`: 39 completos, 4 parciais; três parciais são do acesso insular Joaquim e um da Ilhota.
- [x] T008 [US1] Duas gerações reproduziram 5.765 vértices/2.667 triângulos e SHA-256 idêntico; asset/GUID da navegação antiga sem diff no checkout.

## Finalização
- [x] T009 CLI `unity recompile`: up_to_date, sem falha/erros/avisos; Play Mode: `networkReady=true`, Cais→Largo PathComplete. Console ao final: 6 erros de metadados ausentes em `PackageCache/org.khronos.unitygltf` durante `scene save`, 2 avisos (Graphics Ring Buffer e Account API); geração em si teve 0 erros/avisos.
- [ ] T010 Revisar diff e evidências e integrar à `main` se concluída e validada.

Sequência: T002 → T003–T006 → T007–T009 → T010. Uma única história; evitar edições concorrentes na cena. A não conclusão das specs 198 e 199 permanece explícita.

## Resultado do aceite

- Determinismo da malha e preservação da asset antiga: atendidos (contagens, hash parcial e GUID registrados nesta página).
- Rotas porta→Largo/Praia/Cais: 36/39 completas; as três do acesso insular Joaquim são parciais. Aceite integral não atendido.
- Cais físico (convés)→Largo: 75,35 m / 47,10 s, acima de 35 s. Saída costeira→Largo é 53,02 m / 33,14 s, mas não substitui o ponto do convés.
- Isolamento: Ilhota sem caminho completo; Mirante conectado por terreno (não isolado), divergindo do critério aprovado.
- Console não está limpo após salvar: erros de refresh em PackageCache e avisos de Graphics Ring Buffer/Account API estão registrados; compilação não falhou.
- Integração à main solicitada expressamente em 13/12/2026, com aceites pendentes. Specs 198/199 continuam integradas, porém incompletas.

## Validação parcial em 12/12/2026

Editor selecionado explicitamente via CLI: `Application.dataPath` confirmou o checkout `Freyja/Freyja/Assets`. Recompilação: zero erros e avisos. Duas gerações: 5.765 vértices, 2.667 triângulos e mesmo SHA-256 do asset (`f458d032…7054d2c`). Rede: 8 destinos, 12 acessos conectados, 312 pontos de distribuição e 2 isolados. Play Mode: rede pronta e caminho completo cais–largo; Console após salvar: seis erros de metadados do PackageCache e dois avisos; a geração teve zero erros e avisos.

Relatório `evidencias/caminhos.json`: 43 pares, 39 completos e 4 parciais (três da casa de Joaquim, na ilhota, e ilhota–largo). Mirante–largo é completo; cais físico–largo mede 75,35 m / 47,10 s à velocidade usada, acima da meta de 35 s. Não se pode afirmar o aceite de todas as portas nem isolamento do mirante. A cena e a implementação exigem revisão antes de encerrar. Specs 198 e 199 continuam com validações abertas.

A conexão MCP respondeu por vezes com `Application.dataPath` de outro worktree, apesar do status indicar o principal; medições anteriores à confirmação explícita de projeto são descartadas. Nesse worktree `.utmp/168-polimento-interface/Freyja` houve alteração do asset legado `Assets/_Project/Data/IlhaWaypointNavigation.asset`; não foi revertida para preservar seu estado e requer revisão.
