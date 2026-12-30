# 245 · Plano

*Etapas 1 e 2 escritas em 25/12.*

## Etapa 1 · Guardar e devolver

- `SavedGame` tem só dados. Cada sistema lê e escreve a sua parte (`Capture` e `Restore`), sem expor o estado interno.
- `SaveFile` cuida do arquivo `Partida/partida.json`, na pasta de dados do usuário: temporário, troca e cópia anterior.
- `SaveKeeper` nasce do `CinematicDirector`, sem mudança na cena salva. Quatro vezes por segundo ele compara contadores (caderno, perguntas, cenas, itens, lagarto, dia) e grava se algo mudou. Também grava a cada 2 min e antes de abrir a pausa.
- Só grava com Nilo livre e no chão, sem cena, travessia da mina ou passo pendente da campanha. A posição guardada é a do último chão pisado.
- Só grava depois de `Novo jogo`, `Reiniciar` ou `Continuar`. Testes e cenas abertas no Editor não tocam na partida.
- `Continuar` recarrega a ilha e aplica tudo no primeiro quadro, antes das rotinas. O calendário recomeça no dia salvo, porque voltar a hora numa cena em curso para as rotinas (`clock_regressed`).
- Na volta, a tela fica escura de 0,8 a 2,5 s. Nesse tempo, quem recebe um destino já aparece nele (`IslandWaypointWalker.ArrivesAtOnce`), e Lara e Breno se juntam a Nilo ou à porta onde esperam.
- Pôr do sol: a vítima é sorteada e gravada antes da cena, com a hora já depois das 18h. Quem continua daí revê a mesma cena.

## Etapa 2 · Interface e bordas

- A confirmação reusa a tela de aviso da pausa. Aberta do título, `Voltar` devolve ao título.
- `SaveFile.Erase` remove primeiro a cópia: uma falha no meio não faz voltar uma partida mais antiga.
- O fim apaga o arquivo só com o desfecho na tela (`CampaignDirector.Conclude`). Quem fecha antes disso ainda pode revê-lo.
- Depois do epílogo, a ilha segue aberta, mas nada mais é salvo.
