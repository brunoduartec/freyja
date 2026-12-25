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

## Etapa 2 · Interface e bordas

- [ ] T009 Confirmar `Novo jogo` com partida guardada. Até lá, a partida nova substitui a guardada na primeira gravação, sem perguntar.
- [ ] T010 Sinal de salvo, aviso de arquivo danificado ou de outra versão, e fim da partida apagando o arquivo.
