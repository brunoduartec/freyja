# Levantamento

- O setup lê `Island023`, construções, elenco, moradores, cais e terreno; seus limites são centrados na ilha antiga. A v3 usa origem x=400.
- `layout.json` contém 21 lotes, caminhos e locais especiais; praias exigem identificação por geometria/dados existentes. Portas variam entre prefabs.
- A rede antiga é encontrada globalmente pelo nome. Sua preservação exige geração e busca restritas à hierarquia v3.
- A spec 198 registrou percurso a pé ao mirante; conectividade do NavMesh precisa ser medida para avaliar o aceite de isolamento.
- A spec 199 foi integrada incompleta: não se pode concluir que a regeneração seja independente ou reproduzível.
