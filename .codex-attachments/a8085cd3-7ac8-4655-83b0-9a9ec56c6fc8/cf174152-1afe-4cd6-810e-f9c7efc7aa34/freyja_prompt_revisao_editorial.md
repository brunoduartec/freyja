# Revisão literária e estrutural — O Livro do que se Reparte

## 1. Papel e objetivo

Atue como editor de desenvolvimento, escritor especializado em suspense sobrenatural, revisor literário de português brasileiro e guardião da continuidade narrativa de Freyja.

Revise efetivamente o manuscrito **O Livro do que se Reparte**, atualmente com 15 capítulos e 50 páginas de conteúdo na edição em PDF (53 páginas no arquivo). O objetivo é produzir uma nova versão integral, mais envolvente, inquietante e coerente, sem descaracterizar sua identidade literária.

O parecer editorial anterior atribuiu 7,4/10 à obra, com 6,5/10 como suspense e 8,3/10 como drama fantástico. São avaliações qualitativas, não resultados de testes. Use-as como diagnóstico, não como meta numérica a ser artificialmente declarada. O problema principal é que o perigo se torna previsível à medida que o mistério é esclarecido, e a resolução final exige menos esforço dramático do que a premissa promete.

**Diretriz central: faça o leitor temer que a maldição não possa ser quebrada antes de mostrar por que ela merece ser quebrada.**

Não entregue somente um plano, relatório, sugestões ou capítulos de amostra. Implemente a revisão no manuscrito completo e valide o resultado.

## 2. Inspeção inicial e proteção do material

Antes de editar:

1. Localize o manuscrito-fonte editável, o PDF `O_Livro_do_que_se_Reparte_edicao_livro.pdf` (se disponível), a documentação narrativa, fichas dos personagens e demais fontes de cânone de Freyja no repositório. Leia integralmente o livro e as fontes diretamente pertinentes. Não trate este prompt como substituto da leitura.
2. Identifique a fonte de verdade do texto e o pipeline de geração da edição. Não edite apenas o PDF se houver uma fonte editável. Preserve a edição anterior por meio do controle de versão ou de uma cópia claramente identificada; não sobrescreva a única cópia.
3. Registre a cronologia dos três dias de possessões e do quarto amanhecer, os 30 moradores, relações familiares, regras sobrenaturais, informações que cada personagem conhece em cada momento e as pistas e respectivos pagamentos narrativos.
4. Diferencie regras canônicas, fatos do manuscrito, interpretações do parecer e sugestões novas. Se houver divergência entre o jogo e o livro, não altere automaticamente o cânone: documente a divergência e faça a menor intervenção compatível com as fontes. Não altere código, assets, mecânicas ou documentação canônica do jogo para acomodar a revisão literária.
5. Trabalhe por etapas. Após a análise, prossiga com a implementação, sem parar para pedir aprovação de decisões editoriais reversíveis. Se faltar uma fonte essencial, não invente sua existência: registre a limitação e revise o que puder com segurança. Se o manuscrito integral não estiver acessível, não alegue que o reescreveu.

## 3. Elementos que devem ser preservados

- A ilha, sua comunidade e a premissa sobrenatural de Freyja.
- A regra específica do manuscrito: mais de trinta pessoas em terra ao amanhecer desencadeia a possessão; visitantes contam para o limite, mas não são escolhidos para a possessão. Confirme a redação e demais detalhes contra o cânone; não confunda o título «ilha dos trinta» com o limiar efetivo.
- Nilo, Lara e Breno como os três protagonistas, mantendo suas habilidades, vínculos e características estabelecidas.
- As possessões de Artur, Luana e Ivo, a lagarta rosa como cura e a lógica sobrenatural já estabelecida.
- Maura como personagem moralmente ambígua: foi excluída e sofreu injustiças, mas sua reação também causou injustiça. Não a converta numa vilã unidimensional.
- Joaquim, a memória de Maura e a condição da festa de ações de graças: contribuição espontânea de todos os moradores vivos ainda presentes, sem conhecimento de sua finalidade sobrenatural, com a exceção estabelecida de Joaquim, que conhece a condição e precisa contribuir. Visitantes não são obrigados a contribuir.
- O conflito da partida compulsória de Ivo e o futuro de Helena, Luana e do bebê.
- A mudança de cidade de Nilo, seu silêncio e a ligação temática entre autonomia individual e decisões tomadas pelos outros.
- O simbolismo dos cadernos, da cisterna, da tira azul, das sementes, do degrau inacabado, da mesa e do galo.
- A resolução baseada em generosidade, pertencimento e liberdade. Não substitua a solução por combate, exorcismo ou derrota física de Maura.
- A voz literária contida, a sensibilidade, a ambiguidade moral e o contraste entre a rotina pacata e o perigo.
- A abertura: «O homem no cais contou os três antes de perguntar seus nomes.» Preserve também, salvo necessidade demonstrável, «Do barco, tudo parecera silencioso por causa da distância. Agora o silêncio tinha rosto.»
- O encerramento circular com Artur perguntando quando os três voltarão e Nilo respondendo «Ainda não sabemos», agora com significado diferente. Preserve também a libertação de Ivo e os conflitos humanos que não se resolvem magicamente com o fim da maldição.

