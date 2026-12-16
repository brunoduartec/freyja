# Armazém modular reutilizando as peças do Unity

**Branch** `172-armazem-modular`

**Data** 08/12/2026

**Estado** Aprovada em 08/12/2026. Validada em 08/12/2026

## Objetivo

Substituir o "Armazém do cais (apoio em terra)" por uma montagem modular,
com o exterior da imagem enviada em 08/12/2026 e o interior seguindo
`plantas-freyja.pdf`, sem duplicar peças que o Unity já tem.

## Observado

- Armazém atual: cerca de 6 × 5 m, peça única sem interior, porta voltada
  para o cais.
- Biblioteca, cena `18 · Armazém em terra`: 5,4 × 3,6 m, exterior muito
  próximo da imagem.
- Unity: peças modulares em `B2Modular158` (alvenaria, janela, portadas,
  piso, telhado, chaminé, lanterna, móveis) e `CaisModular171` (mesa de
  registro, caderno, mesa de triagem, estante, redes, barril, caixas).
- O PDF tem 27 plantas e nenhuma se chama "armazém".

## Proposta a confirmar

**Planta de referência:** página 18, "Galpão do cais", 9 × 7,2 m: duas
portas duplas, faixa central livre de 1,8 m e as zonas Reparo, Registro,
Carga e Pescado, com cinco janelas.

- A porta "píer" fica voltada para o cais, onde está a porta atual; a porta
  "rua" fica no lado oposto. A planta é girada sem espelhar.
- A fachada do cais segue a imagem: paredes claras, cunhais e embasamento
  de pedra, portão verde com ferragens, respiro treliçado, lanterna, corda,
  barril e caixas. Telhado de telha com chaminé.
- O galpão de 3,6 × 3,6 m da entrega 171 permanece como está.

## Regra de reaproveitamento

- **RF-001** Referenciar os FBX e materiais existentes no lugar onde estão,
  sem copiar arquivos nem criar materiais equivalentes.
- **RF-002** Antes de exportar qualquer peça, registrar uma tabela com cada
  item da fachada e da planta: reutilizado, composto de peças existentes ou
  ausente.
- **RF-003** Exportar da biblioteca somente as ausentes, para
  `Art/Environment/ArmazemModular172/`. Candidatas: portão de carga,
  guarnição, painel com vão de carga, empena, motor no cavalete, tanque e
  banco alto.

## Cenários e aceite

1. **Fachada** — quem chega do cais reconhece a construção da imagem.
2. **Percurso** — o jogador entra por uma porta, percorre a faixa central,
   alcança as quatro zonas e sai pela outra.
3. **Planta** — uma vista de cima mostra móveis e vãos nas posições da
   página 18, com tolerância de um passo da grade (0,9 m).

## Requisitos de integração

- **RF-004** Montar um prefab e substituir o armazém na cena principal,
  desativando a peça antiga sem apagá-la, com alternância no menu como no
  cais.
- **RF-005** Configurar colisões, luz interna e navegação; ajustar os
  pontos de local e o waypoint do armazém.

## Critérios de sucesso

- **SC-001** Nenhum FBX ou material novo repete um já existente no projeto.
- **SC-002** O percurso do cenário 2 passa em Play Mode, com o protagonista
  de 1,80 m, sem travar nem atravessar geometria.
- **SC-003** Compilação e Console sem erros novos da integração.
- **SC-004** Restaurado o armazém anterior, a cena volta ao estado de partida.

## Fora desta entrega

Interação com portas, caderno ou objetos de missão; telas ilustradas;
mudanças no galpão e no píer da 171; forro.

## Riscos e divergências

- 9 × 7,2 m é bem maior que o lote atual. Conferir terreno, caminho e
  vizinhos no plano; se não couber, propor 7,2 × 5,4 m antes de montar.
- A fachada da imagem e a da biblioteca têm 5,4 m. Em 9 m, a empena e o
  telhado precisam de nova composição e as proporções mudam.
- A imagem mostra uma janela lateral e uma porta; a planta pede cinco
  janelas e duas portas. Prevalece a planta.
- O catálogo da 152 descreve o armazém como "receber, separar e guardar";
  a planta adotada o substitui.
- A página 18 se chama "Galpão do cais". Se houver outra referência para o
  interior do armazém, ela substitui esta proposta.
