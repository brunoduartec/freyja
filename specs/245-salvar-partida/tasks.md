# 245 · Tarefas

## Etapa 1 · Guardar e devolver (escrita em 25/12, falta validar no Unity)

- [x] T001 `SavedGame` e `SaveFile`, com cópia anterior e versão. Testes em `SaveFileTests`.
- [x] T002 `Capture` e `Restore` em campanha, cenas, eventos, lagarto, caderno, inventário, dicas, guia da M01, amigos e calendário.
- [x] T003 `SaveKeeper`: quando gravar, `Continuar` e a volta no escuro.
- [x] T004 `Continuar` no título e aviso novo ao sair.
- [x] T005 Teste de Play Mode da volta (`ResumeGameTests`), escrito e ainda não rodado.
- [ ] T006 No Unity: compilação, Console, testes de Editor e de Play Mode.
- [ ] T007 Play Mode: os seis pontos do aceite, a morte interrompida e `Novo jogo` depois de `Continuar`.
- [ ] T008 Medir o quadro da gravação (até 2 ms).

### Evidência (25/12, fora do Unity)

- Checagem de tipos dos scripts do jogo com os módulos do Unity 2021.3 e um Input System simulado: os mesmos 51 erros da `main`, todos dessas substituições. Não vale como compilação no 6000.3.
- `SaveFileTests`: 9 de 9 em .NET, com `JsonUtility` simulado.

### Conferir com atenção na T007

- Gruta: o piso só liga quando ela vê Nilo dentro. A volta o recoloca no lugar nos quatro primeiros quadros.
- Moradores sentados ou em tarefa: se ainda estão entrando na pose quando a tela clareia.

## Etapa 2 · Interface e bordas (escrita em 25/12, falta validar no Unity)

- [x] T009 `Novo jogo` pede confirmação quando há arquivo, mesmo ilegível. Ele e `Reiniciar` apagam a partida ao confirmar.
- [x] T010 Sinal "Partida salva" no canto inferior esquerdo, ou "A partida não foi salva" se o disco recusar.
- [x] T011 Título avisa arquivo danificado ou de outra versão, sem apagar nada.
- [x] T012 Fracasso no dia 3 e epílogo apagam a partida quando o desfecho aparece. A pausa passa a dizer que a história acabou.
- [ ] T013 Play Mode: confirmar e cancelar `Novo jogo` (teclado e controle), sinal na tela, título com arquivo cortado e com `"Version":99`, e os dois finais.

### Evidência (25/12, fora do Unity)

- Mesma checagem de tipos da etapa 1, sem erro novo. `SaveFileTests`: 10 de 10, com o apagamento.

## Etapa 3 · O jogo de dezembro (escrita em 30/12, na nuvem, falta validar no Unity)

- [x] T014 Juntar a branch à `main` com M01 a M09, polícia, possuído sorteado e mina às escuras.
- [x] T015 `SavedPage`, com `Capture` e `Restore` em onze missões, polícia, caranguejos, marmita, chuva da chegada, conversa e eventos. A travessia fica fora: o quarto dia não é gravado.
- [x] T016 Assuntos com a mesma pergunta ganham chave própria. Perseguição e desafio com tempo adiam a gravação.
- [x] T017 `SaveFileTests` com cinco casos novos e `ResumeGameTests` com missões, polícia e possuído.
- [ ] T018 No Unity: T006 a T008 e T013, mais o passo 7 de [validacao-no-mac](../../docs/playtest/validacao-no-mac.md).

### Evidência (30/12, fora do Unity)

- Tipos conferidos com os módulos do Unity 2021.3: só os dois erros esperados dessa troca de versão.
- 185 testes passam, nenhum falha e 159 pedem o Editor. Os 15 de `SaveFileTests` passam com `JsonUtility` simulado, sem conferir posições. `ResumeGameTests` não rodou.
