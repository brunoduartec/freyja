# Plano da B1 com interior

1. Confirmar malha, orientação, escala e atlas a partir da instância Tripo08.
2. Separar malha exterior em módulos e remodelar apenas os vãos, retornos, faces internas e piso necessários. Guardar a fonte e importar FBX.
3. Reutilizar o material Piece08 no exterior. Montar os prefabs individuais e a B1 com instâncias vinculadas e colisores com vão livre.
4. Comparar a fachada Tripo e o piloto no Unity e percorrer a B1 com a câmera e o controlador da Ilha_Principal.
5. Registrar evidência e integrar a entrega à main.

## Constituição

Preservar o visual da ilha, validar a jogabilidade na câmera real e vincular os resultados aos artefatos.

## Implantação aprovada

Instanciar o prefab no pai B1, preservar a pose do Tripo08, desativar o
visual original e o BoxCollider do lote e validar a entrada na cena salva.