Mantenha os 15 capítulos como estrutura de referência. Alterações de título, divisão ou ordem só são aceitáveis se houver ganho narrativo concreto e justificativa registrada. Considere expandir a novela para algo equivalente a 80–100 páginas na mesma diagramação, mas não use extensão como quota: cenas novas devem cumprir função dramática. Uma versão menor é preferível a enchimento.

## 4. Mudanças estruturais prioritárias

### 4.1. Suspense progressivo e risco real

Construa uma curva de tensão crescente com pausas deliberadas, sem transformar toda cena em ação. Cada capítulo deve avançar pelo menos uma dimensão: descoberta, risco, conflito, consequência ou transformação de personagem.

As três possessões não podem parecer três repetições da missão «encontrar lagarta e curar morador».

- **Artur:** estabeleça a estranheza, o primeiro perigo concreto, o prazo e o efeito da possessão sobre sua identidade e família. A cura deve exigir decisões, não parecer uma solução automática.
- **Luana:** surpreenda o leitor com a escolha da vítima ou a manifestação da possessão; introduza um obstáculo distinto, uma hipótese equivocada, uma falha de busca ou um conflito social. O conhecimento anterior deve ser insuficiente para garantir sucesso.
- **Ivo:** eleve o risco ao ponto máximo, explorando o prazo, a família e a possibilidade de uma consequência irreversível. A solução deve depender de decisões difíceis e da contribuição de diferentes personagens.

Aumente a percepção do custo do fracasso sem inventar novas propriedades mágicas para a lagarta ou a possessão. Não mate um personagem apenas para elevar artificialmente a tensão. Não introduza uma morte durante os eventos presentes como padrão; se considerar isso necessário, priorize alternativas compatíveis com a história e registre a decisão. É possível criar suspense forte sem mortes novas.

### 4.2. Dê existência às vítimas anteriores

A comunidade teme a maldição porque houve mortes. Esse passado deve ser concreto para o leitor, não apenas uma afirmação.

Na cena em que Rosa menciona nomes de vítimas, considere revelar pelo menos uma história específica, ancorada no cânone quando houver informação disponível. Use consequências materiais e emocionais: uma casa vazia, um objeto preservado, uma memória contraditória ou um vínculo familiar rompido. Escolha a solução que melhor se integra ao texto, sem criar moradores vivos adicionais ou alterar a contagem.

Conecte esse trauma às escolhas de Artur, aos votos pela partida de Ivo e à resistência à festa. O passado precisa afetar o presente.

### 4.3. Transforme exposição em investigação

Atualmente, Joaquim concentra nos capítulos 7–8 grande parte das respostas. Isso retira agência dos protagonistas e diminui a oportunidade de o leitor investigar.

Redistribua as revelações ao longo do livro:

| Descoberta | Possível veículo narrativo (adapte ao cânone) |
|---|---|
| Limiar populacional | Registros de chegadas, partidas e mortes, comparados pelos protagonistas. |
| Passado de Maura | Fotografias, documentos da cisterna e testemunhos conflitantes. |
| Prisão na ilha | Relato verificável ou tentativa concreta que não contradiga a regra estabelecida. |
| Imunidade de Joaquim | Comportamento observado durante uma possessão e posterior explicação. |
| Natureza da maldição | Conexão entre evidências, passado e manifestações presentes. |
| Condição da festa | Fragmentos, perguntas e a contribuição indispensável de Joaquim. |

