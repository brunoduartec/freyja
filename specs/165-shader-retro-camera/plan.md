# Plano

Reaproveitar a instalação do efeito na câmera de gameplay de Ilha_Principal. Aplicar o shader existente em OnRenderImage no Built-in, no quadro de resolução cheia que a câmera entrega. Retirar do componente as variantes que criavam alvos menores e atualizavam o antigo canvas. Manter uma saída simples se o shader estiver indisponível e liberar o material ao destruir o componente.

A constituição prevê saída direta e legibilidade na câmera real. Sem novos dados persistidos ou contratos externos.
