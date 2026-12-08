# Casa Marçal (B1) modular em dois pavimentos

**Branch** `173-casa-marcal`

**Data** 08/12/2026

**Estado** Aprovada em 08/12/2026. Implementada; aguardando avaliação

## Objetivo

Substituir a casa atrás do armazém por uma montagem modular, com o exterior
da imagem enviada em 08/12/2026 e o interior da página 1 de
`plantas-freyja.pdf`, reutilizando as peças que o Unity já tem.

## Observado

- A casa é a **B1**, de Artur, Rosa e Caio (GDD). Página 1: "Casa Marçal
  (Artur)", 5,4 × 7,2 m, térreo e piso superior.
- Na cena há a casa térrea da 146 (`B1_Tripo_Interior`), porta ao sul, luz
  noturna própria, waypoint de acesso e ponto `front_B1`.
- A imagem mostra uma casa **térrea**.

## Decisão (08/12/2026)

Construir **dois pavimentos**, seguindo a planta. A casa fica um andar mais
alta que na imagem.

## Conteúdo

**Exterior, da imagem:** alvenaria clara com cunhais e embasamento de pedra,
cumeeira paralela à fachada, telha, chaminé à direita, porta e portadas
azuis, degrau, barril à direita e, à esquerda, abrigo de telha com lenha.

**Térreo, da planta:** sala-cozinha com mesa e dois bancos, fogão, pia,
louça, cesto de redes, cadeira, cabide, botas, tábua de marés, relógio,
escada ao fundo e lavabo fechado.

**Piso superior:** quarto do casal à frente (cama, cabeceira com caderninho,
cômoda, baú, cadeira voltada para o cais) e quarto de Caio atrás (cama,
caixote, cordas, tábua de nós), com armário e circulação.

## Requisitos

- **RF-001** Reutilizar FBX e materiais existentes no lugar. Registrar em
  `pecas.md` o que é reutilizado, composto, exportado ou modelado.
  Candidatos a novos: porta e portadas azuis (só se não houver acabamento
  equivalente), escada e patamar, empena de 7,2 m e abrigo de lenha.
- **RF-002** Montar um prefab e substituir a B1 na cena, desativando a casa
  anterior sem apagá-la, com alternância no menu.
- **RF-003** Colisões em paredes, dois pisos, escada e móveis; porta da
  frente aberta por padrão.
- **RF-004** Preservar a luz noturna, o acesso e `front_B1`, ajustando as
  posições à nova porta; atualizar a navegação mantendo cais e armazém.
- **RF-005** Seguir a planta quanto a janelas, mesmo onde a imagem mostra
  menos.

## Cenários e aceite

1. **Fachada** — vindo do armazém, reconhece-se a casa da imagem, agora com
   um andar a mais.
2. **Térreo** — entrar, circular pela sala-cozinha e sair.
3. **Subir** — usar a escada, visitar os dois quartos e descer.
4. **Planta** — vistas de cima de cada pavimento coincidem com a página 1,
   com tolerância de 0,9 m.

## Critérios de sucesso

- **SC-001** Nenhum FBX ou material novo repete um existente.
- **SC-002** Em Play Mode, os cenários 2 e 3 passam com o protagonista de
  1,80 m, sem travar, cair ou atravessar geometria.
- **SC-003** A câmera do jogo mostra o personagem na escada e nos quartos.
- **SC-004** Compilação e Console sem erros novos.
- **SC-005** Restaurada a casa anterior, a cena volta ao estado de partida.

## Fora desta entrega

Interação com objetos, pistas e portas; rotinas de moradores dentro da casa;
interior do lavabo.

## Riscos

- **Câmera em cômodos pequenos.** O quarto de Caio tem 2,7 m de fundo. Se a
  câmera não funcionar com os ajustes de colisão da cena, apresentar o
  problema e a opção antes de mudar o comportamento da câmera.
- **Escada.** São 2,6 m de altura em cerca de 4 m: inclinação íngreme, com
  rampa de colisão sob os degraus.
- **Lote.** A planta e o abrigo precisam caber sobre o terreno plano atual;
  ajustar a posição sem mudar a escala.
