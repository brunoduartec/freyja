# Pesquisa

A spec 197 relata bloqueio perto de (12,9; 46), mas a causa física ainda requer medição. BuildTerrain174.Height combina patamares e caminhos; o mirante tem altura fixa 25,5 m no layout. A presença de outros colisores e a origem histórica requerem verificação. Regenerar a ilha inteira pode sobrescrever alterações posteriores, portanto investigar atualização localizada.

## Medição inicial no Editor

Na cena principal da branch 198, raios verticais na linha entre (14,5; 45,5) e (10,5; 47,5), com espaçamento aproximado de 0,224 m, atingiram apenas `Terreno v3 (heightmap)`. As alturas medidas foram 23,343 m em (13,1; 46,2), 23,844 m em (12,9; 46,3) e 24,373 m em (12,7; 46,4): variação máxima observada de 0,529 m por amostra. Isso confirma um trecho íngreme do terreno nessa linha, mas não determina sozinho a causa histórica nem prova qual parte do contato do personagem causa o bloqueio.

O gerador resolve os três últimos vértices de `rota_fundos` como (12,5; 42,5) = 22,692 m, (14,5; 45,5) = 22,596 m e (10,5; 47,5) = 25,5 m. `Height` protege o patamar e sobrepõe caminhos; avaliar a interação dessas regras antes da correção. O asset jogável é `Freyja/Assets/_Project/Data/Terrain174/Terrain174.asset`, resolução 513, posição mundial (325; -16; -72). O método `Build()` destrói a raiz existente e recria o asset, portanto não deve ser usado indiscriminadamente na cena com alterações posteriores.

O layout do mirante e dos caminhos é igual ao da conclusão da spec 174 (`efcebcf2`). O terreno foi regenerado diversas vezes depois; o histórico, por si só, não identifica o momento nem a causa do bloqueio. O teste 174 registra chegada em 44,9 s sem travadas, escorregões ou recuperações, mas não registra o perfil de altura nem comprova percurso e colisores idênticos.

## Perfil adicional e diagnóstico

No Editor 6000.3.25f1, projeto `Freyja/Freyja`, cena `Ilha_Principal` limpa, raios no segmento (12; 44) → (10; 50), a cada aproximadamente 0,253 m, atingiram somente `Terreno v3 (heightmap)`. As alturas foram 22,666 m em (12; 44), 22,852 m em (11,84; 44,48), 23,871 m em (11,76; 44,72) e 25,501 m em (10; 50). A maior variação foi 1,019 m entre amostras. O método `Height` atual reproduziu o mesmo perfil, indicando que o relevo problemático vem das regras do gerador, não de um colisor adicional ou de divergência isolada do asset.

Uma amostragem mais fina identificou a descontinuidade: em (11,7667; 44,7), `RoadSample(rota_fundos)` retorna distância 1,830 m e cota 22,654 m; em (11,7333; 44,8), retorna distância 1,863 m e cota 23,999 m. A escolha do segmento mais próximo troca entre segmentos com cotas distintas; `Height` salta de 23,103 para 24,211 m em 10 cm. O mirante está fixado em 25,5 m e a ruína em 24,25 m. O `git blame` atribui a escolha por segmento e a sobreposição dos caminhos à implementação inicial da spec 174 (`7aa5e6c8f`), mas isso não identifica quando o bloqueio observado surgiu. A correção precisa suavizar a junção e verificar também `trilha_leste`, sem invadir os lotes.
