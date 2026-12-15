# Testar a revelação de interiores

1. Abra o projeto `Freyja/` no Unity 6000.3.25f1 e a cena [InteriorRevealPOC](/Users/bruno.duartec/Documents/Projects/Freyja/Freyja/Assets/_Project/Scenes/InteriorRevealPOC.unity). Entre em Play Mode e clique na Game View para controlar o personagem.
2. Use **WASD** para cruzar a porta da frente, seguir pela sala, cruzar a porta interna e voltar. As folhas ficam abertas. Encoste numa parede visualmente cortada para sentir que ela continua sólida. **E** interage com os bancos quando o aviso aparece. **Esc** libera o cursor.
3. Pressione **F4** para abrir ou fechar o painel. Compare **Corte completo**, **Mureta** e **Fade**. As muretas têm botões de 20, 50 e 80 cm e ajuste contínuo. O fade usa **Opacidade após o fade** e **Duração da transição**. A duração também afeta a mureta. O corte completo alterna a visibilidade em um passo.
4. Ligue **Revelar por cômodo** e **Encobrir cômodo adjacente**. Pare na soleira interna e recue. O cômodo só troca depois de cruzar a faixa. Desligue **Responder à passagem do jogador** para selecionar **Exterior**, **Sala** ou **Quarto** manualmente. **Forçar casa fechada** tem prioridade sobre a abertura visual.
5. Compare a seleção manual com **Selecionar paredes pela câmera**. Na manual, confira a frente e a parede oeste. Na automática, gire o enquadramento pelo controle **Rotação da câmera** e veja quais paredes mudam. **Ocultar divisória selecionada** e **Ocultar telhado** controlam a estrutura separadamente.
6. Compare **Noite**, **Preservar sombras da estrutura**, **Aproximar dentro da casa** e **Centralizar na casa**. O relógio fica às 12h ou 0h durante o ensaio. Use o mesmo lugar e zoom entre capturas. **Restaurar câmera B** volta a 45°/45° e tamanho ortográfico exterior 8.
7. No fim do painel, envie Artur ao **Pátio**, à **Sala** ou ao **Quarto**. Mantenha o jogador no exterior para confirmar que o trajeto do NPC não abre a casa.

Para reproduzir o comparativo principal, use câmera ortográfica 45°/45°, tamanho interior 5,85, centro na casa, luz às 12h e sombras preservadas. Compare com o protagonista logo depois da entrada da sala. As tomadas de entrada e saída usam fade de 1,6 s. As demais usam 0,65 s, com opacidade final 0,18 na captura de transparência.

Veja a [matriz, capturas e resultados](validation.md). A cena experimental é aberta diretamente no Editor.
