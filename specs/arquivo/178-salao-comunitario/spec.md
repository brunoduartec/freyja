# Salão comunitário e escola, modular com interior

**Branch** `178-salao-comunitario`, a partir da `main` local (com 176 e 177)

**Data** 09/12/2026

**Estado** Rascunho, aguardando aprovação.

## Objetivo

Montar o salão comunitário da ilha v3, com a escolinha dentro, usando o kit
modular. O interior segue a página 15 de `plantas-freyja.pdf` (dados em
`planta.md`), no mesmo fluxo da casa dos Gomes (176) e da venda (177).

## Observado

- GDD: o salão fica no largo, junto da venda, e é um dos cinco interiores da
  primeira versão. No dia 1 o jogador consulta nele uma fotografia ampliada.
  Ligadas a ele: Sara e Luana (escola), Amélia (chaves, fotos e arquivo),
  Teresa (troca de livros) e Cecília (reuniões e avisos).
- Na v3 o salão é um bloco provisório no lote "Salão comunitário e escola",
  em (13; −5), de 11 × 11 m.
- Página 15: base 10,8 × 7,2 m, um piso, cinco cômodos (sala de aula, hall,
  banheiro, reuniões e livros, arquivo de Amélia), entrada dupla de 1,6 m na
  fachada, quatro portas internas e oito janelas.
- **Divergência:** o GDD fala em 11 × 11 m e a planta em 10,8 × 7,2 m. Sigo a
  planta e registro a divergência na validação.
- Janelas e a entrada caem no meio dos painéis de 1,8 m do kit B2. As portas
  internas em y = 1,6 e x = 9,45 ficam até 0,2 m fora do meio do painel
  (mesmo desvio aceito na 176). A porta dupla precisa de vão de 1,6 m, que o
  kit não tem.
- A biblioteca de interiores já tem quadro de aula, fotografia do salão, mesa
  coletiva, bancos, cadeiras, armários, estante, cabideiro, livros, pia e
  caderno. Não tem carteiras escolares, globo, mapa da ilha, mural de avisos,
  armários de arquivo, caixas de fotos nem vaso sanitário.

## Requisitos

- **RF-001** Reaproveitar B2Modular158 e as peças das entregas 171 a 177.
  Exportar da biblioteca o que já existe lá. Modelar só o que faltar
  (candidatos: carteira, globo, mapa, mural, arquivo de gavetas, caixas de
  fotos, vaso, porta dupla). Registrar tudo em `pecas.md`.
- **RF-002** Prefab `Salao_178` no lote do salão, com a fachada para o largo.
  O bloco provisório fica desativado, com troca pelo menu e a escolha gravada
  no `layout.json`.
- **RF-003** Colisão em paredes e móveis. Circulação livre entre a entrada,
  a sala de aula, as reuniões e o banheiro. A porta do arquivo fica fechada
  e com colisão (trancada).
- **RF-004** Janelas acesas à noite, como nas casas da vila.
- **RF-005** Portas, janelas e móveis conforme a planta. A fotografia de
  consulta fica na parede das reuniões, sem interação nesta entrega.

## Cenários e aceite

1. **Largo**: vê-se o salão com a entrada dupla e as quatro janelas da
   fachada.
2. **Escola**: entrar, ir à sala de aula, passar entre as carteiras até o
   quadro e voltar.
3. **Reuniões**: do hall, entrar nas reuniões, contornar a mesa comprida e
   chegar à fotografia; a porta do arquivo não abre.
4. **Banheiro**: entrar e sair.
5. **Planta**: a vista de cima coincide com a página 15, com tolerância de
   0,9 m.

## Critérios de sucesso

- **SC-001** Nenhum FBX ou material repete um que já existe.
- **SC-002** No Play Mode, os cenários 2 a 4 passam a pé, sem travar, cair ou
  atravessar geometria.
- **SC-003** Imagens da câmera do jogo: fachada de dia, sala de aula,
  reuniões com a fotografia, arquivo visto pela porta e o salão à noite.
- **SC-004** Compilação e Console sem erros novos. Na ilha atual nada muda.
- **SC-005** Medidores de uso (5 h e semanal) lidos no início e no fim da
  construção. No início da spec: 21% e 45%.

## Fora desta entrega

Interação com a fotografia, o caderno e a porta do arquivo; rotinas das
moradoras; aulas.

## Riscos

- **Arquivo trancado:** o arquivo só é visto pela janela lateral e por fresta
  da porta. Se ficar escuro demais para a foto, mostro de cima.
- **Porta dupla:** se o kit não tiver vão de 1,6 m, faço um painel de entrada
  novo e registro em `pecas.md`.
