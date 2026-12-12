# Castelo — revisão artística

A torre central de ardósia, a bandeira vermelha, o portão em arco e a planta fortificada dão continuidade ao Castelo anterior. A revisão acrescenta profundidade às torres e às ameias, fiadas de calcário, um escudo sobre a entrada e um ritmo mais claro de vãos. O teto e a torre maior destacam a silhueta acima das construções vizinhas. A luz superior esquerda mantém a leitura da face em pedra e da lateral sombreada.

## Escala e implantação

| Referência | Silhueta opaca a 32 px/u |
| --- | ---: |
| Castelo atualizado | **216 × 244 px** |
| Castelo anterior | 125 × 122 px |
| Laboratório | 83 × 94 px |
| Museu | 90 × 106 px |
| Observatório | 87 × 116 px |
| Mercado | 92 × 57 px |
| Solar | 84 × 92 px |

As medições usam sprites montados e escala unitária do Castelo novo, com os ajustes existentes de importação nas referências. A comparação também mediu as outras construções, incluindo a Fazenda e o Parque. O Castelo atualizado teve a maior largura e altura na amostra. Os aldeões das vistas mantêm o sprite e a escala originais. [Medições completas](provas/validacao.txt)

A reserva sugerida é de **7 × 7 células**, em lugar da referência anterior de **4 × 4**. É a área da fortificação no chão. A escada avança sobre a aproximação. A reserva foi montada dentro da muralha de **12 × 12 do Pacote B**, com o acesso a **0,120 unidade de mundo** do centro de piso mais próximo. Em quatro trechos de embasamento, as inclinações medidas foram **+0,500, +0,500, −0,510 e −0,500**. A vista de grade mostra a reserva e as projeções U e V. Composição com grade (acervo local) · Portão, caminho e aldeões (acervo local)

## Arte e luz

A base e a máscara têm a mesma tela (**224 × 252 px**) e o mesmo pivô (110, 62) em coordenadas de importação da Unity. Ambas usam **32 PPU**, Point, Full Rect e escala unitária no prefab. O arquivo do ImageGen foi recortado e reduzido proporcionalmente. O [guia 2:1](fontes/guia-projecao.png) serviu de referência para a geração. [Arte-fonte](fontes/Castelo-ImageGen.png)

A camada âmbar usa **309 pixels** das 12 janelas. As molduras e o portão conservam a arte da base. Na captura noturna a 32 px/u, alternar apenas essa camada mudou os mesmos 309 pixels. A composição reutiliza o controlador de iluminação do Pacote F1, com a máscara apagada de tarde e ativa à noite. Castelo nativo de dia (acervo local) · Castelo nativo à noite (acervo local) · Dia em escala de jogo (acervo local) · Noite em escala de jogo (acervo local)

<details>
<summary>Prompt de produção</summary>

> Paint ONE isolated, professional, transparent sprite for a feudal village Castle in an established medieval fantasy pixel-art game. The first reference is the very same approved Castle character and your task is a faithful upgrade: it still has the recognizable wide fortified limestone quadrangle, its single large arched gate on the visible LEFT-facing front curtain, its dominant central slate-blue pyramidal roof, and ONE noble brick-red pennant on top. Increase presence and beauty substantially, give well-crafted masonry with strong pixel cluster art, chunky deliberate stone blocks, deeper arched recessed windows, occasional modest rust-red textile, a coat of arms during daytime above the gate without glyphs, distinctly designed offset battlement towers, crenellations and carefully trimmed cornices. Larger, stronger structural silhouette than the museum or laboratory, at the same effective pixel density, without becoming a fantasy cathedral or a different many-spired castle. Preserve traditional square keep, no fantasy magic effects. Warm light limestone upper-left faces, muted sage-grey shadowed faces, handcrafted slate roof and weathered brass, lighting strictly from top left, images 3 and 4 are the game's modern quality direction. Architecture readable from a distance, lots of large calm groups broken with small deliberate details. High-polish hand-painted professional sprite art, tightly clustered hard edges, no anti aliased painterly gradients or vector outlines, intended to be reduced to roughly 192 pixels across at native 32 pixels per unit. Important: image 2 is the technical layout PROJECTION GUIDE, not output artwork. Keep roughly that tall aspect ratio, use its 6 by 6 cell central fortress plot and do not render the guides themselves. The TWO main visible straight stone foundation edges follow the same 2:1 isometric angle as the old castle, exactly one pixel vertical for every two horizontal. The closest foundation corner sits at approximately CENTER of the horizontal range. Its flanking footprint corners are both roughly halfway up from that point to the guide's rear edge; geometry specifically native footprints L (8,181), near (104,229), R (200,181), repeat with equal opposing slopes. All structural verticals remain vertical. Do not make the building front-on, do not create a flat horizontal front facade. No turf, road, rocks, extended courtyard, drawn shadows on ground, white outlines, text, other image panels, or scene. Standalone complete opaque stone building rendered all the way to its stone foundation against genuine transparent surroundings. Daytime, all windows currently unlit with extremely dark indigo panes that will receive a precise separate small light mask later. Entire sprite and flag uncropped.

Referências usadas no ImageGen — Castelo anterior, guia técnico da projeção, Museu e Laboratório aprovados.

</details>

## Galeria e arquivos

Na Unity **6000.3.25f1**, abra a cena da galeria e desabilite **Vista Dia** do Pacote A. Habilite **Castelo - revisão artística** e deixe ativa uma das quatro vistas filhas por vez. **Vila com Castelo** vem ativa ao ligar o grupo e usa Game View de 1600 × 900 para a escala de referência. Nessa vista e na inspeção de alvenaria, dê Play e use **2** para tarde, **4** para noite e **0** para retomar o ciclo. Ligue **Ocupação sugerida 7 × 7** para ver a grade. [VillageAssetGallery.unity](../../../Assets/Scenes/VillageAssetGallery.unity)

- Arte Unity e máscara. [Pasta Castle](../../../Assets/Art/Converted/ExperimentalVillage/Buildings/Castle/)
- Montagem reutilizável com âncora **Soleira do portão**. [CastleLandmark.prefab](../../../Assets/Art/Converted/ExperimentalVillage/Gallery/Prefabs/CastleLandmark.prefab)
- Composição e câmeras. [CastleLandmarkReview.prefab](../../../Assets/Art/Converted/ExperimentalVillage/Gallery/CastleReview/CastleLandmarkReview.prefab)
- Castelo anterior, novo e Laboratório. Nativo (acervo local) · Escala de jogo (acervo local)
- Castelo, Museu, Observatório, Mercado e Solar. Nativo (acervo local) · Escala de jogo (acervo local)
- Vila em escala de jogo. Dia e noite (acervo local) · Dia (acervo local) · —
- Vila em escala nativa. Dia (acervo local) · —

A verificação reabriu a cena, conferiu a projeção, os arquivos de importação, a máscara e o encaixe do lote e renderizou a **32 e 96 px/u**. `KingdomValidation.Run` passou **790 verificações**. O Castelo original e as composições anteriores continuam disponíveis para comparação. O encaixe no mapa jogável, as folgas de circulação e a colocação definitiva do lote continuam pendentes. [Relatório da Unity](provas/validacao.txt)

[Castelo de dia](provas/castelo-dia-nativa.png) · [Castelo à noite](provas/castelo-noite-nativa.png).
