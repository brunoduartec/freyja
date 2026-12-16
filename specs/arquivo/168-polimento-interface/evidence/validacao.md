# Validação visual na Ilha Principal

[Comparação antes/depois](antes-depois.jpg) com oito pares. As colunas usam capturas reais do Unity.

- [Exploração](exploracao.png)
- [Diálogo](dialogo.png)
- [Inspeção](inspecao.png)
- [Caderno](caderno.png)
- [Mapa](mapa.png)
- [Entrega](entrega.png)
- [Fim do dia](fim-do-dia.png)
- [Menu](menu.png)
- Formato 16:10 · [Caderno](caderno-16x10.png) e [Mapa](mapa-16x10.png)

Unity 6000.3.25f1, câmera da Ilha Principal em Play Mode. A entrega e o fim do dia receberam dados via chamadas de integração. A abertura do Editor isolado registrou mensagens do UnityGLTF e uma exceção no indexador Unity Quick Search durante a validação. A compilação e o fluxo da interface passaram.

## Fluxo

```text
PASS menu inicial sobre a ilha
PASS papel e serifada importados
PASS novo jogo entrega controle sem avançar calendário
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
