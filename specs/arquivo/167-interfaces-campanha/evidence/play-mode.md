# Verificação no Unity

Ilha Principal, Play Mode, Unity 6000.3.25f1. Compilação concluída e Console sem erros durante a última sessão de validação. A abertura do Editor registra mensagens do pacote UnityGLTF.

O percurso usa entrada do Unity Input System e posicionamento instrumentado para chegar aos pontos de interação. A seleção da pista e a confirmação de entrega também foram verificadas por chamadas de teste. Entrega e fim do dia foram apresentados por chamadas de integração, pois o Unity ainda não tem um produtor de resultados da campanha ligado a essas telas.

- [Menu principal](menu.png)
- [Diálogo com Nuno](dialogo.png)
- [Inspeção do aviso de embarque](inspecao.png)
- [Caderno de investigação](caderno.png)
- [Croqui da ilha](mapa.png)
- [Confirmação da entrega](entrega.png)
- [Fim do dia](fim-do-dia.png)

## Resultados

```text
PASS menu inicial sobre a ilha
PASS novo jogo entrega controle
PASS pausa recebe Esc
PASS continuação retoma controle
PASS aviso ao alcance na cena
PASS E abre inspeção e registra pista
PASS leitura ampliada
PASS inspeção retorna e emite aviso
PASS comando conversar real
PASS diálogo enquadrado
PASS depoimento vira segundo registro
PASS mostrar pista abre seletor
PASS aviso mostrado a Nuno libera E05
PASS voltar mantém a resposta
PASS caderno abre em perguntas sem trocar cena
PASS atalho de mapa
PASS mapa volta ao caderno
PASS caderno devolve controle
PASS integração abre entrega
PASS confirmação encaminha só peça selecionada
PASS integração abre fim do dia
PASS fim do dia encaminha continuidade
```
