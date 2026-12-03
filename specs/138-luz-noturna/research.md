# Pesquisa

- `VillageNightLights` controla `Light` e emissão via relógio, com transições suaves de 17h30 e 5h30; aproveitar o mecanismo evita fontes sempre acesas.
- `CoastalDayNight` interpola uma paleta por horário e determina iluminação ambiente trilight; elevar somente a componente noturna preserva o dia.
- A cena usa Built-in e grama com caminho próprio de luz local. Verificar limites e referências no Editor antes de editar; não presumir que todas as superfícies recebem todas as luzes.
- Console inicial: erro prévio em integração de NPCs e exceções prévias da SceneView; compilar sem falha. Monitorar novos erros sem apagar históricos.
