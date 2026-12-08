# Especificação · 162 Orientação do jogador no Dia 1

**Branch** `162-orientacao-jogador-dia1`  
**Data** 2026-12-07  
**Estado** Rascunho para aprovação  
**Origem** Primeiro achado de uso do protótipo da 161: o jogador não sabe com quem falar e sente que pergunta a todos ao acaso. Base teórica em [`docs/research/literatura-design-investigativo.md`](../../docs/research/literatura-design-investigativo.md).  
**Natureza** Ajuste do protótipo web em `Tools/MysteryWeb` e dos textos do Dia 1. Nenhuma mudança em `Freyja/`, nas conclusões C1 a C7, no custo em ações nem na solucionabilidade verificada.

## Contexto

Na 161 o jogo mostra onze moradores com dezenas de assuntos desde o primeiro minuto. A correção parcial (marcador de assuntos novos, reler de graça) mostra o que falta perguntar, mas não diz **quem importa agora**. A literatura (Laws, Alexander, *Lacuna*, *Golden Idol*) converge em quatro práticas: o essencial chega ao jogador sem ele precisar adivinhar, o jogo **insinua o próximo passo** em vez de entregar a resposta, realça onde há informação nova e oferece mais de uma pista por conclusão. Esta entrega leva isso ao Dia 1 sem tirar a liberdade de investigar.

## Cenários e testes

### US1 — Saber o que fazer agora (P1)

Como testador, quero ver um objetivo claro e um próximo passo possível, para não começar largado.

1. Ao abrir o Dia 1, o topo mostra o **objetivo atual** (por exemplo, "Descubra por que Artur quer que vocês partam"). Ele não revela possessão nem lagarta.
2. O objetivo muda quando o jogador alcança a conclusão correspondente, e o caderno lista as perguntas já respondidas. A ordem das perguntas é sugestão, não bloqueio.
3. Jogador que não faz nada durante um período vê **uma dica de ação**, nunca a resposta (ex.: "Rita costuma ver quem passa pelo galpão").

### US2 — Ser encaminhado pelas pessoas (P1)

1. Falas e pistas-chave incluem **encaminhamentos**: uma pessoa ou lugar a procurar, dito pelo personagem ou anotado no caderno ("Pessoas para procurar").
2. No mapa e na lista de moradores, quem tem encaminhamento ativo recebe **destaque** (brilho). Os demais continuam clicáveis e com o marcador de assuntos novos.
3. Seguir só os encaminhamentos leva a cada conclusão por pelo menos uma rota, e ignorá-los não impede nenhuma (a liberdade permanece).

### US3 — Começar com rumo (P1)

1. O essencial do começo chega por **pistas imediatas**, entregues ao chegar ou ao entrar no local, sem ação gasta (ex.: a observação de que Artur confere o caderno repetidamente).
2. Poucos moradores têm assunto aberto no início; os demais se abrem por encaminhamento ou por pista, sem esconder nenhuma conclusão dos que ignorarem o aviso.

### US4 — Medir se funcionou (P2)

1. O protocolo da 161 ganha a anotação do **primeiro ponto em que o testador não soube o que fazer** e a pergunta "você sabia a quem procurar? Em que momento deixou de saber?".
2. O log da sessão registra quando um encaminhamento foi exibido, seguido ou ignorado, sem dados pessoais.

## Requisitos

- **FR-001** — Estender `dia1-texto.json` e o contrato do caso com `objectives` (lista ordenada, cada uma ligada a uma conclusão) e `leads` (texto, alvo pessoa ou lugar, pista que o ativa). Documentar em `schema-texto.md` da 161 ou em apêndice desta spec.
- **FR-002** — Painel de objetivo atual e de dica após inatividade, sem gastar ação.
- **FR-003** — Destaque no mapa e na lista apenas para alvos de encaminhamento ativo; manter acessibilidade (não só cor: marcador textual).
- **FR-004** — Seção "Pessoas para procurar" no caderno, alimentada pelos encaminhamentos já vistos.
- **FR-005** — Marcar no grafo (`docs/design/grafo-pistas-dia1.json`) as pistas **imediatas** e quais sustentam cada objetivo; o verificador `verify_clue_graph.py` passa a exigir que o essencial do início seja imediato ou alcançável em até 2 ações a partir do começo.
- **FR-006** — Texto novo de encaminhamentos e objetivos por autoria do `game-designer`, marcado como proposta no dossiê.
- **FR-007** — Testes automáticos: cada objetivo avança pela conclusão correta; seguir só os encaminhamentos resolve o caso; ignorar todos continua resolvendo; log sem dados pessoais.
- **FR-008** — Atualizar `docs/playtest/protocolo-dia1.md` e o modelo de relatório (US4).

### Entidades

- **Objetivo** — pergunta atual do caso, ordem sugerida, conclusão associada.
- **Encaminhamento** — alvo (pessoa ou lugar), texto, pista ativadora, estado (exibido, seguido, ignorado).
- **Pista imediata** — entregue sem ação, ao chegar ou entrar.

## Critérios de sucesso

- **SC-001** — Em teste local, um jogador que segue só os encaminhamentos cura Artur sem passar por mais de 14 das 24 ações (valor inicial a calibrar).
- **SC-002** — Em teste local, ignorar todos os encaminhamentos mantém cada conclusão alcançável por duas rotas; os testes da 161 continuam passando.
- **SC-003** — No playtest, pelo menos 4 de 5 testadores dizem saber a quem procurar nos primeiros 5 minutos (meta a confirmar com os dados da 161).
- **SC-004** — Nenhum arquivo em `Freyja/` foi alterado.

## Premissas e recorte

- **Dica ou destaque.** A literatura favorece dica dita pelo personagem (Laws) e também destaque visual (*Lacuna*). Esta spec implementa os dois e deixa o playtest dizer qual pesa mais.
- **Sem bloqueio.** Nenhuma conclusão passa a depender de seguir um encaminhamento. A abertura gradual de assuntos (US3.2) só adia a visibilidade, e os assuntos restantes continuam acessíveis pela lista.
- **Texto.** Novos textos de encaminhamento são proposta de autoria e podem mexer no tom dos personagens; o usuário revisa antes do playtest.
- **Fora de escopo.** Dias 2 e 3, evento de contingência no meio do dia (anotado em pesquisa para depois), empurrão narrativo após entrega errada, mudança de cânone, Unity.
- **Dependência.** O playtest da 161 (T13) deve rodar **depois** desta entrega para medir a versão orientada. Os dados da versão sem orientação, se existirem, servem de linha de base.
- **Risco.** Orientar demais vira jogo com trilho e tira a graça da dedução. O objetivo mostra o que descobrir, não como; os encaminhamentos indicam onde procurar, nunca a conclusão.
