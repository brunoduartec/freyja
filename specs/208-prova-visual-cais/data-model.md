# Modelo de dados

- `Mode`: Off | AO | Bloom | AOBloom (padrão Off).
- AO: `radius` (0,05–2 m, padrão 0,4), `intensity` (0–3, padrão 1), `bias` (0–0,2, padrão 0,03), `samples` (8/12/16, padrão 12).
- Bloom: `threshold` (0–2, padrão 0,9), `knee` (0–1, padrão 0,5), `intensity` (0–2, padrão 0,6), `iterations/radius` (1–4, padrão 3).
- Medição: média de `unscaledDeltaTime` por modo (ms), reiniciada ao trocar.
Nada é persistido; valores atuais saem por botão "copiar" como texto.
