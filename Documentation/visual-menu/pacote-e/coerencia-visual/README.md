# Pacote E — coerência visual do cenário

As composições experimentais **Interior**, **Campo** e **Rio e lago** receberam um terreno mais discreto, com grama oliva, terra quente e água fria. A paleta mantém legíveis as fachadas, as plantas pequenas e as rampas da Ponte. Os caminhos de terra e pedra continuam usando as peças do Pacote B. O quadro de terreno separa os materiais e mostra onde seus encaixes precisam funcionar em conjunto.

## Vegetação

Os pares da galeria usam os sprites e prefabs existentes. Cada inversão fica no `SpriteRenderer.flipX` da instância, em torno do pivô original. O ponto de contato, a escala e a ordenação são os mesmos nas duas orientações. Na pereira, os frutos acompanham a reflexão da copa e conservam o próprio desenho e a luz pintada.

| Onde | Modelos com orientação espelhada |
| --- | --- |
| Interior | Camomila |
| Campo | Bétula, muda de carvalho, muda de abeto, aveleira, junípero, papoula, festuca, grama-espigas e touceira de campo |
| Rio e lago | Taboa, caniço e nenúfares |
| Painel comparativo | Os 13 modelos acima e a pereira |

O campo ganhou duas bétulas de orientações diferentes perto da clareira. A montagem mantém o contorno aberto da trilha. Os ajustes estão em [PacoteE.prefab](../../../../Assets/Art/Converted/ExperimentalVillage/Landscape/Prefabs/Galeria/PacoteE.prefab), nas instâncias das três composições e do painel. O [relatório](provas/validacao.txt) detalha a contagem por composição.

### Orientações preservadas

- Carvalho, cipreste, salgueiro, abeto adulto, macieira e ameixeira conservam a direção dos contrastes de luz na copa e nos troncos.
- Tronco caído, madeira oca e toco conservam a direção das faces cortadas e iluminadas. Rochas conservam a direção das facetas.
- Sebes, canteiros e peças do Pacote B usam orientações próprias para preservar encaixes, projeção das bordas e ocupação.
- As outras flores, gramíneas, plantas aquáticas, arbustos e cogumelos conservam a montagem aprovada. A seleção do painel cobre as repetições mais relevantes da demonstração.

## Catálogo do terreno

[Sprites](../../../../Assets/Art/Converted/ExperimentalVillage/Landscape/TerrenoCoerente/Sprites/) · [Tiles da Unity](../../../../Assets/Art/Converted/ExperimentalVillage/Landscape/TerrenoCoerente/Tiles/) · [Fontes e prompts](producao.md)

| Família | Quantidade | Tiles |
| --- | ---: | --- |
| Grama | 4 | `GramaBase`, `GramaTrevo`, `GramaPalha`, `GramaAcostamento` |
| Terra | 4 | `TerraBase`, `TerraCascalho`, `TerraArgila`, `TerraCompactada` |
| Água | 4 | `AguaBase`, `AguaCorrente`, `AguaRasa`, `AguaOndulacao` |
| Borda terrestre da margem | 15 | `Margem_01` a `Margem_15` |
| Faixa rasa da margem | 15 | `RasoMargem_01` a `RasoMargem_15` |
| Grama para terra | 15 | `GramaTerra_01` a `GramaTerra_15` |

Cada célula-base ocupa um losango de **32 × 16 px**, a **32 PPU**, com pivô em **(16, 8)**. O Tilemap isométrico usa célula **(1, 0,5, 1)** e âncora zero. O módulo de transição ocupa a mesma célula da superfície correspondente. Os sufixos são a soma dos bits das bordas, com **1 para +U**, **2 para +V**, **4 para −U** e **8 para −V**. A orientação indicada é a do vizinho, vista da célula que recebe o tile. Assim, `Margem_03` pertence à grama com água em +U e +V. `RasoMargem_03` pertence à água com terra firme em +U e +V. `GramaTerra_03` pertence à terra com grama em +U e +V. A superfície sólida e sua transição usam a mesma âncora; as duas faces da margem compartilham um único Tilemap de transição. O filtro é Point, com textura sem compressão e sem mipmaps. Tiles sem colisão, próprios para a revisão visual.

Nas três demonstrações, a coleção substitui `Ground_023`, `Ground_024`, `Ground_105` e a versão intermediária `AguaContinua`, e acrescenta terra de apoio no campo. A forma do rio e do lago, suas travessias e o curso dos caminhos seguem os encaixes já usados. Os tiles de origem continuam em `Assets/Tiles` e nas amostras históricas. A cena jogável da Vila mantém a composição atual.

## Inspeção na Unity

Abra [VillageAssetGallery.unity](../../../../Assets/Scenes/VillageAssetGallery.unity) na Unity **6000.3.25f1**. Desabilite **Vista Dia** do Pacote A. Em **Pacote E - Natureza e paisagismo**, habilite uma câmera por vez. Para as composições use a Game View próxima de **3:2**. Para **Terreno novo** use **1,85:1** e para **Vegetação espelhada**, **1,19:1**.

- Quadro de terreno em [escala nativa](provas/terreno-nativo.png) e escala de jogo (acervo local).
- Pares de vegetação em escala nativa (acervo local) e escala de jogo (acervo local).
- Interior dia (acervo local) · amanhecer (acervo local) · — · nativo (acervo local).
- Campo dia (acervo local) · amanhecer (acervo local) · — · nativo (acervo local).
- Rio e lago dia (acervo local) · amanhecer (acervo local) · — · nativo (acervo local) · comparativo (acervo local).

As capturas vêm da cena da galeria na Unity com Direct3D 12, a **32 e 96 px por unidade**. O controle das juntas procurou pixels do fundo ao longo de arestas internas, incluindo encontros entre materiais. A inspeção visual verificou continuidade da margem, leitura do terreno e contraste junto à Ponte e aos caminhos. O [relatório](provas/validacao.txt) guarda as contagens por quadro e o resultado dos 790 checks de `KingdomValidation`.

A margem acompanha o contorno da célula lógica. As referências são estáticas e destinam-se à composição experimental. A aplicação à Vila jogável e outras combinações de margem dependem do futuro desenho do mapa.
