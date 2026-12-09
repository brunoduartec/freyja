# Validação — 179 (2026-12-09)

- Compilação limpa; Console sem erros novos.
- Play Mode a pé: 12/12 trechos (chegada → vão → canto → lareira → meio → entulho → diante da porta → volta). A porta pregada barra (parou em y 4,57).
- Fachada: com o giro do lote, a frente dava para um barranco de 5 m. A trilha igreja_ruina chega pelo norte, no nível do patamar; girei 180°. A porta da mina fica do lado da descida.
- Menu: `SetRuina179(false)` reativa o bloco; `(true)` volta.
- Vista de cima (`evidencias/planta.jpg`) confere com a página 21.
- Medidores (5 h / semanal): 39% / 48% no início, 57% / 50% no fim → 18 e 2 pontos. Incluem cerca de 20 min com o Unity travado num aviso de recarga de cena após a troca de branch, e o contexto da sessão já longo.

Pendências:
- Já existe na v3 uma "Boca do túnel da mina" (pilares cinza) do gerador, ao lado da ruína: fica duplicada com a porta pregada. Decidir se some quando a ruína está ativa.
- Mina da página 22 (túnel de 30,6 m até a ilhota) e a casinha do Joaquim na ilhota (página 19): outras entregas.
- Avaliação do Bruno; merge na main e push só depois.

Página privada: https://claude.ai/artifact/9p6ijC6ZMqf1DCsGaMYaeF

## 2026-12-09 — boca do túnel antiga (branch 182-boca-tunel)

- A pedido do Bruno ("Pode sumir"), a "Boca do túnel da mina" do gerador fica escondida (não apagada) enquanto `Ruina_179` está ativa; volta com Freyja/Ruína 179 › Restaurar. `SyncMinaMouth()` roda no fim do `Build()` e em `SetModularLot`.
- Testado: ruína ativa → boca oculta; bloco → boca visível; ruína de novo → oculta. Console sem erros. Foto: `evidencias/chegada-sem-boca-antiga.jpg`.
