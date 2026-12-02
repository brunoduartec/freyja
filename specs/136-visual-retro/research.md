# Pesquisa e decisões

- A `Cais Gameplay Camera` renderiza para `Mundo_480x270` (480×270, filtro Point), exibida em RawImage 16:9. A mesma câmera participa do enquadramento de diálogos e de sistemas de ambiente. Substituí-la ou renderizar direto à tela pode quebrar o canvas e o aspecto.
- A prova deve manter essa câmera e a apresentação por RawImage. Variar o tamanho do alvo e aplicar acabamento igual às variantes é uma hipótese de implementação a verificar no Editor; alterar apenas o filtro não preserva necessariamente legibilidade em movimento.
- O pipeline é Built-in confirmado no Editor. Evitar pacote novo; empregar mecanismo compatível com a configuração existente. Não migrar URP para o teste.
- A arte gerada é conceitual, não representa a geometria real. A variante sem pixelização é experimental, não revisão da constituição.
