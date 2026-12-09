# Validação — 177 (2026-12-09)

- Compilação limpa; Console sem erros do projeto (só os conhecidos: metas do UnityGLTF no cache de pacotes e `clock_regressed` ao voltar a hora para as fotos).
- Play Mode, câmera e CharacterController do jogo, percurso a 2 m/s: 16/16 trechos ok. Primeira rodada parou na ponta do balcão (barris a 0,55 m); barris recuados 0,2 m para a fachada e passou.
- Fachada voltada para o largo (chafariz em frente), banca e toldo à direita da porta; à noite as 3 janelas da fachada acendem.
- Menu: `SetVenda177(false)` reativa o bloco e apaga as 3 luzes; `(true)` volta. Grava `ativa` no layout.json.
- Vista de cima (`evidencias/planta-terreo.jpg`) confere com a página 14.

Desvios da planta:
- Prateleira da parede esquerda feita com duas estantes 1,25 (y 0,53–3,07 em vez de 0,5–3,4).
- Barris em y 0,25–1,25 (planta 0,3–1,5), para abrir 0,74 m até o balcão.
- Caixas do continente: quatro caixas de pesca + um caixote (mesma área 0,2–2,7 × 3,8–5,1).
- Entre balcão e prateleira dos fundos ficam 0,55 m (como na planta): o jogador não passa por trás do balcão; contorna pela ponta leste.
- Lote ampliado de 6,0 × 7,0 para 6,8 × 7,8 e 0,3 m a leste (não encosta na Faria).
- Extras: balança no balcão, lanterna na fachada.

Pendente: avaliação do Bruno; merge na main e push só depois.

Página privada: https://claude.ai/artifact/GHez9iydKvsxry2q6Pxcm1
