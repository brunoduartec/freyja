# Pesquisa — dependências do gerador

- O código em `Editor/Terrain174/BuildTerrain174.cs` consulta o terreno antigo para camadas e material; `BuildTerrain174.Ambiente175.cs` consulta mar, barcos, grama, luminárias e instâncias antigas. `BuildTerrain174.CasaGomes176.cs` depende de instâncias antigas para luzes.
- A busca `SceneRoot` também encontra a raiz gerada v3; o aceite proíbe seu uso para raízes antigas, não a busca da própria saída.
- O relatório é gravado em `specs/174-terreno-ilha-v3/evidencias/relatorio-gerador.json`; cópia de cena isolada não isola automaticamente assets ou relatórios no disco.
- Decisão: extrair os valores originais com APIs do Editor e persistir em assets e layout; validar restauração e equivalência. Alternativa de manter cópias de objetos antigos na cena não atende à independência.
