# 249 · Plano de Dois a mais no cais

[Spec](spec.md) · Branch `249-fuga-na-ilha` · Planejamento autorizado em 27/12/2026

## Objetivo e contexto técnico

Entregar primeiro a chegada jogável e uma fuga completa no cais. Depois integrar os quatro dias. Unity 6000.3.25f1, C#, Built-in, Ilha_Principal, câmera de jogo, teclado e controle. Manter pacotes e GUIDs. Caminhos abaixo relativos a `Freyja/Assets/_Project/`. Código em `Scripts/Prototype/`, testes em `Scripts/Prototype/Editor/` e roteiros em `Resources/Cinematics/`.

## Decisões e sequência

1. **US1 · P1 · Noite e desembarque.** No dia 1, CampaignDirector.Sunset chama M02_NoiteNoBote após a cura ou a morte já registrada, antes de Turn. Em seguida encadeia a manhã M05, o reencontro do trio e a lancha antes de liberar o controle. Coordenar o luto com a versão disponível. CinematicDirector controla a cena. Usar as cópias provisórias do hotel e entregar a posição final à patrulha. O primeiro teste termina nos caixotes com os dois se afastando.
2. **US2 · P1 · Fuga.** Uma decisão de rota para dois agentes na navegação da ilha. O mais rápido espera o parceiro. Visão individual com oclusão, alerta compartilhado, última posição vista e retomada segura. Adaptar CompanionParty, HouseAccess, interações, interface e áudio. Avaliar o trecho cais–escola com e sem acesso às casas antes de ampliar a ronda.
3. **US3 · P2 · Investigação.** Integrar primeiro M01–M04 e a confiança, depois M05–M06 e Caranguejos. Revisar cada fala afetada, dica, registro, título e objetivo em conjunto com a missão. Reservar intervalos sem patrulha para escuta e desafios. Preservar a volta a conteúdo pendente e o prazo das curas.
4. **US4 · P2 · Desfecho.** Integrar cais, comportas, festa e partida antes da abertura de M09. Ensaiar falha da festa, mortes e percursos completos. Recalibrar rondas antes de alterar tempos de missão.
5. **Arte definitiva.** Validar tudo com provisórios. Após receber os modelos do Bruno, substituir o par no hotel, chegada e patrulha e refazer o aceite visual. Nenhum gasto no Tripo previsto.

## Constituição e entrega

Antes e depois do desenho, manter 30 moradores, visitantes separados, hotel no continente, leitura low poly na câmera real e deduções com fontes próprias. Atualizar GDD com a execução aprovada. Sem exceção prevista. Cada etapa termina com compilação, Console e evidência em Play Mode do fluxo alterado. Integração à main após validação da entrega.

[Decisões](research.md) · [Estado](data-model.md) · [Contratos](contracts/patrulha.md) · [Validação](quickstart.md)
