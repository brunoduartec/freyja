# Fluxos de UX

*Spec 160 · 2026-12-05 · Wireframes em texto. A UI final é feita em resolução nativa sobre a cena a 480×270 e testada na Fase 3.*

## Orientação durante a exploração

**Exploração livre → cinematic breve → escolha do jogador.** Em momentos pontuais, o enquadramento chama a atenção para um gesto, um objeto ou uma mudança no ambiente. Ao devolver o controle, a câmera isométrica mantém uma referência visível que ajude o jogador a se orientar.

*Exemplo ilustrativo.* Um morador deixa cair um papel e segue em direção ao largo. Quando Nilo volta a se mover, o jogador ainda vê o papel e o caminho tomado pelo morador. Pode examinar o papel, seguir a pessoa ou continuar o que estava fazendo.

## 1. Caderno

```
┌ CADERNO ────────────────────────────── [Esc] ┐
│ Perguntas   Fatos   Depoimentos   Hipóteses  │
│──────────────────────────────────────────────│
│ FATOS                                        │
│  ▸ Aviso de embarque · galpão · dia 1 09:40  │
│  ▸ Tira azul na manga de Ivo · largo · 10:05 │
│ DEPOIMENTOS                                  │
│  ▸ Rosa: "O caso de Celina foi em …" · 11:12 │
│ HIPÓTESES (suas)                             │
│  ▸ Artur está diferente  [apoiada por 2]     │
│──────────────────────────────────────────────│
│ [Confrontar]  escolha duas peças             │
└──────────────────────────────────────────────┘
```

Regras: pausa o relógio; fato, depoimento e hipótese são abas separadas; cada item mostra fonte, local e hora; o caderno nunca confirma uma hipótese nem informa quem está possuído.

## 2. Diálogo com assunto condicional

```
┌ Rosa ────────────────────────────────────────┐
│ "Hoje ele só fala dos números."              │
│──────────────────────────────────────────────│
│ ▸ Perguntar sobre Artur                      │
│ ▸ Mostrar: [Folha rasgada]                   │
│ ▸ Voltar depois                              │
└──────────────────────────────────────────────┘
```

Regras: pausa o relógio; assuntos aparecem só com a pista conhecida; "Mostrar" abre a lista de fatos e depoimentos do caderno.

## 3. Entrega da lagarta

| Passo | Tela |
| --- | --- |
| 1 | Com a lagarta em posse, uma ação "Entregar" aparece ao aproximar de uma pessoa |
| 2a (certa) | Mensagem: "A possessão desapareceu." O caderno registra o que foi observado. Ato concluído |
| 2b (errada) | Mensagem: "A lagarta escapou." A lagarta volta à horta ou a um local próximo; o relógio segue |

## 4. Pôr do sol

```
┌──────────────────────────────────────────────┐
│ O sol se põe.                                │
│ [com cura]  Ninguém morreu hoje.             │
│ [sem cura]  Raul morreu esta noite.          │
│                                   [Continuar]│
└──────────────────────────────────────────────┘
```

Regras: texto sem cena gráfica; a morte é fora de cena; o texto informa só o nome.

## 5. Game over e reinício

```
┌──────────────────────────────────────────────┐
│ A festa não aconteceu a tempo.               │
│ [Recomeçar do dia 1]   [Sair]                │
└──────────────────────────────────────────────┘
```

Regras: aparece só no fim do dia 3 sem festa concluída; reinicia o estado e o caderno; o conhecimento do jogador permanece.