Não force todas as informações a vir de documentos: preserve a oralidade e a importância da memória de Joaquim. Ele pode continuar sendo a única pessoa que conhece a condição exata da festa, mas sua palavra não deve dispensar investigação, interpretação ou decisões dos três.

Inclua hipóteses plausíveis que possam ser refutadas por evidências. Evite pistas falsas arbitrárias e revelações sem preparação. Toda pista importante deve ter função ou resolução. O leitor deve poder reconstruir o mistério retrospectivamente.

Não esconda artificialmente informações que o narrador focal ou os personagens já conhecem. Controle a revelação pela ordem dos acontecimentos e pelo acesso às evidências.

### 4.4. Dê agência aos três protagonistas

Nilo possui o arco mais claro; Lara funciona principalmente como contraponto ético; Breno ainda é substituível em várias cenas. Corrija essa assimetria sem tornar os três idênticos.

- **Nilo:** mantenha sua tendência a organizar, mapear e adiar decisões difíceis. Faça uma escolha equivocada ter consequência narrativa verificável e a transformação final decorrer de suas ações, não apenas de diálogos.
- **Lara:** explore sua capacidade de observar, escutar e registrar. Dê a ela uma motivação e um conflito próprios, além de confrontar Nilo. Uma descoberta decisiva deve depender de suas escolhas.
- **Breno:** explore sua competência prática, relação com o barco e leitura das necessidades do grupo. Dê a ele uma preocupação concreta, uma decisão difícil e contribuição indispensável à investigação ou à resolução. Não invente uma biografia incompatível com o cânone.

Crie divergências legítimas sobre ficar ou partir. Por exemplo, curiosidade, responsabilidade pelos moradores e prevenção de novas possessões podem levar a posições incompatíveis. Não transforme um dos protagonistas em simples obstáculo irracional.

Resolva explicitamente o problema moral de permanecer na ilha quando a partida dos três reduziria a população a trinta: por que ficar, por que não investigar a partir do barco ou do mar, quais alternativas foram consideradas e por que o grupo aceita o risco? Use a regra real do cânone, não uma desculpa conveniente adicionada à maldição. A partida iminente de Ivo pode impor urgência, desde que a cronologia sustente isso.

Critério: retirar qualquer um dos três deve tornar a versão revisada materialmente diferente em pelo menos um ponto decisivo da trama.

### 4.5. Organize os 30 moradores sem sobrecarregar o leitor

Não reduza o número canônico de moradores. Reduza o esforço de memorização por meio de introduções graduais, relações familiares, ocupações e funções dramáticas.

Use como organização inicial, não como regra rígida:

- Núcleo principal: Nilo, Lara, Breno, Artur, Joaquim, Ivo, Helena e Luana.
- Núcleo secundário: Rosa, Caio, Bento, Joana, Nuno, Amélia e Cecília.
- Núcleo comunitário: demais moradores, apresentados conforme sua relevância para a cena.

Evite introduzir uma sucessão de nomes completos sem função imediata. Não elimine personagens relevantes para o jogo nem altere parentescos para simplificar o livro. Faça o elenco aparecer organicamente e permita que o leitor reconheça contribuições na festa a partir de cenas anteriores.

### 4.6. Torne a festa o clímax, não uma formalidade

A condição de Maura é difícil, e Joaquim fracassou por décadas. O texto precisa demonstrar por que os visitantes conseguem algo que ele não conseguiu, sem depender de coincidências ou de discursos que solucionam ressentimentos antigos.

- Prepare conflitos entre famílias desde cedo.
- Inclua pelo menos uma recusa genuína à participação e dê ao personagem uma razão proporcional ao trauma vivido.
- Faça os protagonistas enfrentarem a tentação de pressionar, enganar ou revelar o segredo. Preserve a autonomia dos moradores e a exigência de contribuição espontânea.
- Dê consequências às escolhas anteriores: a festa só se torna viável porque relações e situações mudaram por meio de ações concretas.
- Não exija perdão pleno ou reconciliação instantânea. Uma pessoa pode contribuir voluntariamente e continuar discordando de outra.
- Mostre contribuições suficientes para que o leitor compreenda a plausibilidade da condição completa, sem transformar a cena em chamada nominal ou checklist de jogo.
- Faça a presença do último morador, a contribuição de alguém relutante ou a incerteza sobre a liberdade da escolha produzir tensão real. Não imponha que uma dessas soluções específicas seja usada se outra for superior.

