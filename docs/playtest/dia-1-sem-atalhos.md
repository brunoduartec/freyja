# Dia 1 · validação funcional no Unity 6

Base `1db86187`, Editor 6000.3.25f1 no Linux. Partida iniciada pelo título com Novo jogo, controle por teclado e salvamento separado. A avaliação considera somente o funcionamento.

## Primeira partida

| Trecho | Resultado | Evidência |
|---|---|---|
| Fuga e embarque | Passou | Segui a guia com WASD e usei E para embarcar. [Hotel](dia-1/01-hotel.png) · [Embarque](dia-1/02-embarque.png) |
| Tempestade | Falha visual | Surgiram blocos pretos sobre o barco e o remo. A cena prosseguiu. [Captura](dia-1/03-tempestade.png) |
| Chegada | Passou | Os dois vultos apareceram no cais. O grupo entrou na cabine e desembarcou antes do galo. [Convés](dia-1/04-chegada.png) · [Cabine](dia-1/05-cabine.png) · [Cais](dia-1/06-desembarque.png) |
| Resgate de Breno | Passou | A corda escapou, usei H para pedir ajuda e alternei segurar e soltar E conforme os avisos. Artur contou 32 e depois 33. [32](dia-1/07-contagem.png) · [Corda](dia-1/08-resgate.png) · [33](dia-1/09-breno.png) |
| Caderno e registro de Ivo | Passou | Tab abriu os registros do cais. Examinei o aviso com E. [Caderno](dia-1/10-caderno.png) · [Aviso](dia-1/11-aviso.png) |
| Investigação com Nuno | Passou | Nuno explicou a marca no aviso. O caderno registrou o depoimento e o jogo ofereceu seguir até Luana ou procurar Rosa e Caio. Apareceu “Partida salva”. [Conversa](dia-1/12-nuno.png) · [Objetivo](dia-1/13-objetivo.png) |

O objetivo dizia “Armazém do cais” e o lugar se identificava como “Galpão do cais”. Examinar o aviso ali fez a missão avançar. Até essa escolha, não vi instrução explícita para ler a folha de Artur. O aviso que li era o de embarque de Ivo.

A sessão ficou aberta durante uma interrupção e o relógio do jogo avançou até o encerramento da campanha. A parte sem controle do jogador fica fora da validação.

## Retomada manual · nova partida

A opção Continuar do encerramento levou à tempestade e a outro resgate. Repeti a corda, li o aviso de Ivo e conversei com Nuno. Ainda não confirmei a identidade do possuído.

| Verificação | Resultado | Evidência |
|---|---|---|
| Sair para o título | Passou | A pausa confirmou a partida salva e o título mostrou o mesmo dia e horário. [Confirmação](dia-1/15-salvo.png) · [Título](dia-1/16-titulo.png) |
| Continuar | Passou nos itens comparados | Nilo voltou à mesa do aviso. O objetivo, a pergunta sobre Luana, as duas pistas relacionadas e os três registros recentes coincidiram. [Antes](dia-1/14-antes.png) · [Posição](dia-1/17-retomada.png) · [Depois](dia-1/18-depois.png) |
| Orientação junto a Artur | Parcial | O Armazém é outro prédio acima do Galpão. Ao lado de Artur, E oferece conversa. Ao deslocar Nilo junto à mesa, aparece “Ler o registro antigo”. A resposta diz que falta saber qual dia procurar. [Artur](dia-1/19-artur.png) · [Comando](dia-1/20-registro.png) · [Resposta](dia-1/21-resposta.png) |

O aviso no balcão não identifica a folha pelo nome de Artur. A cena posterior confirmou que são documentos diferentes. A retomada aconteceu de manhã, logo após a primeira escolha de investigação.

## Retomada automática

`ResumeGameTests.TheIslandComesBackAsItWasSaved` passou em Play Mode após as correções. O XML da execução registrou um teste aprovado, zero falhas e zero ignorados.

