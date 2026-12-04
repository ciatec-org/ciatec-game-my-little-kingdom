# Pacote E — Natureza e paisagismo

O catálogo experimental reúne **47 modelos em 12 famílias**. Cada modelo tem um sprite e um prefab reutilizável. As três frutas e o miolo das sebes são sprites independentes. A galeria apresenta os modelos em escala nativa e de jogo e reúne três composições isoladas.

[Catálogo, dimensões e vistas individuais](catalogo.md) · [Sprites](../../../Assets/Art/Converted/ExperimentalVillage/Landscape/Sprites/) · [Prefabs](../../../Assets/Art/Converted/ExperimentalVillage/Landscape/Prefabs/) · [Proveniência e prompts](prompts.md)

## Reserva de chão e copa

A grade da Vila é isométrica, com célula (1, 0,5, 1). A arte nova usa **32 PPU**, filtro Point, tela completa, alfa e escala unitária. Os eixos são U = (+16, +8) px e V = (+16, −8) px em coordenadas do PNG, com Y crescente para baixo. O ponto de contato com o chão define o pivô e a ordem de desenho.

As dez árvores e mudas usam reserva de tronco de **1 × 1**. A copa ultrapassa essa reserva em largura e altura. A vista **Copa e tronco** mostra o contorno aproximado projetado da folhagem e a célula do tronco. Posicione as copas maiores longe de portas, caminhos e áreas de leitura da fachada. Canteiros, sebes e troncos compridos têm reservas próprias no catálogo.

## Sebes

As retas U e V recebem nós separados por duas células no mesmo eixo. O pivô fica no meio. Os remates têm um encaixe a meia célula do centro. Os cantos pintados têm braços +U/+V e −U/+V, com encaixes a uma célula da dobra. Marcadores **Encaixe** no prefab indicam essas posições. O miolo de folhagem cobre a junção entre peças. Nas outras combinações, as retas dos dois eixos compartilham o nó com o mesmo miolo, como no exemplo de sebes. A escala e a orientação pintadas são mantidas na montagem.

## Composições e terreno

- **Interior.** Árvores junto da muralha, sebes baixas, canteiros perto das casas, rua livre e lote de construção visível.
- **Campo.** Grupos de carvalhos e abetos em zonas distintas, com clareira central, trilha de terra e plantas baixas junto das bordas.
- **Rio e lago.** Uma superfície isométrica contínua de grama e água clara, com nenúfares dentro do lago e touceiras na beira. A Ponte e os caminhos usam arte aprovada.

A auditoria leu os Tilemaps originais de grama, terra e água e separou as famílias de água clara e escura para inspeção. Os tiles existentes usam 96 PPU, alfa, filtro Point e ocupam a mesma célula lógica dos adereços novos. A margem da galeria compõe a grama original e [um tile de água contínua](../../../Assets/Art/Converted/ExperimentalVillage/Landscape/Terrain/AguaContinua.asset) a 32 PPU em um único Tilemap. A peça reaproveita o losango original e elimina a faixa escura onde células de água se encontram. A arte da margem conserva as variantes de borda escolhidas nos cantos externos. Amostras dos tiles (acervo local) · [Auditoria do mapa de origem](provas/terreno.txt)

As composições da galeria agora usam o [terreno experimental e as variantes espelhadas](coerencia-visual/README.md). Os registros acima documentam a montagem anterior.

As referências ao acervo local identificam materiais arquivados junto ao protótipo.

## Inspeção na Unity

Abra [VillageAssetGallery.unity](../../../Assets/Scenes/VillageAssetGallery.unity) na Unity **6000.3.25f1**. Desabilite **Vista Dia** do Pacote A e habilite uma câmera de **Pacote E - Natureza e paisagismo** por vez. Para as composições, use a Game View próxima de 3:2. As câmeras **Copa e tronco**, **Encaixes de sebe**, **Componentes** e **Terreno original** mostram os ensaios específicos.

- Catálogo em escala nativa (acervo local) · Copas e ocupação (acervo local) · Frutos e miolo (acervo local)
- Sebes em escala de jogo (acervo local) · Sebes em escala nativa (acervo local)
- Interior dia (acervo local) · amanhecer (acervo local) · —
- Campo dia (acervo local) · amanhecer (acervo local) · —
- Rio e lago dia (acervo local) · amanhecer (acervo local) · — · margem nativa (acervo local)

## Validação executada

A Unity **6000.3.25f1** reabriu a área isolada e produziu **75 capturas** com Direct3D 12. O catálogo nativo usa **32 px por unidade**. A escala de jogo usa **96 px por unidade**, equivalente à câmera da Vila a 900 px de altura. A auditoria confirmou imports, alfa, pivôs, frutos, referências dos prefabs e portas de encaixe das sebes. A união das retas com o miolo cobriu **72 de 72 amostras** em cada eixo.

Na margem, a primeira composição evidenciou contornos escuros que estavam nos tiles originais de água e um deslocamento das rampas em relação à trilha. O tile `AguaContinua` usa a nova superfície artística com alfa extraído do losango original. As variantes com borda ficam em seis cantos externos. A trilha passa sob as extremidades das rampas e a distância máxima entre os centros projetados da rampa e da aproximação ficou em **0,150 unidade de mundo**. Entre os tiles, **450 pontos amostrados por escala** ficaram livres de frestas de fundo.

Margem inicial (acervo local) · Margem revisada (acervo local) · [Relatório da Unity](provas/validacao.txt)

`KingdomValidation.Run` passou **790 verificações**. Os hashes confirmaram a integridade dos Pacotes A–D. `git diff --check` passou.

## Limites

As ocupações e as folgas são referências para o futuro mapa. A camada de frutos é independente das copas e a folhagem aquática tem seu próprio renderer. O movimento, a iluminação funcional e a integração do ambiente ficam para o Pacote F, incluindo a iluminação pendente do Parque de Diversões.
