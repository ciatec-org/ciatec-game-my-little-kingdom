# Pacote B — Infraestrutura modular

As referências ao acervo local identificam materiais arquivados junto ao protótipo.

O catálogo experimental usa a arte do Pacote A e o Castelo como referências visuais. A cerca, a muralha, os caminhos e os lotes são amostras reutilizáveis. As dimensões desta galeria servem à comparação visual e deixam em aberto o tamanho e o traçado da Vila.

[Auditoria comparativa e padrão de projeção da Vila](../padrao-projecao-vila.md)

## Catálogo

[Sprites](../../../Assets/Art/Converted/ExperimentalVillage/Infrastructure/Sprites/) · [Prefabs](../../../Assets/Art/Converted/ExperimentalVillage/Infrastructure/Prefabs/) · [Tiles](../../../Assets/Art/Converted/ExperimentalVillage/Infrastructure/Tiles/) · [Pranchas e prompts do ImageGen](prompts.md)

| Família | Peças | Tela do sprite (px) |
| --- | --- | --- |
| Madeira | Retas U e V, poste, terminal com ferragem e portões abertos U e V | Retas 42 × 46, poste 12 × 26, terminal 12 × 27, portões 86 × 74 |
| Pedra | Retas ameadas U e V, pilar de remate, torre de canto e portões abertos U e V | Retas 42 × 43, pilar 14 × 29, torre 32 × 47, portões 80 × 77 |
| Luz noturna | Vidro das lanternas dos dois portões de pedra e da torre | Mesma tela e pivô dos sprites de origem |
| Caminhos | 16 conexões convencionais e quatro transições largas por material, com um Tile da Unity por variante | 32 × 16 e pivô central em (16, 8) |
| Lotes | Pedras e cordas em U e V, estaca com tecido e marcador de canto | Pedras 24 × 17, cordas 28 × 25, estaca 17 × 24, canto 22 × 19 |

Os prefabs de esquina trazem as quatro combinações de eixos para madeira, pedra com torre e pedra com pilar baixo. As amostras montadas incluem dois perímetros de 12 × 12, duas redes de caminhos e lotes de 2 × 2, 3 × 2, 4 × 3 e 6 × 5. O 6 × 5 testa a escalabilidade da marcação para a Fazenda. A demonstração inclui o Castelo, a Casa-base e a grama existente da Vila como referências.

## Conexões e ocupação

A base é a grade **Isometric** da Vila com célula Unity **(1, 0,5, 1)** e âncora zero. Em coordenadas de autoria, U aponta para a direita e para baixo (0,5, −0,25), e V para a direita e para cima (0,5, 0,25). Na grade nativa da Unity, +U corresponde a (0, −1, 0) e +V a (1, 0, 0). Um passo projeta 16 px na horizontal e 8 px na vertical a **32 PPU**. O ajuste do sprite é Point, tela completa, fundo transparente, sem compressão ou mipmaps. Pivôs customizados das peças elevadas referenciam o eixo no chão, no centro do vão ou no centro da base.

| Elemento | Regra de encaixe |
| --- | --- |
| Reta | Entre dois nós no mesmo eixo, separados por duas células. Posicione o pivô no ponto médio. Use um poste no encontro de duas retas de madeira no eixo V. |
| Portão aberto | Substitui duas retas, compartilhando os nós externos, com vão em quatro passos de grade. Os exemplos reservam U4 a U8 em V0. |
| Vértice e término | Aplique o poste, pilar ou torre no nó. Os prefabs de canto encaixam uma reta em cada eixo, sem girar o desenho na tela. Use o pilar baixo nos ângulos internos; o ensaio quadrado usa torres nos vértices de pedra. |
| Faixa do perímetro | Reserve uma célula lógica para cada lado da linha central, inclusive espaço de 2 × 2 em torno dos vértices. Essa faixa e a passagem do portão são comuns às duas versões. Dentro dessa reserva, a arte pode ultrapassar visualmente o chão por causa da altura. |
| Lote | Os marcos ocupam a borda de uma área U × V. Coloque pedras por passo e estacas ou uma pedra central nos vértices. Cordas são uma opção de montagem. Retire os marcos do acesso quando a porta e o caminho definitivos estiverem definidos. |

Os Tiles usam bits **1 = +U**, **2 = +V**, **4 = −U**, **8 = −V** no nome decimal `00`–`15`. `00` é a peça isolada. Um bit é remate, dois são reta ou curva, três são junção em T e quatro são cruzamento. Una sempre bits opostos. O mesmo perfil nominal serve a vias principais e decorativas. `Wide_0` a `Wide_3` têm uma saída larga em +U, +V, −U e −V, respectivamente, e uma saída nominal no lado oposto. Una as faces largas aos pares (`0↔2`, `1↔3`) para criar uma pequena área de expansão. Todas as peças têm uma célula de ocupação. Os Tiles são visuais, sem colisor.

A galeria desenha na ordem grama, caminhos, marcos de lote e estruturas. Para as estruturas, a ordenação parte da coordenada vertical do ponto no chão. Os postes e as torres recebem prioridade no encontro de peças. Cada máscara de luz fica uma ordem acima de sua base dentro do mesmo **Sorting Group**. A luz usa pixels dos vidros já presentes nos desenhos. A vista noturna aplica a tonalização azul da revisão do Pacote A e habilita só as máscaras.

## Galeria e evidências

Abra [VillageAssetGallery.unity](../../../Assets/Scenes/VillageAssetGallery.unity) na **Unity 6000.3.25f1**. Expanda **Pacote B - Infraestrutura**. Desative a câmera do Pacote A antes de habilitar uma das câmeras **Pacote B - Vista Dia**, **Vista Noite**, **Vista Catalogo** ou **Vista Lanternas**. Use Game View em proporção aproximada de 4:3 para a composição geral. As quatro câmeras do Pacote B ficam desabilitadas por padrão.

As capturas abaixo registram a entrega original. As pranchas com grade mostram as juntas V e os marcos de lote após a revisão de perspectiva. Encaixes revisados (acervo local) · Perímetros revisados na escala de jogo (acervo local)

- Catálogo individual (acervo local) · Galeria de dia (acervo local) · Galeria de noite (acervo local)
- Escala nativa de 32 px por unidade (acervo local) · Cerca na escala de jogo (acervo local) · Muralha na escala de jogo de dia (acervo local) e de noite (acervo local)
- Caminhos e lotes montados (acervo local) · Lanternas dos portões e da torre (acervo local) · [Auditoria da Unity](provas/validacao.txt)

A revisão visual incluiu a escala nativa de 32 px por unidade e capturas de 96 px por unidade, equivalentes à escala da Vila a 900 px de altura. A auditoria conferiu 23 pontos partilhados entre os perímetros, 40 bordas conectadas por material e o encaixe das três máscaras. `KingdomValidation.Run` passou 790 verificações na cópia isolada.

Os exemplos usam vistas estáticas. Alturas, reservas de circulação, visibilidade perto de construções e transições entre a ponte e o portão precisam ser revistas no mapa futuro. O pacote não vincula módulos à navegação, ao posicionamento interativo nem à evolução do perímetro. A iluminação pendente da roda-gigante e do carrossel do Parque fica registrada para o **Pacote F**, com luminárias próprias em vez de máscaras sobre ferragens e medalhões.
