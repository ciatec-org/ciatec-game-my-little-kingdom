# Padrão de projeção da Vila e auditoria dos Pacotes A e B

As referências ao acervo local identificam materiais arquivados junto ao protótipo.

Use o Castelo aprovado para conferir a linguagem do desenho e a grade de `Village.unity` para medir a geometria. A câmera ortográfica da Vila tem tamanho 4,6875. A grade é Isometric, célula (1, 0,5, 1), com âncora zero no Tilemap Terrain.

As medições do Pacote A abaixo registram a arte anterior à intervenção. As medições posteriores estão na [revisão de perspectiva do Pacote A](pacote-a/revisao-perspectiva/README.md).

## Padrão para os próximos pacotes

| Passo lógico | Célula nativa Unity | Δ no mundo (X, Y) | Δ na arte a 32 PPU | Δ na câmera da Vila a 1600 × 900 |
| --- | --- | --- | --- | --- |
| +U, direita e abaixo | (0, −1, 0) | (+0,5, −0,25) | (+16, +8) px | (+48, +24) px |
| +V, direita e acima | (1, 0, 0) | (+0,5, +0,25) | (+16, −8) px | (+48, −24) px |

Os pixels de tela têm origem no topo e Y crescente para baixo. Partindo de um ponto de contato no chão, um deslocamento lógico (u, v) projeta `Δx = 16(u + v)` e `Δy = 8(u − v)` na arte. As arestas horizontais paralelas à grade têm ângulos de tela de ±26,565°, ou passos de 2 px na horizontal por 1 px na vertical. As verticais arquitetônicas permanecem verticais. O losango de uma célula mede 32 × 16 px a 32 PPU. A 900 px de altura da viewport, a imagem usa 96 px de tela por unidade do mundo.

1. Antes da arte final, desenhe o polígono do chão na grade. Identifique as faces, os contatos, o pivô e as entradas ou saídas. Uma peça reta de duas células do perímetro liga pontos separados por 32 × 16 px projetados. Registre o lado e o sentido de cada conexão.
2. Valide dois eixos em arestas retas reconhecíveis à mesma cota, como embasamentos, travessas ou fiadas. Para uma aresta paralela à grade, trace a reta 2:1 entre os pontos de projeto e verifique se a rasterização fica a até cerca de 1 px em Y. Identifique separadamente inclinações de telhados, arcos, rampas, objetos circulares e peças orientadas fora dos eixos.
3. Registre ocupação lógica, silhueta, dimensões do sprite e contato no chão como dados distintos. Uma construção pode ter telhado e beiral fora da projeção do lote. Use o ponto no chão para o pivô e a ordenação. Teste as faces junto a objetos vizinhos, em especial na frente da câmera.
4. Importe a 32 PPU, Point e escala unitária para artes novas. O Castelo é uma referência reaproveitada a 100 PPU, com escala 3,125 no renderer de base, equivalente a 32 PPU. A importação determina a densidade. A posição das arestas no desenho determina a perspectiva.
5. Confira o encaixe com dois ou mais módulos consecutivos, a junção em esquina e a passagem pelo portão sobre a grade. Monte um quadro a 1 px por pixel de arte e outro na escala de jogo. Se uma aresta estrutural divergir, corrija o desenho na origem. Use deslocamentos inteiros de partes separadas para corrigir um ponto de encaixe confirmado.
6. Use a mesma tela e a mesma projeção para luz e arte-base. Compare os quatro cantos projetados e preserve o caixilho e a oclusão. No Castelo, mantenha a compensação de escala existente na máscara.

## Pacote A — diagnóstico da arte aprovada

As medições são amostras de arestas visíveis dos PNGs, em coordenadas de pixel com origem no canto superior esquerdo. Os números aproximam pontos escolhidos na arte. Os contornos verdes mostram as **ocupações sugeridas** da galeria. Essas amostras servem para o padrão visual. A planta e os pontos de interação definitivos dependem do desenho espacial.