- Jogo — ao retirar um morador, a campanha mantinha o controlador inativo na lista de rotinas. Agora cancela e remove o registro antes de desativar o objeto.
- Teste — a partida de exemplo omitia uma orientação gerada pela etapa já registrada. A comparação continua exigindo igualdade de todas as pistas.
- Teste — a busca por caminho encontrou o modelo que a campanha preserva desativado. O diagnóstico confirmou que o objeto e o controlador estavam inativos. O teste exige que o modelo exista e verifica diretamente que ele está desativado e inativo na hierarquia.

## Investigação depois de Continuar

- Encontrei [Rosa junto à fonte](dia-1/22-rosa.png). Perguntei pela rede de Celina. [Rosa indicou o registro do cais](dia-1/23-celina.png) e o jogo confirmou o depoimento no caderno.
- De volta ao Armazém, a câmera mostrou [uma folha caindo](dia-1/24-folha.png) no cais. [Artur mandou Caio voltar ao barco](dia-1/25-artur-caio.png) e [Caio respondeu que morava ali](dia-1/26-caio.png).
- **Há um aviso claro para ler a folha de Artur.** A câmera [destaca a folha no chão](dia-1/27-chao.png). O controle volta no píer com [“E Examinar folha rasgada”](dia-1/28-examinar.png) já disponível. Não precisei procurar o ponto de interação. [Leitura comum](dia-1/29-lista.png) e [ampliada](dia-1/30-ampliada.png) mostraram Caio, Clara e Raul riscados.
- O [caderno](dia-1/31-antes-folha.png) abriu a pergunta sobre os nomes riscados e indicou procurar o dia de Celina no Armazém. O [mapa](dia-1/32-mapa.png) continuou com o salão como destino.

### Segunda retomada no Dia 1

O horário da [confirmação](dia-1/33-salvo.png) e o do [título](dia-1/34-continuar.png) coincidiram. Ao continuar, [Nilo voltou ao píer](dia-1/35-pier.png) junto à folha, com o mesmo comando. A [pergunta, os próximos passos e os três registros recentes](dia-1/36-depois-folha.png) coincidiram com os de [antes](dia-1/31-antes-folha.png). Artur não estava mais ao lado da folha. Encontrei-o depois no Armazém. Não confirmei se essa mudança de posição era esperada.

No Armazém, [E ofereceu a comparação](dia-1/38-comparar.png). A [contagem](dia-1/39-contagem.png) incluiu os nomes riscados nos 33. Nova interação mostrou [o registro de Celina](dia-1/40-registro-celina.png), com 31 pela manhã e 30 à tarde. O caderno registrou as duas descobertas e [indicou a oficina em ruínas e o caminho pela mina até Joaquim](dia-1/41-oficina.png).

## Cinco dificuldades observadas até o registro, em ordem de impacto

1. O objetivo aponta o Armazém para o aviso de Ivo, mas há dois prédios distintos e o aviso fica no Galpão. Usar o nome da placa ajudaria a localizar a primeira pista.
2. [No Galpão](dia-1/37-galpao.png), o piso continua visualmente onde a parede desaparece. Voltei a entrar tentando atravessar o píer. Consegui sair pela porta em mais de uma tentativa. Manter a soleira visível ajudaria.
3. A pista da oficina fica abaixo do trecho inicial da página. O mapa ainda indica o salão. Um indicador de texto abaixo da área visível ajudaria.
4. A orientação sugere Rosa no cais. Encontrei-a junto à fonte. Indicar que ela circula evitaria uma busca restrita ao cais.
5. Os blocos pretos na tempestade encobrem parte da ação do remo. A causa visual ainda precisa de diagnóstico.

Essas sugestões não alteraram falas, ritmo ou dificuldade. A corda foi recuperável com a ajuda oferecida em tela. Não há base para julgar os demais desafios neste trecho.

## Mina até a interrupção

