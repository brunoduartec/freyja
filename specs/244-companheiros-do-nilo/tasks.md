# 244 · Tarefas

## Etapa 1 · Andar juntos

- [x] T001 Rastro de Nilo e lugar de cada amigo (`CompanionTrail`), com testes.
- [x] T002 Modo de seguir no `IslandWaypointWalker`, rotina suspensa e passo na velocidade certa.
- [x] T003 `CompanionParty`: seguir, parar, abrir passagem e reaparecer fora da tela.
- [x] T004 Espera nas casas pequenas, na mina e na gruta, com a medida de cada interior.
- [x] T005 Conversa, `E` e cenas.
- [x] T006 Lara guia na M01 e volta ao grupo.
- [x] T007 Compilação, Console e testes de Editor e Play Mode.
- [x] T008 Play Mode com a câmera real: M01, escadas, mirante, farol, interiores, mina e gruta.

### Evidência (23/12, Play Mode na Ilha_Principal, com o jogador andando pelas rotas)

- Do cais ao mirante correndo e de volta: depois que os dois alcançam Nilo, ninguém passa de 12 m dele por mais de 0,3 s.
- Entram com Nilo: Armazém, Salão, Igreja, Costa e Neves. Esperam na porta: Raul, Artur, Gomes, Nogueira, Cecília, Amélia, Seixas, Padaria, Venda, Oficina e farol.
- Mina: esperam na boca da ruína. Na saída pela ilhota, reaparecem ao lado de Nilo no escuro.
- M01: Lara vai na frente até o largo, Breno acompanha Nilo e ela volta ao grupo na chegada.
- Conversa com Ivo: os dois ficam atrás e o quadro continua limpo. Às 18h, voltam à rotina.
- Custo: 0,006 a 0,011 ms por quadro.
- Editor: 401 de 401. Play Mode: 81 de 82, somando a suíte e a repetição de dois testes que a consulta ao editor interrompeu. `CancelDuringEntryLeavesNoProps` já falha na `main`.

### Limites

- Não testados a pé: Batista, Teresa Faria e Joaquim. O Galpão e a casa Modular não abriram passagem no teste.
- A M01 foi testada a partir da etapa de Luana, sem tocar a abertura inteira.
- Buraco ao lado da trilha do farol, em (419, 21, 46): Nilo cai e não sai andando. Já existia.

## Etapa 2 · Dicas

- [ ] A planejar depois da avaliação da etapa 1.

## Etapa 3 · Os três dias

- [ ] A planejar depois da avaliação da etapa 2.
