# Props para as ações dos moradores

Proposta de produção · 16/12/2026 · Nenhuma das 12 combinações abaixo foi aprovada em jogo.

**Primeiro teste ao retomar:** abrir o perfil de Ivo no Freyja Studio, selecionar `Walk_Carry_Loop` e encaixar `Caixa_Mudas`. O modelo já está preparado. Verificar se a mão de apoio acompanha a borda durante um ciclo completo. Depois, repetir com Rosa na ilha. Esse teste pode começar antes de qualquer geração no Tripo.

## Fila de produção

A ordem considera quantas rotinas podem reaproveitar a peça. Os números na última coluna remetem ao [guia das 27 ações](../../ACOES-FREYJA-STUDIO.md). Os códigos INT identificam peças do [catálogo de recortes](../../output/pdf/Freyja-Tripo-Interiores-114-Recortes.pdf).

| Ordem | Prop | Primeiro caminho a testar | Moradores e ações |
|---|---|---|---|
| 01 | Caixa vazia | Testar a caminhada com `Caixa_Mudas`. Para a versão final, extrair a caixa com pegas de INT-077 e retirar os tubos. | André, Rosa e Nuno · 02–04 |
| 02 | Peixe avulso | Lote 23, peça 1. Usar o mesmo peixe na mão, na bancada e como carga repetida na caixa. | André, Rosa e Vítor · 01, 04, 09 |
| 03 | Pão avulso | Isolar um pão de INT-020 ou INT-007. Conferir a face que estava encostada no cesto. | Joana e Rita · 01, 04, 06 |
| 04 | Cesto vazio | Testar o `Cesto` do Studio pela alça. Comparar com INT-106 se a pega não funcionar. | Dalva, Duda e Joana · 02–04, 14, 23 |
| 05 | Lápis | Lote 23, peça 2. Alinhar a ponta com papel apoiado antes de testar caderno na outra mão. | Artur, Rita e Bia · 05, 16, 20 |
| 06 | Caderno aberto | Conferir INT-057 e o caderno de INT-036. Usar páginas sem pistas para desenho e aula. | Artur, Bia e Duda · 05, 16, 20 |
| 07 | Chave de oficina | Inspecionar INT-071 e INT-076. Criar uma peça avulsa se não houver uma chave inteira com cabo utilizável. | Raul e Marina · 10, 11 |
| 08 | Martelo | Conferir cabeça e cabo no painel INT-071. Validar o gesto de reparo antes de detalhar a peça. | Nina e Raul · 10 |
| 09 | Colher de pedreiro | Modelada em 22/12 (`ColherPedreiro`), na mão esquerda. Conferir a pega em jogo e atualizar o catálogo de props do Studio. | Ivo · 25 |
| 10 | Concha de cozinha | Inspecionar INT-019. Adaptar o utensílio se tiver profundidade e cabo adequados para servir. | Clara e Elisa · 13 |
| 11 | Vasilha | Preparar a tigela de `Loucas_Tripo`. Testar na mesa antes de criar outra versão para transporte. | Clara, Rosa e Caio · 13, 27 |
| 12 | Ovo avulso | Extrair um ovo de INT-123. Repetir a unidade para representar diferentes quantidades no cesto. | Dalva · 01, 14 |

## Como decidir o que mandar ao Tripo

- [ ] Conferir os [props preparados](../../Freyja/Assets/_Project/Studio/Prepared/Props/props.json) e testar a pega com um modelo existente. Os 114 FBXs recortados têm uma malha cada. Um objeto visível no conjunto pode estar incompleto atrás ou por baixo.
- [ ] Marcar cada peça como **reutilizar**, **recortar**, **modelar** ou **aguardar animação**. Registrar o motivo quando o modelo atual falhar.
- [ ] Conferir os GLBs já recebidos antes de gerar. O [lote 23 no ZIP](../../output/Freyja-Props-Tripo-21-23.zip) contém peixe, lápis, giz, bola, massa e gaze. Só peixe e lápis estão entre os 12 prioritários. Os lotes 21 e 22 podem esperar para o teste de transporte.
- [ ] Se houver outra rodada, agrupar seis peças avulsas por imagem, com silhuetas separadas e ordem registrada da esquerda para a direita. Evitar gerar novamente um conjunto inteiro para obter um único item.
- [ ] Bruno gera os GLBs no Tripo. Na volta, conferir a [ordem de recorte](../../output/Freyja-Props-Tripo-21-23.zip), separar no Blender, revisar escala, material e pivô, exportar e preparar cada prop na biblioteca do Studio.

## Primeiro teste completo na ilha

1. **Galpão, 14h.** André deposita o pescado. Rosa espera a liberação da posição e pega a caixa. Configurar a aproximação, a pose e a marca da caixa na bancada de triagem INT-061.
2. **Caminho, 15h30.** Rosa parte para a venda. Conferir as duas mãos em partida, curva e parada. Em Ivo, os punhos ficam a 39–40 cm no clipe, e a caixa de teste mede cerca de 36 cm de largura. Medir de novo em Rosa.
3. **Venda.** Rosa deposita a caixa no balcão INT-064. Bento atende pelo lado interno. O volume deve aparecer uma única vez em cada etapa.
4. **Interrupção.** Iniciar conversa durante a pega, o percurso e a entrega. Verificar retomada, liberação das posições e ausência de objetos duplicados ou presos à mão. Se um morador faltar, o outro precisa conseguir sair.

A [auditoria de animações](../../output/pdf/Freyja-Studio-Animacoes-Disponiveis.pdf) confirmou que `PickUp_Table` usa a esquerda para uma peça leve. A caixa ainda exige levantar e baixar com as duas mãos. Conferir também o apoio dos pés em `Farm_Harvest` e `Fixing_Kneeling` antes de atribuir falhas ao modelo.

**Registro por teste** — peça, morador, arquivo, clipe, mão principal, pivô, posição e rotação locais, escala, instantes de pegar e soltar, captura pela câmera do jogo e pendência restante.
