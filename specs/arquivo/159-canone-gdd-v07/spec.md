# Especificação · 159 Decisões de cânone e GDD v0.7

**Branch** `159-canone-gdd-v07`  
**Data** 2026-12-05  
**Estado** Rascunho para aprovação  
**Origem** Fase 0 de [`docs/ROADMAP.md`](../../../docs/ROADMAP.md). O roadmap sugeria o número 144; ele já pertence a outra entrega.  
**Natureza** Somente documentação. Nenhuma mudança em Unity, Blender, cenas ou código.

## Contexto

O `GDD.md` (v0.6) e a Lore (`Lore/`, proposta editorial) divergem em pontos centrais, e a seção "Decisões em aberto" do GDD trava as próximas fases: bíblia de mecânicas, grafo de pistas e o core loop no Unity. Esta entrega fecha o que depende de decisão do usuário e deixa para o playtest apenas o que só ele resolve.

## Cenários e testes

### US1 — Decidir as divergências GDD × Lore (P1)

Como diretor do jogo, quero decidir cada divergência com opções e consequências claras, para que o cânone fique único.

1. O documento de decisões apresenta, para cada tema, as opções, o impacto em conteúdo e a recomendação do `game-designer`. O usuário escolhe uma opção por tema.
2. Cada decisão registrada traz data, opção escolhida, motivo e o que ela invalida (specs, Lore, fichas).

### US2 — Publicar o GDD v0.7 (P1)

Como desenvolvedor, quero um GDD sem contradições internas e sem divergência com a Lore aprovada.

1. Com as decisões registradas, o GDD passa para a v0.7 com abertura, campanha, morte, idoso, composição residencial e "Decisões em aberto" atualizados.
2. A seção "Decisões em aberto" lista apenas o que depende de playtest ou de decisão técnica posterior (duração do dia, dificuldade, plataformas, controles).
3. A Lore aprovada deixa de ser "proposta" nos pontos decididos. Etapas dependentes de decisões rejeitadas ficam marcadas `revisar`, sem reescrita nesta entrega.

### US3 — Organizar o projeto para as próximas fases (P2)

Como desenvolvedor, quero o repositório alinhado ao roadmap.

1. `specs/README.md` reflete as specs existentes e o estado de cada uma.
2. A ferramentaria (Studio, Action Composer, Interaction Point Editor) fica declarada congelada, com as melhorias pendentes em `specs/backlog/`.
3. `docs/ROADMAP.md` aponta os números reais das próximas specs (bíblia de mecânicas e grafo de pistas).

## Requisitos

- **FR-001** — Registrar em `docs/canon/decisoes-v0.7.md` as decisões abaixo, uma por seção, no formato opções → escolha → motivo → impacto.
  1. **Estrutura da campanha:** três atos escritos (Artur → Luana → Ivo) ou sorteio sistêmico do possuído. É a decisão de maior impacto (escala de conteúdo de 3 a 10 vezes).
  2. **Persistência da morte:** mortes alteram a vila ou o dia reinicia após falha.
  3. **Visitantes:** nomes (proposta da Lore: Nilo, Lara, Breno) e quem é o protagonista.
  4. **Idoso que conheceu a bruxa:** identidade (proposta: Joaquim), moradia sozinho e redistribuição dos moradores nas 12 casas.
  5. **Bruxa e vilarejo:** nome da bruxa (proposta: Maura) e nome do vilarejo.
  6. **Acontecimento inicial e motivo dos visitantes para ficar.**
  7. **Exceção que tira a própria vida** e **alvos das vítimas** de cada possuído: decidir agora ou delegar à matriz de possessão da Fase 1 (registrar a escolha).
  8. **Posição da casa afastada** (depende do item 4).
- **FR-002** — Atualizar o `GDD.md` para a v0.7 incorporando as decisões, preservando o que não foi alterado e distinguindo fato, depoimento, hipótese e proposta.
- **FR-003** — Atualizar `Lore/` somente no necessário: remover o estado de proposta das decisões aprovadas e marcar `revisar` onde uma decisão rejeitada invalidar uma etapa.
- **FR-004** — Atualizar `specs/README.md`, criar o registro de congelamento da ferramentaria e mover as pendências para `specs/backlog/`.
- **FR-005** — Corrigir em `docs/ROADMAP.md` os números de spec sugeridos e marcar a Fase 0 como concluída ao final.

### Entidades

- **Decisão** — tema, opções, escolha, data, motivo, impactos.
- **Versão do GDD** — v0.6 (atual) e v0.7 (alvo), com changelog curto no topo.

## Critérios de sucesso

- **SC-001** — As 8 decisões do FR-001 estão registradas e escolhidas, ou explicitamente delegadas ao playtest com o motivo.
- **SC-002** — O GDD v0.7 não contém contradição com `docs/canon/decisoes-v0.7.md`, e a seção "Decisões em aberto" cabe em no máximo 5 itens, todos dependentes de playtest ou de decisão técnica.
- **SC-003** — A busca por nomes e termos substituídos (por exemplo "a identificar" para o idoso) não retorna ocorrências desatualizadas no GDD e na Lore aprovada.
- **SC-004** — `specs/README.md` lista todas as pastas de `specs/` com estado.
- **SC-005** — Nenhum arquivo em `Freyja/` (Unity) foi alterado.

## Premissas e recorte

- **Fluxo.** O `game-designer` prepara as opções e a recomendação; o usuário decide. Nenhuma decisão é tomada sem resposta explícita do usuário.
- **Dependência.** A decisão 1 (campanha) condiciona o escopo das Fases 2 a 5 e deve ser respondida primeiro. A decisão 4 condiciona a 8.
- **Fora de escopo.** Pesquisa de referências e protótipo (Fase 1), bíblia de mecânicas, grafo de pistas, reescrita da novela, mudanças em cena, dados de diálogo ou NPCs, e qualquer implementação de sistema.
- **Risco.** Mudar o cânone invalida fichas, agendas e diálogos existentes. A lista de impactos de cada decisão alimenta as specs seguintes; ela não é aplicada aqui.
