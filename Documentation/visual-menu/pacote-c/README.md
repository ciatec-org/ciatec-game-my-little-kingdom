# Pacote C — Arquitetura residencial

Catálogo experimental com seis casas. O Castelo, a Casa-base e o aldeão da Vila entram como referências de escala. A quadra de revisão usa os caminhos e os perímetros do Pacote B. As ocupações são sugestões para a futura grade de colocação.

[Sprites](../../../Assets/Art/Converted/ExperimentalVillage/Residential/Sprites/) · [Prefabs](../../../Assets/Art/Converted/ExperimentalVillage/Residential/Prefabs/) · [Proveniência e prompts](prompts.md) · [Padrão de projeção](../padrao-projecao-vila.md)

## Catálogo

| Casa | Ocupação U × V | Tela a 32 PPU | Característica | Vista diurna e noturna |
| --- | --- | --- | --- | --- |
| Casa-base | 2 × 2 | 68 × 64 | Casa de reboco e ardósia do Pacote A, com entrada arqueada e anexo menor. | Dia (acervo local) · — |
| Chalé de madeira | 2 × 2 | 71 × 79 | Tábuas e travessas aparentes, telhas de madeira, porta em arco e chaminé recuada. | Dia (acervo local) · — |
| Chalé de pedra | 2 × 2 | 71 × 79 | Alvenaria clara, cobertura de ardósia, janelas estreitas em arco e chaminé de pedra. | Dia (acervo local) · — |
| Casa de enxaimel | 2 × 2 | 72 × 105 | Dois andares, pavimento superior em balanço, águas de terracota e lucarna. | Dia (acervo local) · — |
| Chalé do jardim | 2 × 2 | 72 × 66 | Telhado baixo de quatro águas, toldo, jardineira de parede vazia e treliça. | Dia (acervo local) · — |
| Solar medieval | 3 × 2 | 90 × 98 | Fachada mais ampla, entrada protegida, molduras entalhadas e janela saliente com cobertura própria. | Dia (acervo local) · — |

## Encaixe e iluminação

Os prefabs novos usam um pivô no centro do lote sugerido. O vértice de chão mais próximo fica a `(+8 × (U − V), +4 × (U + V))` pixels do centro, com origem no topo da imagem e Y crescente para baixo. A galeria aplica um deslocamento apenas às instâncias da Casa-base para usar seu pivô inferior existente como referência. A extensão da fundação pode ser menor que a reserva lógica. Beirais, chaminés e volumes superiores podem ultrapassar sua projeção. Reserve visadas e confira a sobreposição vertical ao definir o mapa.

Os cinco sprites novos usam 32 PPU, Point, Full Rect, escala unitária, transparência, sem mipmaps e sem compressão. Em cada prefab, a máscara repete dimensões, pivô, posição e escala do sprite-base e fica uma ordem acima dentro do mesmo Sorting Group. Ative **Luz - vidros** na prévia noturna. Quatro prefabs incluem um renderer **Fumaca opcional**, desativado por padrão e com referência ao sprite da Ferraria. A jardineira e a treliça do chalé são elementos de fachada. Os lotes deixam vegetação externa e mobiliário livres para montagem separada.

## Projeção medida

A grade da Vila projeta U = (+16, +8) px e V = (+16, −8) px a 32 PPU. Os pontos abaixo pertencem ao contorno inferior de dois trechos retos da fundação, em coordenadas do PNG a partir do canto superior esquerdo. A inclinação é ΔY/ΔX. O resíduo mede a maior distância vertical a uma reta ajustada com inclinação fixa de ±0,5, ao longo de todas as colunas do trecho. O máximo observado foi **0,75 px**.

| Casa | U, pontos e inclinação | V, pontos e inclinação | Resíduo máximo U / V |
| --- | --- | --- | --- |
| Casa-base | (8, 48) → (32, 61), +0,542 | (34, 60) → (59, 48), −0,480 | 0,50 / 0,50 px |
| Chalé de madeira | (7, 60) → (34, 74), +0,519 | (38, 73) → (65, 59), −0,519 | 0,25 / 0,25 px |
| Chalé de pedra | (7, 60) → (34, 73), +0,481 | (40, 72) → (65, 60), −0,480 | 0,50 / 0,25 px |
| Casa de enxaimel | (8, 87) → (33, 99), +0,480 | (38, 99) → (65, 86), −0,481 | 0,50 / 0,75 px |
| Chalé do jardim | (6, 47) → (33, 61), +0,519 | (41, 59) → (64, 48), −0,478 | 0,25 / 0,50 px |
| Solar medieval | (8, 72) → (51, 93), +0,488 | (55, 93) → (84, 78), −0,517 | 0,50 / 0,50 px |

Prancha com trechos medidos e contornos dos lotes (acervo local)

## Como inspecionar

Abra [VillageAssetGallery.unity](../../../Assets/Scenes/VillageAssetGallery.unity) na Unity **6000.3.25f1**. Expanda **Pacote C - Arquitetura residencial**, desabilite a câmera **Vista Dia** do Pacote A e habilite uma câmera do Pacote C por vez. Use a Game View em 4:3 no catálogo e 16:10 nas vistas de quadra e de escala com o Castelo. As câmeras de catálogo mostram o contorno do lote em ocre e ciano. As de quadra alternam entre cerca com terra e muralha com pedra, incluindo a vista noturna. **Pacote C - Escala Castelo** reúne o Castelo, as seis casas e aldeões no tamanho original do jogo.

- Catálogo diurno (acervo local) · Catálogo noturno (acervo local) · Catálogo em escala nativa (acervo local)
- Quadra com cerca e caminhos de terra (acervo local) · Quadra com muralha e calçamento (acervo local) · Quadra à noite (acervo local) · Quadra em escala nativa (acervo local)
- Escala comparada com o Castelo e aldeões (acervo local) · [Validação da Unity](provas/validacao.txt)

## Validação executada

A cópia isolada da Unity 6000.3.25f1 reabriu a cena e renderizou 20 capturas com Direct3D 12, a 32 px por unidade e a 96 px por unidade. O segundo valor corresponde à câmera da Vila com 900 px de altura. A verificação comparou dimensões, pivôs, escala, filtro, ordenação e pixels das máscaras. Os seis lotes da quadra cabem na reserva do perímetro e ficam livres de sobreposição lógica com a rua e entre si. As instâncias da quadra mantêm as paredes do fundo atrás dos telhados e as da frente no primeiro plano. `KingdomValidation.Run` passou 790 verificações.

A galeria é estática. A localização final das portas, a circulação, os limites dos lotes e a oclusão na câmera jogável seguem para a etapa de traçado da Vila. As vistas noturnas demonstram arte, encaixe e ordem de desenho.
