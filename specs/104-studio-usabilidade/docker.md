# Planejamento · Studio e MCP no Docker

O usuário solicitou executar o front e o MCP no Docker. O navegador acessa a interface servida pelo serviço Studio. O Unity Editor continua executando no Mac e publica o catálogo e os dados necessários ao Studio.

## Ambiente observado

Em 29/11/2026, o Mac respondeu Docker Engine 29.8.0 e Compose 5.5.1, arquitetura Linux ARM64. O Studio atual serve o front e a API no mesmo processo Node. O adaptador MCP usa stdio e chama a API por endereço local. A captura usa Chrome instalado no Mac. O serviço hoje escuta apenas em loopback e confere host, origem e endereço remoto.

## Desenho proposto

- Usar Compose com um contêiner do Studio, que entrega front e API, e uma imagem do adaptador MCP. O cliente Codex inicia o adaptador com `docker compose run --rm -T`, preservando stdio sem banners ou logs no stdout.
- Publicar o Studio somente em `127.0.0.1` do Mac. Para o adaptador falar com a API, adaptar a conexão para uma rede privada Compose ou um endereço local explicitamente configurado. Validar host, origem e credencial no serviço sem presumir que o endereço de origem dentro do contêiner seja loopback.
- Fixar imagem e dependências reproduzíveis para ARM64. Usar Chromium compatível no ambiente de captura e verificar WebGL e imagem retornada pelo cliente real. Manter opção de navegador visível no Mac caso o renderizador do contêiner falhe.
- Compartilhar com o contêiner somente o catálogo/previews e a pasta de definições do projeto, com as permissões mínimas necessárias. O Unity continua responsável pela descoberta, exportação e metadados. A pasta de prévias precisa permitir gravação de capturas e publicação do catálogo pelo Unity. Evitar montagem gravável da árvore Unity inteira.
- Receber credencial por ambiente ou segredo local sem versioná-la. Registrar procedimento de inicialização, configuração do cliente MCP, atualização e encerramento no README.
- Fazer o teste inicial em volumes temporários. Depois comprovar que uma definição persistida é vista pelo Unity, que conflito e rejeições continuam funcionando e que uma revisão capturada é aberta pelo cliente MCP real.
- Testar reinício do serviço e do adaptador, preservação dos dados, portas ocupadas e ausência do Unity. Registrar versões, diagnóstico e limites.

## Dependências a resolver na implementação

1. Tornar o bind interno e os caminhos de dados configuráveis sem enfraquecer as verificações da execução local.
2. Resolver o acesso entre contêineres e ao cliente stdio, inclusive permissão para executar Docker no ambiente real do Codex.
3. Validar Chromium em ARM64 e o enquadramento gerado. O Docker no Mac usa Linux em uma máquina virtual, portanto o comportamento de WebGL deve ser medido.
4. Verificar criação e preservação de `.meta` pelo Unity quando o JSON é escrito no volume compartilhado e confirmar que não há acesso de escrita fora da pasta de autoria.
