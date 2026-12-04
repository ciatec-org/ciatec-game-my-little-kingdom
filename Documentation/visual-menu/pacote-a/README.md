# Pacote A — arte das construções principais

As referências ao acervo local identificam materiais arquivados junto ao protótipo.

Produção experimental em experiment/ui-redesign. A referência é a revisão v1.6-experimental do SGDD, incluindo a casa-base, os lotes ilustrativos e a preparação de iluminação. As dez novas estruturas estão montadas em prefabs de revisão. O Castelo original permanece como referência.

[Correção de perspectiva de seis estruturas, comparações e originais recuperáveis](revisao-perspectiva/README.md)

[Refino artístico do Museu, Laboratório e Observatório, com as três versões](revisao-identidade/README.md)

## Galeria e prévias

Abra [VillageAssetGallery.unity](../../../Assets/Scenes/VillageAssetGallery.unity) na Unity 6000.3.25f1. Na Hierarchy, a câmera **Vista Dia** está habilitada. Para comparar, desabilite-a e habilite somente **Vista Noite** ou **Vista Componentes** no Inspector. Cada vista tem enquadramento próprio, e a vista de componentes mostra as peças fora das montagens. As ocupações estão indicadas em células lógicas sugeridas. As fotos individuais usam 96 px de tela por unidade, a mesma relação da câmera ortográfica atual da Vila em 900 px de altura.

As capturas a seguir registram o pacote antes da correção de perspectiva. Comparação diurna (acervo local) · Primeira revisão noturna (acervo local) · Galeria noturna original (acervo local) · Peças separadas (acervo local) · Calibração Castelo–Moinho (acervo local)

| Estrutura | Ocupação sugerida | Arte e componentes | Dia | Noite anterior |
| --- | --- | --- | --- | --- |
| Castelo existente | 4 × 4 | Silhueta original para comparação. A amostra de luz extraída do sprite anterior permanece no acervo local. | — | — |
| Moinho | 2 × 2 | Torre, rotor com quatro pás e cubo alinhado ao mancal, máscara para vidros. Lote exterior. | — | — |
| Observatório | 3 × 2 | Cúpula azul-petróleo, telescópio, torre e anexo. Luz baixa junto ao acesso. Lote periférico interno. | — | — |
| Fazenda | 6 × 5 | Celeiro, cultivos, cercado vazio e depósito com ferramentas em arquivos próprios. Luz no celeiro e no depósito. Conjunto exterior. | — | — |
| Mercado | 3 × 2 | Barracas, tecidos, mercadorias e corredor central aberto. Lanternas separam o destaque noturno. Lote central. | — | — |
| Ferraria | 3 × 3 | Forno, bigorna, chaminé e ferramentas, com chama e fumaça em sprites independentes. A base conserva uma brasa visível. | — | — |
| Laboratório | 3 × 2 | Estrutura alquímica, grandes janelas e pequenos frascos coloridos, com vidros iluminados. | — | — |
| Museu | 4 × 3 | Entrada em arco, colunas, frontão com fóssil, janelas e lanternas. | — | — |
| Parque de Diversões | 6 × 4 | Estrutura fixa, rotor e gôndola reutilizável da roda-gigante. Plataforma e conjunto suspenso de cobertura e cavalos do carrossel. As máscaras do rotor e da cobertura ficaram transparentes na revisão. | — | — |
| Ponte | 7 × 2 | Travessia inteiriça com rampas, tabuleiro contínuo, arco de pedra e luzes nos dois acessos. | — | — |
| Casa-base | 2 × 2 | Uma casa de cal, madeira e ardósia, com entrada, anexo e vidros ilumináveis. | — | — |

As ocupações descrevem o chão. Telhados, cúpulas, pás, chaminés e atrações ultrapassam visualmente os lotes. Ajustar as dimensões do encaixe quando o mapa e os lotes definitivos estiverem disponíveis.

## Revisão das máscaras noturnas

A seleção anterior de cores incluía trechos de pedra, madeira, ferragens e caixilhos. As 13 máscaras foram refeitas sobre os pixels dos sprites aprovados. A luz âmbar acompanha vidros, frestas, lanternas e brasas. Travessas, molduras, vegetação e outras oclusões continuam visíveis. As duas máscaras do Parque permanecem importadas e transparentes, pois as regiões antes iluminadas eram ferragens e medalhões decorativos.

A Unity 6000.3.25f1 renderizou a galeria isolada e provas de cada estrutura a **32 px por unidade** (um pixel de tela por pixel de arte) e **96 px por unidade** (escala da câmera da Vila a 900 px de altura). A auditoria verificou dimensões, pivôs, posições projetadas, escala, camada e ordem de desenho e filtro Point nos 13 pares de base e máscara. Na inspeção histórica do Castelo original, a escala local de 0,32 compensava os 100 PPU da base em relação aos 32 PPU da máscara local. Foram preservados a arte diurna, a tonalização azul da galeria, os prefabs e os arquivos de importação.

