# Contrato de `Tools/MysteryWeb/data/dia1-texto.json` (T4/T5)

Texto autoral do Dia 1. A **estrutura** (quais pistas existem, fonte, natureza, origem, pré-requisitos, conclusões e rotas) vem de `docs/design/grafo-pistas-dia1.json`; este arquivo traz só o texto e a geografia. O script `scripts/build-dia1.mjs` junta os dois em `data/case-dia1.json`.

```json
{
  "meta": {"id": "dia1-artur", "title": "...", "introduction": "...", "question": "...", "opening": "..."},
  "characters": {
    "artur": {"name": "Artur Marçal", "profile": "texto curto", "position": {"x": 0.50, "y": 0.80}}
  },
  "places": {
    "galpao": {"kind": "place", "label": "Galpão do cais", "point": {"x": 0.45, "y": 0.85}}
  },
  "objects": {
    "ivo": null
  },
  "evidence": {
    "E01": {
      "title": "Aviso de embarque",
      "description": "o que o jogador registra no caderno",
      "interaction": {
        "title": "rótulo da ação, ex.: Ler o aviso afixado",
        "lines": [{"speaker": "Observação", "text": "..."}]
      },
      "author_proposal": false
    }
  },
  "flavor": [
    {"id": "talk-luana", "characterId": "luana", "title": "Falar com Luana", "lines": [{"speaker": "Luana", "text": "..."}], "author_proposal": false}
  ],
  "conclusions": {
    "C1": {"text": "como o jogador lê esta hipótese", "conclusion": "frase de fecho do caderno"}
  }
}
```

## Regras

- **Chaves de `evidence`** = todos os ids de pista do grafo (E01 a E25, sem E21). **Chaves de `conclusions`** = C1 a C7.
- **Personagens** (10): artur, rosa, caio, nuno, rita, joaquim, luana, ivo (todos interlocutores ou fonte) e as vítimas possíveis raul, lidia, marina. Posições normalizadas (0 a 1) sobre o mapa.
- **Acesso:** o grafo diz `access: explore` (ação "examinar" num ponto) ou `access: talk` (ação "conversar" com o personagem da `source`). Para `explore`, a `source` do grafo é uma chave de `places` (galpao, cais, sala_comunitaria, horta, casa_b1, enseada) ou um personagem observado (artur, ivo); neste último caso a interação é uma conversa observada, e o texto vai em `interaction`.
- **Texto:** português, 1 a 3 falas por interação, falas curtas (até ~200 caracteres). Falas de `speaker: "Observação"` descrevem o que se vê, sem interpretar. Depoimento é dito pelo personagem na primeira pessoa.
- **Nunca** dizer em texto que Artur está possuído, que a lagarta cura (exceto E24 e E25, que são justamente as pistas disso, em linguagem de folclore) ou qual é a resposta; o jogador deduz. Sinais de possessão aparecem só como comportamento.
- `author_proposal: true` em tudo que não existe na Lore ou no GDD (E15, E24, E25, os sinais de Artur 3 e 5, falas de vítimas).
- `flavor`: falas livres (sem pista) para Luana, Ivo, Raul, Lídia, Marina e para variar Rosa, Caio, Nuno, Artur; servem de alvos plausíveis de entrega errada e de ambientação.