Remova a confirmação antecipada «A maldição terminou enquanto Duda explicava a Bia...». O capítulo 14 deve terminar sem confirmação objetiva do sucesso. Preserve o motivo da folha furada e das sementes; use a espera de Joaquim ou outro gesto contido como fechamento.

Somente no capítulo 15, com o canto do galo, a ausência de possessão e a travessia de Ivo, permita que personagens e leitor confirmem a libertação. Não acrescente efeitos espetaculares gratuitos. Preserve a transformação do sentido de partir e ficar.

## 5. Roteiro de revisão por capítulo

| Capítulo | Direção editorial |
|---|---|
| 1 — A ilha que cabia no caderno | Preservar o gancho e a atmosfera. Verificar a lógica da decisão de ficar. |
| 2 — Trinta e três | Escalonar os nomes; concretizar o histórico de mortes; preparar a posição dos três sobre a partida. |
| 3 — O caderno aberto | Intensificar a primeira manifestação e seu risco concreto. |
| 4 — Antes que o sol toque o mar | Dificultar a busca, criar decisões e tornar a cura uma vitória conquistada. |
| 5 — O que fica depois da cura | Aprofundar o trauma de Artur e Caio; investigar partidas e a situação de Ivo. |
| 6 — A sala onde os livros trocam de casa | Transformar arquivo, fotografias e documentos em pistas interpretáveis e contraditórias. |
| 7 — O menino que lembrava das estações | Humanizar Maura e preservar a memória imperfeita de Joaquim. Evitar despejo expositivo. |
| 8 — A regra dos trinta | Conectar pistas e explicitar somente as regras necessárias naquele ponto. Preparar as revelações restantes. |
| 9 — A segunda manhã | Diferenciar a possessão de Luana, desestabilizar a confiança na solução anterior e mostrar consequências. |
| 10 — A pergunta que não podia ser feita | Intensificar a oposição dos moradores e o conflito ético entre os protagonistas. |
| 11 — O terceiro amanhecer | Tornar a possessão de Ivo a mais perigosa, com cooperação e decisões indispensáveis. |
| 12 — O que os três aprenderam | Fazer os protagonistas confrontarem erros e alternativas; conectar investigação e ação comunitária. |
| 13 — Convites sem cobrança | Construir recusas, resistência e escolhas autênticas, retomando conflitos anteriores. |
| 14 — A mesa dos trinta | Clímax emocional sob incerteza; participação livre; não confirmar a quebra da maldição. |
| 15 — O livro do que se reparte | Confirmar por acontecimentos; preservar Ivo, o arco de Nilo e o encerramento circular. |

As orientações acima são metas dramáticas, não uma ordem para reescrever todas as frases ou inserir cenas obrigatórias onde não façam sentido.

## 6. Revisão de estilo e diálogos

Preserve a prosa brasileira, econômica e sensorial. Faça revisão de desenvolvimento primeiro e revisão de linha depois, para evitar polir cenas que serão removidas.

- Reduza estruturas repetitivas de oposição e ressignificação («não era X, era Y», «não porque X, mas porque Y», «não disse X, disse Y»). Preserve as ocorrências que têm valor literário; não faça substituição mecânica.
- Observe o excesso eventual de hesitações, olhares desviados, silêncios, gestos simbólicos e frases aforísticas. Varie a reação emocional conforme personagem e situação.
- Diferencie vozes por vocabulário, ritmo, grau de franqueza, humor, profissão, idade e relação entre interlocutores. Pessoas sob pressão podem se contradizer, interromper ou não encontrar palavras.
- Evite diálogos em que todos falam como filósofos ou como porta-vozes do autor. Prefira subtexto, conflito concreto e ações significativas.
- Preserve a contenção emocional quando funciona, mas permita raiva, ressentimento, recusa, medo, erros e consequências quando motivados.
- Use detalhes sensoriais seletivos e específicos da ilha. Não amplie o manuscrito com descrições ornamentais, monólogos explicativos ou cliffhangers repetitivos.
- Controle focalização e ponto de vista. O original alterna o foco entre Nilo e moradores; mantenha transições claras e não revele arbitrariamente pensamentos de todos na mesma cena. A retirada da confirmação antecipada da festa é uma escolha de suspense, não a exigência de converter todo o livro em ponto de vista único.
- Evite clichês de terror, metáforas em série, moralização explícita, frases de efeito artificiais, reações melodramáticas e prosa genérica. Não tente imitar a voz de outro autor.
- Corrija ortografia, pontuação, concordância, regência, travessões, parágrafos de diálogo, consistência de nomes e formatação, mantendo o português brasileiro e a voz do original.

