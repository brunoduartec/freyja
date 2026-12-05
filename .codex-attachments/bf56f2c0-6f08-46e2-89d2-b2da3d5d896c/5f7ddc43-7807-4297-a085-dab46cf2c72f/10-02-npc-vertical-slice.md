# 10.2 — NPC Vertical Slice

## Entrada para /speckit.specify

Com a integração 10.1 comprovada (ou evidência equivalente anterior), preparar um morador real para executar um dia completo. O objetivo é validar o jogo, não desenvolver uma ferramenta nova.

## História de usuário

Como jogador, quero observar um morador deslocando-se, trabalhando, descansando e mudando de atividade ao longo do dia de forma coerente e previsível.

## Requisitos

- Inventariar um NPC elegível, locais, ações, perfis de interação, clips e props. Escolher pescador, agricultor, comerciante ou outro personagem existente. Não criar NPCs apenas para preencher a premissa narrativa de 30 pessoas.
- Criar por dados uma agenda com deslocamento, duas atividades distintas e pausa/idle, cobrindo a virada do dia. Se interiores/camas não estiverem prontos, usar alternativa coerente e registrar limitações.
- Usar ao menos uma ação composta com prop e uma interação com objeto do cenário, se disponíveis. Não gastar créditos Tripo ou comprar assets; usar alternativas existentes ou declarar bloqueio.
- Utilizar editor de rotinas atual/API/mecanismo de autoria existente. Não antecipar calendário web.
- Testar transições, duração, interrupção, slot ocupado e retomada no próximo dia. Aceleração deve preservar semântica do relógio real; não saltar atividades para fazer o teste passar.
- Registrar agenda, assets, cena, configuração e reprodução pelas ferramentas de debug.

## Aceite

1. NPC percorre um dia simulado sem intervenção para cada atividade; deslocamentos e ações são observáveis no jogo.
2. Scheduler avança sem esperar indefinidamente por clips; saídas respeitam interrupção e limpam props/reservas.
3. Em conflito induzido, a resposta é limitada e diagnosticável, e a rotina continua quando possível.
4. Dia seguinte inicia em estado consistente; rotina repete conforme configuração.
5. Evidência de Play Mode na cena real, com limitações e aprendizados para o Schedule Editor. Preview web não basta.

## Fora de escopo

Popular todos os NPCs, migrar editores, sistema de necessidades, alterar lore, novas mecânicas produtivas. Ações ambientais são aceitáveis quando não há efeito de gameplay necessário.

## Entrega

Um NPC funcional, agenda versionável, roteiro de reprodução, testes, lacunas reais de autoria e gate 10.2. Use agentes atuais de desenvolvimento, validação e game design.
