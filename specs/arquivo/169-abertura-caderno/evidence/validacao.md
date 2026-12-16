# Abertura em Play Mode

Ilha Principal, Unity 6000.3.25f1. As 11 verificações passaram em cada formato. As capturas mostram a capa fechada, o giro pela lombada e o painel assentado. A seleção **M** abre no mapa. A entrada foi simulada pelo Input System.

- [Sequência 16:9](abertura-16x9.jpg)
- [Sequência 16:10](abertura-16x10.jpg)

```text
PASS iniciar
PASS Tab abre e pausa de imediato
PASS Tab conclui em Perguntas
PASS M muda aba sem reabrir capa
PASS Esc volta ao caderno aberto
PASS Esc fecha e retoma
PASS M abre direto para mapa e pausa
PASS Esc durante o giro cancela o mapa
PASS reabrir reinicia do início
PASS M conclui no croqui
PASS capa e miolo importados
```

Compilação concluída. O Console registrou a exceção já observada no indexador Unity Quick Search durante a abertura do Editor isolado. As entradas do Console não apontaram erros da animação.
