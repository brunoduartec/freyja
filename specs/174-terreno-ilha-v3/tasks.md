# Tarefas (174)

- [x] T1 Extrair a planta v3 para `layout.json` e as alturas atuais para `alturas-atuais-5m.json`
- [x] T2 Rascunhar `BuildTerrain174.cs` (relevo, montanha, patamares, caminhos, escadarias, volumes, matas, marcadores, relatório)
- [x] T3 Compilar no Unity do Mac e limpar o Console — compilou sem erros na 1ª vez; Console do Editor com 0 erros após gerar e salvar
- [ ] T4 Gerar só o terreno (pedido de 08/12: blocos do tamanho dos lotes só para dimensão; matas e marcadores desligados por flags) na `Ilha_Principal`; ler o relatório; ajustar traçados marcados "REFAZER" em `layout.json` — feito em 08/12. Correção no gerador: o `TerrainData` era gravado como asset antes de `SetHeights` e o heightmap ficava zerado; agora o asset é criado depois de alturas e camadas. 2 traçados refeitos (rota_fundos 1: 51° → sobe pelo oeste da horta, 29° escadaria; igreja_ruina 3: 37° → zigue-zague por (15,5; 41), 20° + 34° escadaria). Nenhum "REFAZER" restante
- [~] T5 Play Mode (parcial, 08/12, CharacterController movido por script, sem input): largo_norte sobe as duas escadarias até (373; 24) sem travar; cais_largo chega ao largo (y=7), mas o 1º trecho bate no bloco "Galpão do cais"; o bloco "Venda" encosta no vértice (391; 5) da saída do largo. Falta o restante dos percursos: percursos cais → largo → igreja → borda norte → horta → ruína → mirante e cais → praia → padaria → largo
- [~] T6 Evidências (parcial): `evidencias/vista-geral-cima.png`, `evidencias/vista-obliqua-norte.png`, `evidencias/relatorio-gerador.json`. Faltam: vista geral, cais, largo, borda norte e vídeo do percurso; parecer (adotar, ajustar, refazer)

## Rodada 2 (08/12)

- [x] R1 Caminhos desviados dos lotes sem mover lotes; relatório ganhou `folga_min_lote_m` por caminho e a lista `caminhos_encostados_em_lotes_menos_de_1m`. Só resta largo_norte ↔ Venda/Oficina com 0,6 m (o vão entre os dois tem 3,8 m; 1 m de folga exige mover um deles ~0,4 m). `largo_leste` não sai mais do largo: o Salão encosta no largo e na Faria (Amélia) (vão de 1 m) e o acesso ao Seixas passa a vir da rua da praia, entre a Padaria e o Salão.
- [x] R2 Horta em dois terraços (sul 21,5 m, norte 25,25 m) e Salão com borda seca + 23 peças `Wall_2m` no lado baixo. O desvio de ~3 m do terraço sul no relatório é a faixa de 1 m junto ao muro do terraço norte (o miolo está plano, conferido por amostragem).
- [x] R3 Pintura do terreno saía toda grama (alphamap zerado ao gravar o asset); agora asset é criado antes e alturas/pintura aplicadas depois. Pavimento e areia da praia visíveis.
- [x] R4 Vistas refeitas: `vista-geral-cima.png`, `vista-obliqua-norte.png`, `vista-largo.png`. Pendente: borda norte do largo sobe junto à Oficina (desvio 1,46 m do Largo).
