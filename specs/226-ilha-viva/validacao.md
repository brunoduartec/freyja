# 226 · Validação na Ilha_Principal

Unity 6000.3.25f1, Built-in, Play Mode em 21/12/2026. [Comparação em cinco horários](comparar.html) com a câmera Cais Gameplay Camera. Os controles Living Coast, Atmosphere e Finishing ficam em Coastal Sun → Coastal Day Night. As três opções começam ligadas.

## Ciclo dia/noite

- [1.164 amostras](evidencias/ciclos.csv) com prévia a cada cinco minutos e nos dois lados da meia-noite. Foram 291 por combinação, com os grupos desligados e cada etapa cumulativa. Sol, força das sombras, luminância do equador usada pela exposição e soma da intensidade dos lampiões coincidiram nas quatro séries. Os 70 lampiões seguiram suas curvas individuais, incluindo atrasos. A névoa e os feixes zeraram das 21h às 3h.
- [Calendário e interações](evidencias/playmode.txt). O relógio percorreu 24h a 10× em cada configuração. A pausa manteve 8h por 15 quadros. A abertura passou pela tempestade e chegada, a virada passou pela meia-noite e ambas terminaram às 8h sem prender a prévia. As sequências foram aceleradas a 3×. O teste chama as sequências diretamente.
- [Antes e depois](evidencias/amostras.csv) no cais e no largo às 0h, 6h, 12h, 18h e 21h. Os valores dos três controles de luz coincidiram também com o registro anterior à implementação. A primeira coleta recuou a hora real e gerou o aviso de regressão das agendas. As demais usaram apenas a prévia, em nova sessão. O erro não reapareceu.

## Inspeção visual

- [Calmaria](evidencias/copaCalm.jpg), [vento forte](evidencias/copaStrong.jpg) e [visibilidade sob a copa](evidencias/encoberto.jpg). Raiz imóvel. Brisa de intensidade 0,55 criada em execução se faltar o controlador. [Espuma e gotas](evidencias/coast9.jpg) usam o contato com obstáculos visíveis. A amplitude dos barcos acompanha as rajadas.
- [Venda](evidencias/loja3.jpg) sem névoa, [Artur](evidencias/artur3.jpg) em conversa e [aviso de embarque](evidencias/pista3.jpg) inspecionado nas quatro combinações. As imagens registram a câmera sem os painéis sobrepostos.
- [Sombra anterior](evidencias/shadowNo.jpg) e [filtrada](evidencias/shadowYes.jpg) no mesmo quadro. A penumbra usa profundidade em tela. Os feixes são localizados na copa mais próxima. A cor ambiente deriva da paleta do céu, preservando o equador e a luminosidade da luz superior. Textura triplanar nas encostas baixas preserva a geometria. O preset mantém a oclusão existente.

## Limites

C# compilou e os quatro shaders ficaram sem erros. O Console já apresentava erros de metadados no pacote imutável UnityGLTF e avisos de animações Studio reaproveitadas. Não houve mudança de pacote, cena ou prefab. As medianas das cinco medições curtas no Editor foram de 5,22 para 5,26 ms no cais e de 7,15 para 6,64 ms no largo. Há variação entre tomadas. São amostras de 10 quadros por horário, sem medição de GPU ou build final. Capturas em 960 × 540 e janela de jogo em 867 × 415.
