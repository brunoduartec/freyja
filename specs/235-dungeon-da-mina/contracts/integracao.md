# Contratos de integração propostos

- **Passagem da encosta.** O estado aberto controla a barricada visível, seu collider e a permissão de atravessar. Entrada e retorno compartilham este estado. O alçapão permanece utilizável por ambos os lados. Ativar só a arte ou esconder só o collider deixa o estado incorreto.
- **Interações.** Usar o mecanismo de `InventoryPickup` e `IslandInventory` para a ferramenta, e o fluxo de pistas legíveis para a planta e a nota. O caderno recebe eventos de primeira descoberta. Conferir a pausa do relógio e o foco do input nos painéis já existentes.
- **Controle do ambiente.** A presença do jogador seleciona o perfil de galeria, lago ou câmara. A câmera de reflexo recebe a altura do lago e apenas as camadas relevantes. Reentrar em zona reaplica os valores locais. Sair restaura o ambiente da ilha.
- **Cristais.** O efeito lê o estado narrativo ou sinal local da cena. Nenhum componente de arte muda o roteiro, sorteia possuídos ou concede cura. O caderno recebe evidências por interação e controla quando liberar a dedução.