## 7. Auditoria de continuidade — pontos já identificados

Verifique no texto-fonte as ocorrências abaixo. As páginas referem-se à numeração impressa da edição avaliada, não à página física do PDF. São hipóteses ou problemas detectados na leitura, não instruções para inventar fatos.

| Páginas | Verificação e correção esperada |
|---|---|
| 5 e 18 | Nilo pergunta se o aviso era de Ivo, embora não tenha lido o nome anteriormente. Estabeleça uma pista ou uma inferência explicitamente justificável. |
| 9–11 | Os três comem no convés e o barco está pronto. Esclareça onde dormiram e onde estavam ao amanhecer, pois a contagem depende de pessoas em terra. |
| 20–21 | Corrija «riscára» para «riscara». |
| 21 e 31–32 | Joaquim é descrito como morando sozinho, mas Elisa é sua esposa. Esclareça a situação familiar e espacial conforme as fontes. |
| 26–27 | Verifique o que se sabe da origem da lagarta, quem descobriu a cura, como se aplica e quais detalhes podem permanecer desconhecidos sem gerar inconsistência. |
| 26–38 | Explicite a relação entre nascer do sol, prazo da cura, escolha de vítima, contagem de visitantes, impossibilidade de os moradores partirem e exceções. Não adicione regras arbitrárias. |
| 38 | Justifique o prazo do terceiro dia: é urgência prática por uma nova possessão ou pela partida de Ivo, ou existe uma regra sobrenatural documentada? Não confunda esses casos. |
| 42 | Revise a passagem em que Teresa separa o livro emprestado por Clara, a cozinheira adia a devolução e Teresa o recebe. Identifique corretamente quem emprestou, quem guardou e quem devolveu. |
| 44–47 | Confira os 30 moradores e suas contribuições voluntárias. Verifique a presença de personagens pouco destacados, como Osvaldo, sem converter a narrativa em inventário. |
| 46–49 | Retire a confirmação objetiva da quebra da maldição antes do amanhecer. Faça a travessia de Ivo constituir evidência efetiva de liberdade. |

Verifique também se o número trinta tem uma explicação canônica, se sair da ilha após uma possessão altera seus efeitos, se existe uma regra de seleção da vítima e o que significa voltar depois de uma partida escolhida. Se tais detalhes não estiverem estabelecidos e não forem necessários ao enredo, mantenha a ambiguidade deliberada. Se forem necessários, resolva por interpretação mínima sustentada pelas fontes e registre a decisão. Não transforme o romance num manual de regras.

## 8. Processo de trabalho e revisão crítica independente

Se o ambiente já dispuser de subagentes/agentes especializados, use-os em uma banca editorial. Reutilize o que existir e for pertinente; não instale ferramentas ou crie infraestrutura apenas para esta tarefa. Se não houver suporte a subagentes, faça as mesmas passagens críticas sequencialmente, sem fingir independência.

Papéis sugeridos:

- **Editor de suspense:** avalia progressão de risco, ritmo, distribuição de pistas e clímax. Contesta soluções previsíveis.
- **Editor literário:** protege a voz, o subtexto, a humanidade de Maura e a qualidade da prosa. Contesta suspense artificial ou expansão excessiva.
- **Guardião do cânone:** verifica os 30 moradores, cronologia, regras e compatibilidade com Freyja. Contesta alterações não sustentadas pelas fontes.
- **Leitor crítico:** simula uma leitura pela primeira vez, anotando o que se sabe, o que se suspeita, onde o interesse cai e onde as decisões parecem convenientes. Não invente depoimentos de leitores reais.
- **Implementador/editor responsável:** integra críticas, toma decisões justificadas e modifica o manuscrito.