- Galeria noturna revisada (acervo local) · Prancha em escala nativa (acervo local) · [Auditoria de encaixe na Unity](provas/revisao-noturna/auditoria-unity.txt)
- Mercado (acervo local) · Laboratório (acervo local) · Museu (acervo local) · Observatório (acervo local) · Fazenda celeiro (acervo local) e depósito (acervo local)
- Castelo (acervo local) · Moinho (acervo local) · Casa-base (acervo local) · Ferraria (acervo local) · Ponte (acervo local) · Parque roda-gigante (acervo local) e carrossel (acervo local)

A validação cobre vistas estáticas da galeria. O pequeno ponto claro abaixo e à esquerda do Castelo já estava nas galerias diurna e noturna anteriores e permanece na referência aprovada.

## Padrão artístico e importação

- O Castelo usa um PNG de **128 × 144** com pivô inferior central e importação a 100 PPU. O renderer original está a **3,125×**, o que equivale a **32 pixels de arte por unidade**. As novas artes usam 32 PPU com escala unitária como base. O aldeão original (textura de 10 × 18, 96 PPU) foi incluído apenas como régua, na sua escala de jogo.
- Na perspectiva ortográfica pseudo-isométrica, as verticais são mantidas e as direções do chão seguem o losango da grade atual de 1 × 0,5. A face mais clara do Castelo estabelece luz a partir do alto à esquerda. Pedra em creme e cinza frio, madeira em castanho e contornos localizados nas regiões de oclusão orientam a paleta. Os telhados variam em ardósia, terracota e cobre para distinguir as funções.
- As fontes foram produzidas no **ImageGen integrado** como sprites ou pranchas transparentes. O pós-processamento recortou as peças, removeu o halo da borda por limiar de alfa e reduziu ao tamanho nativo por vizinho mais próximo. As máscaras usam recoloração seletiva dos pixels de vidros, lanternas, frestas e brasas já presentes nas ilustrações. Cada máscara conserva o retângulo e o alinhamento da parte correspondente. Os edifícios foram desenhados pelo ImageGen.
- Os sprites Unity usam modo Single, filtro Point, alfa, sem mipmaps e sem compressão de textura. Os novos pivôs de edifícios ficam perto da base. O rotor do Moinho usa o centro do cubo, o rotor da roda-gigante usa o eixo e as gôndolas têm o pivô junto ao gancho. As máscaras seguem o pivô e a posição das respectivas partes.
- A travessia antiga usa uma diagonal ascendente para a direita e tem três células de cruzamento no mapa atual. A nova Ponte conserva essa direção, com extensão de arte de cerca de 4,1 unidades incluindo as rampas. Este pacote entrega uma peça contínua. Largura do rio, encaixe dos acessos e eventual modularização devem ser revistos no plano espacial.

## Arquivos, fontes e revisão

- [Sprites de cada construção](../../../Assets/Art/Converted/ExperimentalVillage/Buildings/)
- [Prefabs de revisão](../../../Assets/Art/Converted/ExperimentalVillage/Gallery/Prefabs/) e [cena isolada](../../../Assets/Scenes/VillageAssetGallery.unity)
- [Prompts completos](prompts.md), [pranchas-fonte do ImageGen](fontes/) e [SHA-256 das fontes](fontes/SHA256.txt)
- [Resultado da importação e reabertura da cena](provas/importacao.txt)

Castelo e aldeão são reúsos locais para comparação e permanecem nos seus caminhos originais. A origem técnica dessas imagens consta em [ThirdPartyAssets.md](../../ThirdPartyAssets.md). Autor individual e licença de redistribuição desses reúsos ainda precisam ser confirmados. A arte recém-gerada está identificada por prancha, prompt e referência. As pranchas foram arquivadas na íntegra.

As vistas de dia e de noite são comparações estáticas, com tonalização de revisão e máscaras contextuais. O eixo e as gôndolas da roda-gigante podem ser editados separadamente. O percurso completo, a folga no embarque e as gôndolas sempre verticais durante a rotação são verificações para a etapa de animação. Cobertura e cavalos constituem um conjunto suspenso com pivô separado da plataforma. O movimento individual dos cavalos permanece fora da montagem atual. Algumas fachadas novas são mais frontais e têm mais gradações de material que o Castelo, ponto para avaliação artística em conjunto com o futuro cenário.

As 11 estruturas foram importadas e renderizadas em uma cena reaberta na Unity. Para a avaliação manual, compare o Moinho, a Casa e a Ponte no Game View com zoom de 100%, inspecione a montagem da roda-gigante na vista de componentes e alterne para a vista noturna para conferir se as máscaras acompanham portas, vidros e aberturas. A galeria está separada das cenas do jogo, da build oficial e da coleção de construções jogáveis.
