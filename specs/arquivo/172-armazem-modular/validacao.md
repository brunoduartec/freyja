# Validação — 172

**Data** 08/12/2026 · Unity 6000.3.25f1, cena `Ilha_Principal`

## Executado

- Montagem: 146 peças, 35 modelos, dos quais 8 novos. Nenhum material novo
  (`ImportMaterials.cs`: `embeddedMaterials=0`).
- Play Mode, controlador do jogador (1,80 m, raio 0,3), movimento por script:
  porta "píer" → Registro → Reparo → Carga → Pescado → porta "rua" e volta,
  sem falha. Quatro tentativas de atravessar paredes foram bloqueadas.
- Navegação: caminho completo do lado do cais até centro, Registro, Carga e
  a área externa ao norte.
- Alternância: restaurar e reativar devolveu armazém, posição do Artur e
  dados de navegação; portões fecham e abrem.
- Console após a última rodada: 0 erros, 0 avisos, compilação sem falha.
- Vistas em `evidencias/`.

## Ajustes durante a montagem

- Prédio deslocado a leste e piso elevado: o terreno atravessava o piso.
- Volume sem grama no lote.
- Artur passa 1,5 m ao sul.

## Divergências em relação à referência

- Vão dos portões com 2,28 m (planta: 1,8 m), por usar o portão da imagem.
- Balança menor que na planta; tanque representado pela pia; banco alto pela
  cadeira.
- Fachada com 9 m: mais larga e baixa em proporção que a da imagem.
- Pedras da guarnição em um só tom, para não criar materiais.
- Sem forro: de dentro aparecem as ripas e o verso do telhado.

## Não verificado

- Percurso com teclado e mouse por uma pessoa.
- Moradores caminhando nas rotinas junto ao armazém.
- Aparência à noite e sob chuva.
- Alternar o piloto do cais (171) depois deste: a navegação fica a do cais,
  sem o armazém novo.
