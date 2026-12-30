# 254 · Plano

- `Accusations` guarda a escolha do jogador (dia, pessoa, duas peças, se caiu) e não consulta quem está possuído. Tudo o que é regra fica testável sem o Editor.
- `IslandDialogue.Accusation` desenha a escolha na aba Hipóteses com o `FocusRing` e os cartões que o caderno já usa: rosto, depois duas peças, depois “Escrever acusação”. O texto livre continua abaixo.
- `CampaignDirector.Offer` leva as duas peças para a tela de entrega quando a pessoa é a acusada do dia. Para outra pessoa, vale a lista inteira.
- Etapa 2: conferência de Lara e Breno, aviso na entrega, recusa da casa em `FeastMission`, reparo e motivo em `Campaign.Reckoning`. As falas passam pelo Bruno antes de entrar.
