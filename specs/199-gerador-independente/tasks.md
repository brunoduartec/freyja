# Tarefas — 199

- [ ] T1 Spec aprovada; conferir `projectPath` do Unity; gerar a v3 atual e guardar `relatorio-gerador.json` como referência ("antes")
- [ ] T2 Camadas `Grass` e `BeachSand` e `materialTemplate` do terreno: achar os assets e fixar os caminhos no gerador (`BuildTerrain174.cs`, trechos das linhas ~371 e ~421)
- [ ] T3 Mar: fixar camada e sombras como constantes (`BuildTerrain174.Ambiente175.cs`, `Island()?.Find("Mar")`)
- [ ] T4 Barcos: criar os prefabs `Bote_Visitantes` e `Barco_Pescador` em `Assets/_Project/Prefabs/` e ler a posição relativa ao píer de `layout.json`
- [ ] T5 Grama e capim: criar o preset de `CoastalGrass` em asset e aplicá-lo, em vez de copiar da ilha antiga
- [ ] T6 Luzes da noite: prefabs de luminária (casa, lampião do percurso 1 e 2, lampião do cais, luz da casa dos Gomes) e a pose de cada luminária por casa em `layout.json`; preset dos parâmetros do `VillageNightLights`
- [ ] T7 Anexos da casa dos Gomes (L3): criar o prefab `Anexos_Gomes_L3` com os ajustes de parede e trocar `anexos.origem` do `layout.json` por ele
- [ ] T8 Remover do gerador `Island()`, `SceneRoot` para objetos antigos e `oldInstances`; `grep` por `Island023` em `Editor/Terrain174/` sem leituras de cena
- [ ] T9 Numa cópia da cena sem as raízes antigas, gerar a v3 e comparar com o "antes" (contagens por grupo, posições, materiais): igual, exceto o `Spawn174`
- [ ] T10 Gerar duas vezes seguidas e comparar (CS-004 da spec 174); Console limpo; registrar o resultado e fazer o commit local
