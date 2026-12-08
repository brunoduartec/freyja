# Plantas baixas das construções da ilha

Proposta de 08/12/2026, a partir do plano de interiores (https://claude.ai/artifact/4GKcQSi4ZzFkTG2ACXncFg).
27 plantas: 12 casas, 6 serviços e 9 lugares menores. Uma planta por construção, com todos os pisos lado a lado.

- `plantas-freyja.pdf` e `png/`: gerados pelos scripts (fora do Git; cópia na pasta do projeto, `design/plantas/`).
- `svg/`: uma imagem por construção.
- `plantas.json`: os mesmos dados em metros, para montar no Unity (cômodos, portas, janelas, escadas e móveis).
- `dados.py`: a fonte. Edite aqui e rode `python3 desenhar.py <saída>`, `node png.js <saída>` e `node pdf.js <saída>`.

Convenções: x = largura, y = profundidade, fachada principal em y = 0 (embaixo no desenho).
Paredes no eixo do grid de painéis de 1,80 m (meio painel 0,90 m), pé-direito 2,60 m, porta 0,98 × 2,09 m (spec 148).
Medidas de eixo a eixo; por dentro cada parede tira cerca de 0,15 m. Laranja = objeto de missão ou pista.
