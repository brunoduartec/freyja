# 246 · Plano de entrega

Unity 6000.3.25f1, Built-in, Ilha_Principal. Em `Freyja/Assets/_Project/Scripts/Prototype/`, aproveitar a tempestade, passageiros, bote, relógio e câmera de `OpeningSequence`. O clarão troca a tempestade por chuva de amanhecer. Encurtar os planos, manter o avanço do galo e entregar controle da corda, inclusive ao pular. Encerrar o resgate uma vez. A entrada na investigação não depende de falas ouvidas durante um pulo.

A cena usa objetos transitórios. A corda segue mãos e casco, responde a puxões e ondas. A chuva acompanha a câmera, respeita coberturas no jogo e limpa ao sair. Reusar áudio e arte da ilha. Não alterar dependências nem salvar a cena.

Na conversa, a hipótese sobre o bote abre uma resposta diferente da leitura de Ivo. Reutilizar `IslandDialogue`, `FirstMission`, pistas com origem, dicas e C02, manter C04, M02 e M03. Regras do GDD preservadas, com a nova abertura aprovada substituindo a chegada seca. O relógio e o diagnóstico da possessão continuam independentes da contagem.

Provas em Play Mode e testes das regras. Detalhes em [verificação](quickstart.md).