| Estrutura | Ocupação | Diagnóstico |
| --- | --- | --- |
| Castelo | 4 × 4 | Bordas do embasamento de (3, 104) a (64, 134) e daí a (125, 104). Inclinações aproximadas de +0,49 e −0,49. Referência de compatibilidade com a grade. |
| Casa-base | 2 × 2 | Desvio confirmado na base da fachada. De (6, 55) a (33, 61), a inclinação é +0,22. O trecho amostrado da lateral dá aproximadamente −0,33. A fachada mais frontal aparece também abaixo do telhado, perto da linha de fundação. |
| Moinho | 2 × 2 | A base e a varanda são curvas. As pás giram em plano vertical. A ocupação cabe na comparação visual, com confirmação da planta pendente. |
| Observatório | 3 × 2 | O embasamento reto do anexo dá aproximadamente +0,13. A cúpula e o anel da torre são volumes arredondados. |
| Fazenda | 6 × 5 | No embasamento do celeiro, (6, 63) a (44, 70) dá +0,18. As bordas longas do terreno cultivado são próximas ao 2:1. A passagem e os segmentos curtos do cercado têm formas próprias. O pé do depósito está parcialmente oculto pelas ferramentas. |
| Mercado | 3 × 2 | As bancas e o muro em U misturam alinhamentos. A projeção de toda a planta fica indeterminada pela fragmentação do piso e pela oclusão junto ao muro. |
| Ferraria | 3 × 3 | A base amostrada, de (24, 89) a (57, 95), dá +0,18. Chama e fumaça são componentes decorativos separados. |
| Laboratório | 3 × 2 | Travessa reta da lateral, de (42, 58) a (77, 54), dá −0,11. A divergência é visível na parede, além das inclinações do telhado. |
| Museu | 4 × 3 | A base da frente, de (8, 95) a (73, 101), dá +0,09. A lateral aproxima-se da direção esperada. A escadaria tem projeção própria. |
| Parque | 6 × 4 | Roda, gôndolas, cobertura e cavalos têm planos móveis ou formas curvas. Os contatos visíveis da plataforma e do suporte dão referência de posição. A confirmação da planta do conjunto fica pendente. |
| Ponte | 7 × 2 | O parapeito longitudinal amostrado, de (31, 49) a (95, 17), dá −0,50. Rampas e arco apresentam mudanças de cota. |

O Pacote A permanece como referência artística aprovada. A Casa-base é o caso prioritário para uma futura revisão de desenho. Museu, Laboratório, Ferraria e os volumes retos do Observatório e do celeiro também pedem atenção quando houver aprovação para revisar a arte. A auditoria preservou os PNGs, prefabs, pivôs e máscaras do Pacote A.

## Pacote B — encaixes auditados

- **Cerca.** As travessas de U e V acompanham os eixos. A peça V tinha extensão opaca de 30 px na horizontal para um passo de repetição de 32 px, deixando duas colunas vazias. O prefab quadrado passou a usar um poste existente em cada uma das dez juntas V, nos mesmos nós. A correção preserva a abertura, a geometria da faixa e a escala da arte.
- **Muralha, portões e torres.** Fiadas e embasamentos amostrados acompanham o 2:1 dentro da resolução do desenho. O arco e os dentes das ameias explicam a variação da linha superior. As folhas abertas do portão de madeira têm direções próprias. Bases, dois eixos dos portões e pés das torres foram conferidos contra o chão. A diferença visual de massa entre versões é compatível com a mesma reserva lógica. A largura transitável permanece uma decisão do mapa futuro.
- **Lotes.** As fileiras de pedras exibiam desvios de até 2 px no encontro com a borda. Os grupos foram transladados em pixels inteiros e a pedra central do marcador existente passou a marcar o vértice em todas as orientações. Permanecem os mesmos canvases, pivôs e contornos lógicos. Cordas e estacas usam as bases dos pinos como referência.
- **Caminhos.** As duas famílias usam uma célula de 32 × 16, pivô central e os mesmos eixos do Tilemap. A montagem e os perfis de conexão foram conferidos junto à geometria do perímetro.
- **Ordenação e iluminação.** A posição no chão continua definindo a sobreposição. As 13 máscaras do Pacote A e as três do Pacote B mantêm os quatro cantos projetados, pivôs e ordem de desenho. A ausência de luz própria no Parque segue registrada para o Pacote F.

## Evidências e limites

- Castelo e Casa em escala nativa (acervo local) · Castelo e Casa na escala de jogo (acervo local) · Ocupações e arestas do Pacote A (acervo local)
- Arestas do Pacote B (acervo local) · Encaixes anteriores (acervo local) · Encaixes revisados (acervo local)
- Perímetros em escala nativa (acervo local) · Perímetros na escala de jogo (acervo local) · Perímetros e luzes à noite (acervo local) · [Saída da auditoria da Unity](provas/perspectiva/validacao.txt)

As pranchas foram capturadas na Unity 6000.3.25f1 com grade, contornos de chão e guias sobrepostas. Na cópia isolada, o validador do Pacote B reabriu a galeria e conferiu novamente 40 bordas conectadas por material. `KingdomValidation.Run` passou 790 verificações. A auditoria cobre arte, montagem e referências da galeria experimental. A integração com a Vila jogável, os limites finais de lotes e a passagem em jogo permanecem abertos.
