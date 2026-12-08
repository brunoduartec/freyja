# Literatura de design: jogos de investigação envolventes

*Pesquisa de 2026-12-07 para a spec 162 (orientação do jogador no Dia 1). Fontes lidas na íntegra estão marcadas **[lida]**; as demais vieram só de resultados de busca **[resumo]** e não sustentam decisão sozinhas. Tudo parafraseado. Complementa [`referencias-jogos-investigativos.md`](referencias-jogos-investigativos.md).*

## 1. O que as fontes dizem

### Várias pistas por conclusão e encaminhamentos (RPG de mesa, aplicável a jogos)
- **Regra das três pistas**, Justin Alexander, *The Alexandrian* **[lida]**: para cada conclusão necessária, inclua ao menos três pistas. Cada pista isolada é um ponto de falha (achar, notar, interpretar); a pista "óbvia" para o autor raramente é óbvia para quem joga. Tenha também um evento de contingência que gere pistas novas se o jogador travar. Ele desaconselha pistas falsas em excesso, porque os jogadores já criam suspeitas falsas sozinhos. Fonte: <https://thealexandrian.net/wordpress/1118/roleplaying-games/three-clue-rule>
- **GUMSHOE**, Robin D. Laws, *Give a Clue* **[lida]**: separa pistas **imediatas** (entregues só por estar na cena, para o essencial que o jogador dificilmente procuraria) de pistas **por ação** (exigem o jogador declarar o passo). Dar uma **dica** da ação certa costuma ser mais satisfatório que dar a pista pronta, porque o jogador sente que deu o passo óbvio. Quando travam: esperar, depois insinuar a ação, e só no limite entregar a informação. Fonte: <https://pelgranepress.com/2020/09/16/see-page-xx-give-a-clue-giving-out-clues-in-gumshoe>. Os termos "core clue" e "lead" aparecem em resultados de busca da Pelgrane **[resumo]**: o essencial nunca depende de teste, e o cenário é organizado em encaminhamentos que ligam as cenas.

### Dedução e feedback (videogames)
- ***The Case of the Golden Idol***, entrevista com Andrejs Klavins, Game Developer **[lida]**: resposta em frases com lacunas e opções de encaixe funcionou melhor que texto livre; dizer só "certo ou errado" frustrou, então o jogo avisa quando faltam **duas lacunas ou menos** para acertar (recompensa quem está perto e reduz força bruta). Cenas **minimalistas**: só entra o que serve à solução ou a um desvio interessante, com mais de um caminho para a mesma conclusão. Quem conhece a resposta não consegue avaliar a dificuldade, por isso testaram 5 a 7 vezes vendo os jogadores em silêncio. Meta: o "aha!" em voz alta. Fonte: <https://www.gamedeveloper.com/design/case-of-the-golden-idol>
- ***Lacuna*** (Julian Colbus), "Detective game design problems" **[lida]**: o conflito central é história presa ao puzzle (quem trava abandona ou procura a solução). Soluções do autor: **modo de destaque** que realça objetos e pessoas com informação nova, **pistas redundantes**, e **ramificar em vez de bloquear** (erro leva a consequência, não a muro). Pedir ao jogador só a solução, não o raciocínio, e dar muitas combinações de resposta contra chute. Princípios: uma tentativa só, feedback limitado, evitar game over. Resposta errada pode redirecionar por um empurrão narrativo (um telefonema anônimo). Fonte: <https://gameworldobserver.com/2020/11/08/detective-game-design-problems>

### Só em resultado de busca **[resumo]**, a confirmar antes de usar
- *Vanishing of Ethan Carter*: descoberta "merecida" exige poder perder coisas.
- *Return of the Obra Dinn* (Lucas Pope): dedução como estreitar possibilidades; ele próprio achou algumas identificações difíceis demais. Não achei postmortem formal da GDC.
- *Life is Strange*: escolhas sem caminho "certo"; diários que registram escolhas. Não achei documento da Dontnod sobre como o diário guia. A orientação de objetivo que você citou é observação nossa, não fonte.
- Tunic (Shouldice, GDC 2023): segredos à vista e mistério como pilar.
- *Disco Elysium*: não achei nada confiável sobre o Gabinete de Pensamentos como guia de pistas.

## 2. Leitura para o Freyja

| Achado | Onde já estamos | O que sugere |
|---|---|---|
| ≥3 pistas por conclusão (Alexander) | Grafo exige ≥2 rotas independentes, verificado | Manter 2 como mínimo, subir para 3 nas conclusões que o playtest mostrar travadas |
| Pistas imediatas × por ação (Laws) | Tudo é por ação (perguntar/examinar) | Marcar no grafo as pistas **imediatas** (ao chegar ou entrar no local) para o essencial, para o jogador nunca começar sem rumo |
| Dica da ação certa antes da pista pronta (Laws) | Nenhuma | Encaminhamentos nas falas ("fale com Rosa sobre a rede") e painel de objetivo |
| Destaque do que tem informação nova (*Lacuna*) | Só o número de assuntos novos (commit `b15fa46e`) | Brilho no mapa só em quem tem encaminhamento ativo |
| Errar sem muro (*Lacuna*) | Entrega errada custa 3 ações, sem game over | Manter; considerar um empurrão narrativo após a 1ª entrega errada |
| Feedback de proximidade (*Golden Idol*) | Acusação mostra "sustentada" ou "chute" | Bom ponto de partida; evitar revelar a resposta |
| Cenas minimalistas, desvio com propósito (*Golden Idol*) | 28 pistas, com armadilhas (trap) e refutadoras | Cortar pista que dê atalho na maioria dos testes |
| Testar vendo em silêncio, 5 a 7 vezes | Protocolo da 161 | Já previsto; acrescentar anotar o **primeiro lugar onde o testador não sabe o que fazer** |
| Contingência que gera pistas novas (Alexander) | Relógio sem eventos | Ideia a avaliar: evento no meio do dia que reabre um encaminhamento |

## 3. Perguntas que a literatura deixa abertas

- Quantas pistas **imediatas** o Dia 1 precisa para o início não parecer largado? (calibrar no playtest)
- Dica dentro da fala ou no caderno? Laws favorece a dica como descoberta do jogador; *Lacuna* usa destaque visual. Testar os dois.
- Pistas falsas: Alexander recomenda pouco; nosso grafo tem armadilhas deliberadas (E26 a E29). Observar se geram frustração ou prazer.
