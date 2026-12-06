# Referências de jogos investigativos

*Registrado em 2026-12-05. Fonte: conversa compartilhada pelo usuário com o ChatGPT ("Referências para Freyja", `chatgpt.com/share/6b14b353-d190-83e8-9174-97e44b159dbd`, lida pelo navegador). **O conteúdo é saída de IA, não verificado**: descrições, anos e vídeos devem ser conferidos antes de virar decisão. O ChatGPT só tinha a descrição do usuário e não inspecionou o projeto.*

Este arquivo é insumo da pesquisa de referências de `specs/backlog/prototipo-playtest-dia1.md`. Ele mapeia cada jogo à regra ou ao documento do Freyja que ele ajudaria a testar.

## Mapa de referências

| Jogo | Aspecto citado | Onde ajuda no Freyja | Prioridade sugerida |
| --- | --- | --- | --- |
| The Forgotten City (2021) | Comunidade isolada sob regra sobrenatural; informação descoberta destrava diálogos; vários caminhos para a resolução | Diálogo condicional (bíblia §6), grafo de pistas com rotas múltiplas, festa e finalidade secreta | Alta (MVP) |
| The Séance of Blake Manor (2025) | Prazo, eventos em horários fixos, conversas secretas, estar no lugar certo na hora certa | Relógio (bíblia §1), rotinas como oportunidade, pressão do pôr do sol | Alta (MVP) |
| Lucifer Within Us (2020) | Possessão; comparar depoimentos, movimentos e evidências; separar possuído de quem esconde segredo | Matriz de sinais e falsos positivos (`matriz-sinais-dia1.md`), confronto de depoimentos | Alta (MVP) |
| Shadows of Doubt (2024) | NPCs com casa, trabalho e rotina; seguir pessoas; quadro de investigação | Desvio de rotina como pista, caderno, uso da agenda de NPC existente | Alta (MVP) |
| Outer Wilds (2019) | Progressão por conhecimento; diário de bordo que liga descobertas | Caderno (§5), sentido novo da mesma pista em outro dia | Média |
| The Painscreek Killings (2017) | Investigação ambiental: cartas, diários, objetos | Interiores das casas como fonte de pista; E10, E11 | Média |
| The Case of the Golden Idol (2022) | Dedução: demonstrar que entendeu, não só coletar | Confronto de peças e hipóteses (§5), "caderno não confirma" | Média |
| Pentiment (2022) | Comunidade, segredos de família, consequências | Luto e variantes de diálogo por morte persistente; conflitos independentes da maldição | Média |
| Paradise Killer (2020) | Ilha, exploração livre, acusação no momento escolhido, permite conclusão errada | Entrega errada da lagarta (§4), ordem livre de investigação | Média |

Vídeos de game design citados (não verificados): *The 3 Types of Detective Game* (Game Maker's Toolkit; o ChatGPT indicou marcações de minuto que não conferi) e *What Makes a Good Detective Game?* (Game Maker's Toolkit).

## Mecânicas sugeridas e situação no projeto

| Sugestão | Situação |
| --- | --- |
| Diário/caderno de pistas | Já definido (bíblia §5; fluxos de UX) |
| Inspeção de objetos | Já no grafo (fatos observados) |
| Confronto de depoimentos | Já no caderno ("Confrontar"); ampliar com apresentar evidência ao interlocutor |
| Desvios de comportamento | Já na matriz de sinais; reforçar a regra "nem toda mudança é possessão" (falsos positivos) |
| Eventos em horários específicos | Candidato: rotinas de NPC como janelas de oportunidade; ainda sem spec |
| Conversas clandestinas | Candidato; sem spec |
| Confiança dos moradores | Candidato; relacionado à contribuição de bom grado na festa |
| Quadro de investigação | Candidato: evolução do caderno, a avaliar após o playtest |
| Acusação com consequências | Parcial: entrega errada da lagarta; a acusação formal não existe |
| Investigação com três personagens | **Não cabe no cânone v0.7**: só Nilo é controlado; Lara e Breno ajudam, e a decisão é do jogador |

## Ressalvas

- Exemplos do ChatGPT (padre, fazendeiro, vacas, plantio e pesca como atividades) não existem no elenco do Freyja e são só ilustração.
- A recomendação do ChatGPT para o MVP (Forgotten City, Blake Manor, Lucifer Within Us, Shadows of Doubt) coincide com a prioridade desta tabela, mas é uma sugestão, não uma decisão.
- Obra Dinn, The Sexy Brutale, Majora's Mask, Disco Elysium, Her Story, Kentucky Route Zero e jogos PS1/retro continuam na lista do roadmap e não foram cobertos por esta conversa.

## Próximos passos

Assistir aos jogos de prioridade alta e anotar, por jogo, o que mudaria no grafo do Dia 1 e na bíblia; depois decidir quais mecânicas candidatas entram em spec.
