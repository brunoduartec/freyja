# 196 — Recriar itens de interior com Tripo

**Estado** — Cadeira INT-042, caixa aberta INT-102, caixote fechado INT-103, mesa INT-041 e grupo de livros INT-054 entregues

**Inventário de origem** — [Spec 184 e pranchas](../184-inventario-interiores/spec.md) · [CSV de origem](../184-inventario-interiores/inventario-interiores.csv)

**Controle de execução** — [Fila priorizada e baixas](fila-tripo.csv)

## Objetivo

Recriar os itens de interior da Ilha dos Trinta com o MCP do Tripo e substituí-los na ilha em entregas pequenas. Cada baixa registra o que entrou no jogo, onde entrou e como foi verificado.

## Ordem proposta

| Prioridade | Itens | Critério |
| --- | ---: | --- |
| P1 | 16 | Móveis e objetos com pelo menos dez usos cadastrados |
| P2 | 90 | Demais móveis e objetos em uso |
| P3 | 16 | Itens cujo conteúdo, interação ou possível vínculo narrativo precisa ser revisado antes da geração |
| P4 | 13 | Peças estruturais em uso, sujeitas a revisão de encaixe, colisão e navegação antes de entrar na ordem de produção |
| Fora da fila | 26 | Quatro itens já vindos do Tripo e 22 sem uso cadastrado |

A fila usa o número de ocorrências como critério padrão. Depois da cadeira e da caixa aberta, a próxima entrega é o **caixote fechado** (19), adiantado para formar um conjunto visual com a caixa aberta. Seguem **mesa** (25), **grupo livros** (22) e **banco madeira** (19). Registrar mudanças de ordem na fila.

## Variante fechada do caixote

Recriar o asset `pier_caixa_de_pesca_reaproveitada.fbx` como caixote fechado de mantimentos. Manter as dimensões, o pivô, a superfície de apoio e os encaixes do asset atual. Usar tábuas, cantoneiras e textura de madeira visualmente compatíveis com a [caixa aberta](evidencias/INT-102-caixa-galpao-do-cais.png). A imagem candidata é o conceito existente `43-caixote-de-mantimentos.png`, já copiado para a fila de aprovação.

O Unity confirmou 19 instâncias na Ilha v3, com oito no Armazém, seis no Galpão do cais e cinco na Venda. Validar a pilha do galpão em Play Mode e mostrar uma instância fechada ao lado da caixa aberta pela câmera de gameplay.

## Revisão do grupo de livros

Substituir o modelo agrupado INT-054 por seis volumes independentes em cada um dos 22 pontos de uso, com posição e rotação editáveis por livro. Compor cada conjunto sobre o móvel que o recebe. Em estantes, orientar as lombadas para o lado de acesso. Em superfícies abertas, ajustar a orientação ao acesso do jogador e à composição. Conferir o apoio de cada volume e a leitura das lombadas na câmera de gameplay em pelo menos uma mesa e uma estante.

## Aprovação visual por item

1. Consultar `Referencias/Assets_Freyja/` para a direção de arte. A coluna `referencias_visuais` reúne caminhos relativos à raiz do repositório. Essas imagens podem ser referências de estilo ou candidatas do próprio objeto. A biblioteca está presente no workspace original e seus arquivos não estão versionados.
2. Se já houver uma imagem adequada do item, selecionar essa imagem. Caso contrário, gerar uma imagem do item seguindo a direção de arte da biblioteca e o encaixe da peça existente. Registrar o arquivo exato em `imagem_entrada_tripo`, marcar `Aguardando aprovação` e mostrar a imagem ao Bruno.
3. Esperar autorização explícita para gerar o 3D daquele item com aquela imagem. Registrar a autorização em `aprovacao_imagem`. Se a imagem mudar, mostrar a revisão e aguardar nova autorização. Aprovação da spec não substitui a aprovação da imagem.
4. Depois da autorização, gerar via MCP do Tripo, integrar via MCP do Unity e validar todas as instâncias confirmadas. Após a baixa, enviar ao Bruno uma captura de uma instância na cena usando a câmera de gameplay.

## Requisitos

- **FR-001** — Manter uma linha por item de origem. Usar o ID estável para registrar a baixa e conferir o prefab ou arquivo para distinguir homônimos, como os dois pisos.
- **FR-002** — Antes de cada substituição, confirmar na versão atual da ilha os arquivos, locais e quantidade em uso. Registrar divergências em relação ao inventário e atualizar o escopo da linha.
- **FR-003** — Gerar o novo modelo via MCP do Tripo usando a imagem aprovada como entrada. Preservar sua função, encaixe e leitura na direção low poly da ilha. Quando houver texto, pista ou interação, conferir e preservar o conteúdo e o comportamento antes de substituir.
- **FR-004** — Usar o MCP do Unity para substituir todas as ocorrências confirmadas do item no cenário. Usar o MCP do Blender quando for necessário ajustar a malha, as UVs ou a textura. Conferir escala, orientação, colisão e interações aplicáveis, especialmente assentos e pontos de uso de NPCs. Validar na câmera de gameplay em Play Mode e registrar o resultado.
- **FR-005** — Registrar o caminho do asset novo, a referência da geração no Tripo, os locais e a quantidade substituída, a contagem final de triângulos, a maior dimensão de textura, a captura de exemplo no cenário, a evidência de validação e a data. Atualizar a referência no inventário 184 quando o item receber baixa.
- **FR-006** — Acompanhar cada item como Pendente, Em andamento, Bloqueado ou Substituído. Em caso de bloqueio ou substituição parcial, registrar o motivo ou as ocorrências faltantes na evidência. Usar Substituído somente após a validação de todo o escopo.

- **FR-007** — Usar malha low poly com detalhe suficiente para preservar a forma aprovada e texturas pequenas. Como referência inicial, usar até 2.000 triângulos por objeto comum e até 3.000 para móveis grandes ou peças com detalhes visíveis. Objetos pequenos e muito repetidos devem usar menos triângulos quando mantiverem a aparência. Usar texturas de até 256 × 256 px como ponto de partida e medir o resultado importado. Avaliar desempenho e aparência na câmera de gameplay.

- **FR-008** — Ao concluir cada geração no Tripo, informar ao Bruno os créditos cobrados por etapa, incluindo tentativas cobradas, o total do item e o saldo disponível consultado na conta. Registrar os valores na evidência do item.

## Aceite

- As 161 linhas do inventário atual estão na fila de controle com ID único e destino explícito. Das 139 em uso, 122 têm ordem de produção, 13 aguardam revisão estrutural e quatro já são do Tripo.
- O piloto entrega a cadeira integrada em todos os locais confirmados. A evidência permite conferir sua aparência e, onde aplicável, o uso como assento.
- Toda linha baixada aponta para a imagem de entrada aprovada e para uma captura de exemplo no cenário.
- Toda linha baixada tem 100% das ocorrências confirmadas substituídas e evidência suficiente para outro agente localizar o novo modelo e repetir a verificação.

## Premissas

O CSV de origem prevalece sobre a contagem histórica da descrição da spec 184. Os totais são ocorrências cadastradas, sujeitos à confirmação antes de implementar. A classificação P3 é uma triagem editorial para revisão de conteúdo e comportamento. Cada item mantém sua identidade no inventário mesmo quando tiver várias exportações ou usos.
