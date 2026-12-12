# Tarefas

- [x] T001 Verificar editor e cena Freyja/Assets/_Project/Scenes/Ilha_Principal.unity.
- [x] T002 Mapear instâncias v3 e origens elegíveis em specs/200-troca-direta-ilha-v3/.
- [ ] T003 [US1] Trocar visuais seguros em lote exclusivamente sob Ilha v3 — teste em Freyja/Assets/_Project/Scenes/Ilha_Principal.unity.
- [ ] T004 [US1] Verificar cena, amostra visual, Console e Play Mode em Freyja/Assets/_Project/Scenes/Ilha_Principal.unity.
- [x] T005 [US2] Atualizar Referencias/Inventario_Imagens_Freyja/inventario-imagens.csv e relatório com quantidades e exclusões.
- [ ] T006 Finalizar evidências e verificar integração à main quando a entrega estiver completa.

## Resultado parcial e evidências

- 177 instâncias de 80 itens alteradas; 63 candidatas mantidas (33 proporções incompatíveis e 30 conteúdo de pista/renderer inativo). Quatro poças INT-153 na mina sem prefab. Estruturas ficaram fora do lote. Ver `substituicoes-v3.csv` para caminhos exatos.
- A troca desativa apenas o Renderer antigo e acrescenta o prefab na mesma hierarquia; componentes originais permanecem. Ajuste automático pelas dimensões e pela base; não houve ajuste fino.
- Unity MCP verificou 177 visuais e materiais válidos; captura da Scene View em `exemplo-estante-unity.png`. Cena salva. Play Mode iniciou, mas permaneceu no menu inicial: percurso e câmera de jogo ainda não foram validados. Console pós-teste com zero erros atuais, dois avisos; previamente havia erros de metadados do pacote UnityGLTF.
- As tarefas de substituição e validação permanecem abertas para tratar as exceções e o percurso.

- Integração na main: 177 substituições reaplicadas na cena atual, preservando caixas, cadeiras, mesas, livros, louças e camas anteriores; Play Mode iniciou, sem percurso validado.