Encontrei a Ruína dos mineiros, recolhi o pé de cabra e [examinei a bancada](dia-1/43-bancada.png). A bancada informou que alguém levou o chapéu do prego marcado “planta”. Na entrada da mina, [soltei as tábuas com E](dia-1/44-tabuas.png). O jogo confirmou a abertura e deixou Lara e Breno do lado de fora. Entrei e [caminhei pela galeria escura](dia-1/45-mina.png). Um pilar encobriu Nilo em alguns pontos.

Junto aos carrinhos, a interação com uma alavanca informou que Nilo não a puxaria sem uma planta. A interrupção do acesso aos controles deixou a sessão avançar sozinha até o fim do terceiro dia. Esse trecho não foi jogado nem validado. Permanecem sem teste o chapéu e a planta, acender a luz, encontrar Joaquim e os dois desfechos pedidos para o Dia 1.

## Opção gráfica Superleve

A opção em Configurações → Qualidade renderiza a cena com metade da largura e altura, mantém a interface na resolução da tela, desliga sombras e reflexos automáticos e deixa de desenhar grama e flores decorativas. Os níveis anteriores continuam disponíveis. A aparência é intencionalmente simplificada para teste funcional.

Na cópia isolada, `SamplingTest.Compare` passou no Unity 6000.3.25f1. Conferiu a resolução da câmera e a retirada da vegetação em Superleve, a renderização e a volta às qualidades Baixa, Média e Alta. [Captura da ilha em Superleve](dia-1/46-superleve.png). A cópia de teste era anterior à branch atual.

Na branch atual, o Editor compilou e abriu o jogo. Escolhi Superleve pelo menu, conferi o título, as legendas na abertura e o comando de movimento no hotel. A partida ficou pausada no hotel. A mina, os documentos e as demais cenas ainda precisam ser conferidos com essa qualidade. Não há medição de desempenho.

### Nova tentativa em Superleve

Em Play Mode, percorri o corredor do hotel com WASD, embarquei com E e acompanhei a chegada. O resgate de Breno funcionou com a ajuda de Lara e os comandos de puxar, soltar e esperar a onda. As instruções permaneceram legíveis e Breno chegou ao cais.

Ao tentar ir ao Galpão, o controle da área de trabalho expirou. As tentativas posteriores de reconexão também expiraram, inclusive depois de parar a captura. O Editor continuou em execução sem que eu conseguisse observar ou pausar a partida. A investigação, a mina e os dois desfechos continuam pendentes nesta tentativa. Nenhum trecho ocorrido durante a perda de controle foi considerado testado.

### Partida reiniciada em Superleve

Recomecei pelo menu e acompanhei a abertura sem pular. No resgate, usei as instruções de ajuda e corda exibidas na tela. Artur contou 32 e depois 33. Li o aviso de Ivo, conversei com Nuno e Caio e encontrei Ivo perto da escadaria. Ele explicou o conserto e indicou procurar Mauro na horta para obter uma cunha. Encaixei as pedras circular, quadrada e triangular nos respectivos vãos. Examinei também a marmita, que estava cheia e com o nó ainda fechado.

Encontrei a entrada da mina no mapa e vi as tábuas bloqueando a passagem. O comando para examiná-las apareceu, mas não observei resposta às tentativas nesta partida. Não obtive o pé de cabra nem entrei na mina nesta tentativa. O caderno indicava buscar a cunha com Mauro e perguntar a Luana sobre a marmita. A horta ainda não tinha nome no mapa, e não consegui encontrar Mauro. Cheguei ao salão indicado, mas não conversei com Luana antes do anoitecer.

Ao fim do dia, o jogo anunciou a morte de Raul Marçal. Vi Lara e Breno deitados na cabine do barco e Nilo permanecer no cais. A fala de Breno ainda usa a palavra “bote”. Esta partida chegou ao fim do Dia 1 sem uma entrega ou cura. Não identifiquei o possuído. A tentativa não valida os dois desfechos solicitados, a planta, a luz da mina ou o encontro com Joaquim. Não foram feitas novas capturas para esta tentativa.
