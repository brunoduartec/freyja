# Dados · Referência de escala para props

| Entidade | Campos e regras |
| --- | --- |
| Identidade do modelo | GUID e ID local decimal em texto. Renomear ou mover o mesmo asset mantém o perfil. Outro asset começa com seu próprio perfil. |
| Arquivo de perfis | Versão de formato e lista de pares identidade → fator. Deve aceitar arquivo ausente como estado inicial. Arquivo inválido exibe diagnóstico sem substituir seu conteúdo. |
| Linha da tabela | Modelo, dimensões de origem X/Y/Z, fator atual, estado salvo ou rascunho, dimensões finais X/Y/Z. Ausência de perfil exibe 1× como padrão. |
| Referência Ivo | Altura Y em pose de referência. A proporção é exibida como maior dimensão final do prop dividida pela altura de Ivo, quando mensurável. |
| Exportação preparada | Prefab derivado com identidade própria e GLB da mesma hierarquia. Raiz neutra, pivô preservado, fator no conteúdo. |
| Encaixe R4 | Identidade do prefab selecionado, mão, posição, rotação, escala local e revisão. O perfil pertence ao modelo fonte. |

Recalcular dimensões ao trocar ou reimportar o modelo. Dimensão final = dimensão de origem × fator uniforme. Aceitar eixo zero de malha plana e exigir pelo menos uma dimensão positiva. Fator e resultados devem ser finitos. Arredondar apenas na exibição.