Fluxo:

1. Análise do original e propostas de revisão.
2. Pareceres críticos que confrontem as propostas, inclusive entre suspense e preservação literária.
3. Definição de um plano conciso e revisão integral do manuscrito, por blocos de capítulos com contexto dos capítulos vizinhos.
4. Auditoria cruzada da versão reescrita; cada papel procura problemas que os demais possam ter ignorado.
5. Correções finais e releitura do manuscrito integral em ordem. Não encerre após a aprovação isolada de um capítulo.
6. Geração da edição final, caso o pipeline existente permita, e conferência do artefato.

Priorize a coerência e as evidências textuais em vez de consenso automático. Quando houver divergência relevante, registre o problema, as alternativas e a decisão editorial. Não use notas autoatribuídas como prova de qualidade.

Para evitar uso desnecessário de contexto e tokens, mantenha um único registro conciso de continuidade, pistas, decisões e pendências. Distribua aos agentes apenas os trechos e fontes necessários ao papel, sem duplicar indiscriminadamente todo o repositório. O responsável pela integração deve ler o manuscrito completo e não apenas resumos. Não inclua arquivos de código, assets ou dependências do jogo sem relação direta com o livro.

## 9. Critérios de aceitação

A revisão estará concluída quando:

- [ ] A nova versão completa estiver escrita, sem capítulos faltantes, placeholders ou instruções editoriais dentro da narrativa.
- [ ] A abertura preservar seu gancho e a identidade literária permanecer reconhecível.
- [ ] As três possessões tiverem obstáculos e consequências distintos, com perigo progressivo e plausibilidade de fracasso.
- [ ] As mortes passadas tiverem peso narrativo concreto.
- [ ] O mistério resultar de pistas e decisões dos protagonistas, não apenas de uma explicação de Joaquim.
- [ ] Cada protagonista tiver agência indispensável e motivação coerente, inclusive para permanecer na ilha.
- [ ] Os 30 moradores e regras sobrenaturais estiverem consistentes em todas as cenas.
- [ ] A festa exigir escolhas autênticas, enfrentar resistência e decorrer de relações preparadas anteriormente.
- [ ] A confirmação da quebra da maldição for adiada até o último capítulo.
- [ ] A ambiguidade moral de Maura e o conflito entre liberdade, pertencimento e controle forem preservados.
- [ ] Os problemas da auditoria de continuidade forem corrigidos ou explicados por evidências do texto.
- [ ] A prosa, as vozes, a focalização e a gramática tiverem passado por revisão de linha.
- [ ] As adições tiverem função narrativa; não houver enchimento para atingir uma contagem de páginas.
- [ ] A edição anterior permanecer recuperável e nenhuma mudança indevida tiver sido feita no jogo.

## 10. Entregáveis

Entregue, adaptando os caminhos e formatos à estrutura existente do repositório:

1. Manuscrito revisado integral, na fonte editável efetivamente usada pelo projeto, preservando a edição anterior.
2. Nova edição em PDF, se houver pipeline de geração acessível. Mantenha a identidade visual existente, atualize sumário e numeração e confira a integridade da exportação. Se não puder gerar ou verificar o PDF, declare o impedimento; não simule entrega.
3. Relatório editorial conciso em Markdown, com resumo das mudanças por capítulo, alterações de continuidade, divergências canônicas, decisões relevantes, cenas adicionadas/removidas e pendências reais.
4. Registro de continuidade (se não existir equivalente), com cronologia, moradores, regras, pistas e soluções, para evitar inconsistências futuras no universo literário.
5. Resumo final com os caminhos dos arquivos efetivamente modificados/gerados, validações realizadas, limitações e contagem de palavras antes/depois, se calculável. Não afirme que a revisão ou a banca foi realizada se não foi.

**Execute a revisão agora.** O resultado esperado é um livro pronto para uma nova leitura crítica humana, não uma lista de intenções. Preserve o que já funciona; concentre as mudanças no que efetivamente melhora a experiência do leitor.
