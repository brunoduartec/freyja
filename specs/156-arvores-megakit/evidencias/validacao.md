# Validação — árvores do MegaKit

- **Inventário.** 37 árvores ativas na cena principal. Foram substituídos 12 pinheiros do World Builder, 22 árvores de copa larga e 2 árvores da crista. O coqueiro da praia foi preservado, pois a edição Standard não inclui palmeiras. [Inventário](inventario.tsv) · [Substituições](substituicoes.tsv)
- **Origem.** FBX da pasta `FBX (Unity)`, texturas originais e licença CC0 da edição Standard do autor. Os materiais Built-in usam texel pontual, mipmaps, limite de 256 px na importação e recorte alfa nas copas. [Pacote](https://quaternius.itch.io/stylized-nature-megakit)
- **Piloto.** Comparamos `Pine_1` e `Pine_2`, com `CommonTree_1` no lugar do cipreste. O `Pine_2` deu uma copa mais cheia sem fechar a vista do mar. Foi escolhido para a crista e alternado com `Pine_1` na ilha. [Piloto A perto](piloto-a-perto.png) · [Piloto A longe](piloto-a-longe.png) · [Piloto B perto](piloto-b-perto.png) · [Piloto B longe](piloto-b-longe.png)
- **Resultado visual.** Capturas com a câmera de jogo, alvo 480×270 e reposicionamento temporário para repetir os enquadramentos. Corrigimos a base das duas árvores da crista após medir o contato com o piso. No resultado final, as 36 bases ficaram a até 4 cm do solo amostrado. [Antes perto](antes-perto.png) · [Depois perto](depois-perto.png) · [Antes longe](antes-longe.png) · [Depois longe](depois-longe.png)
- **Play Mode.** Seis trechos amostrados avançaram de 2,66 a 3,00 m em 60 passos pelo controlador real. As 36 instâncias tinham um modelo novo com materiais e texturas válidos, e as colisões originais foram preservadas. A sequência da crista cobre um trecho curto, com câmera reposicionada para enquadrar a copa. A vista do mar foi conferida nos quadros comparativos. O teste amostral deixa em aberto a cintilação ao longo de uma volta completa pela ilha. [Percurso](percurso-playmode.tsv) · [Checagem das instâncias](checagem-playmode.tsv) · [Sequência](percurso-crista.gif)
- **Editor.** Unity 6000.3.25f1. Cena reaberta sem alteração pendente. Console com zero erros após a verificação. O diff preserva apenas 36 documentos de instâncias originais alterados e acrescenta 36 instâncias do MegaKit e suas 36 referências de Transform.

## Integração

A revisão `bf761145` incorporou a main com as specs 154 e 155. A resolução por IDs da cena preservou todos os registros da main fora das árvores. A reabertura e a repetição dos seis trechos confirmaram as 36 substituições e zero erros no Console, com dois avisos. A main recebeu a revisão por fast-forward, com conteúdo da cena conferido após a integração.

## Correção das dimensões

Foram medidas cinco variantes CommonTree e cinco TwistedTree. A TwistedTree_1 teve a maior relação entre largura da copa e altura (0,86). A copa foi medida no plano horizontal a partir dos vértices acima dos 40% inferiores da malha. Após normalizar a altura, a escala horizontal de cada instância foi ajustada para recuperar a largura medida na árvore original. A folhagem usa a textura neutra do pacote com verde-oliva.

- As 22 árvores de copa larga passaram da mediana de 2,95 m para 5,66 m. O pinheiro da crista passou de 2,17 m para 3,09 m.
- As 23 alturas coincidiram com as do inventário original à precisão de 1 mm. As 36 bases verificadas ficaram a até 2,5 cm do solo amostrado.
- A cena foi reaberta no Unity 6000.3.25f1. Em Play Mode, os seis trechos amostrados foram percorridos e o Console registrou zero erros. As capturas de perto e de longe usam a câmera de jogo em 480×270, temporariamente reposicionada.
- [Medidas por instância](dimensoes-correcao.tsv) · [Crista de perto](copas-corrigidas-perto.png) · [Crista de longe](copas-corrigidas-longe.png) · [Checagem](checagem-correcao-playmode.tsv) · [Percurso](percurso-correcao-playmode.tsv)
