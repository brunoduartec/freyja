# Plano de substituição rápida

Usar Unity 6000.3.25f1/MCP na cena Ilha_Principal, exclusivamente sob Ilha v3 — teste. Identificar instâncias e fontes por GUID e inventário, excluindo estruturas e visuais finais já aprovados. Associar apenas equivalências confiáveis aos 114 prefabs. Trocar aparência sem remover componentes funcionais, preservando hierarquia e pose; compensar diferenças objetivas de escala/pivô usando bounds. Não ajustar composição fina. Processar com verificação incremental e registrar contagem real e motivos de exclusão no CSV. Validar cena, Console, câmera e Play Mode; documentar evidências.

## Constituição
MCP Unity; low poly; rastreabilidade por item; não mudar a ilha antiga ou assets compartilhados. A poça INT-153 está ausente. Não há geração adicional.
