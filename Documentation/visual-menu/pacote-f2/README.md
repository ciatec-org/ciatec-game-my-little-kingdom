# Pacote F2 — animação ambiental e estrutural

A área **Pacote F2 - Animações** fica isolada na galeria. Desabilite **Vista Dia** do Pacote A, ative o grupo F2 e mantenha uma vista filha ativa por vez. **Vila em movimento** mostra o conjunto. As outras vistas concentram **Moinho e Parque**, **Fontes, corrente e folhagem** e **Fogo, fumaça e tecidos**. Use 1600 × 900 para a escala de jogo. [VillageAssetGallery.unity](../../../Assets/Scenes/VillageAssetGallery.unity)

Em Play Mode, foque a Game View. **Espaço** pausa ou retoma o movimento. **1–4** selecionam amanhecer, tarde, entardecer e noite, e **0** retoma a iluminação automática. A pausa das animações é independente da prévia de luz. O ciclo F1 mantém **600 s** por padrão e conserva as transições.

## Catálogo

| Animação | Montagem e parâmetros |
| --- | --- |
| Moinho | Pás e cubo aprovados no mancal original. Rotação contínua a 26°/s. |
| Roda-gigante | Rotor no eixo aprovado, oito gôndolas verticais com percurso calculado a partir dos ganchos. Volta de 47 s. A iluminação noturna vem das luminárias fixas do acesso. |
| Carrossel | Cobertura separada dos três cavalos, hastes abaixo do teto e mastro entre os planos de trás e da frente. Elipse com raio horizontal de 0,46 unidade e metade desse raio no eixo vertical. Volta de 17 s. Elevação de até 0,025 unidade. |
| Fontes | Nas duas fontes, a faixa de brilho percorre a pintura da água móvel continuamente. Bacia e pedestal ficam fixos. Na fonte octogonal, os arcos partem do bico superior. |
| Rio e lago | Cristas reaproveitadas do Pacote E, com deslocamentos pequenos, fases diferentes e entrada e saída graduais. Intervalos de 3,90–5,90 s nas amostras. |
| Tecidos e bandeiras | Um efeito oscila só o tecido, com a região de amarração imóvel. A bandeira do Castelo usa recorte exato da arte aprovada. O estandarte ondula a partir da travessa superior. |
| Chaminés | Fumaça pintada reaproveitada na Ferraria e na casa enxaimel. Ela sobe, se dispersa e reaparece em 6,4 ou 8,3 s. Cada chaminé usa um sprite. |
| Ferraria | O corpo da chama oscila com a base ancorada na fornalha. Um clarão quente discreto no piso oscila com intensidade própria. |
| Lanternas e tochas | Vidros e chama modulam a intensidade sem deslocar o suporte. A emissão das fontes artificiais segue o F1. |
| Árvores e arbustos | A bétula e a aveleira oscilam no topo em passos de pixel. A base permanece ancorada. |
| Vegetação aquática | Taboas, caniços e nenúfares recebem movimento suave com fases distintas. |

Os onze PNGs novos são recortes de arte aprovada. Cobertura, cavalos, mastros e hastes vêm do Parque do Pacote A. A lanterna reduzida vem do F1, as cristas vêm do Pacote E e a bandeira vem do Castelo aprovado. O Castelo se recompõe pixel a pixel na pose neutra. Nenhum quadro de arte novo foi necessário. Os recortes usam **32 PPU**, Point e pivôs de acordo com a peça. [Recortes e materiais](../../../Assets/Art/Converted/ExperimentalVillage/Motion/)

## Implementação

Um `LateUpdate` por vista ativa mantém o relógio visual e amostra os movimentos a **30 Hz**, com faixa configurável de 12 a 60. As referências e poses-base são armazenadas uma vez. Rotores, órbitas e deslocamentos compartilham o mesmo controlador. [GalleryMotion.cs](../../../Assets/Scripts/Gallery/GalleryMotion.cs)

Um material por família reutiliza o mesmo shader. Ele amostra o sprite aprovado e ajusta localmente o deslocamento em pixels inteiros ou a intensidade. O F1 mantém a cor ambiente e as máscaras das fases. O Parque reutiliza as luminárias fixas dos acessos. Os cavalos usam grupos de ordenação sob a cobertura, alternando a oclusão em relação ao mastro. [Prefabs e materiais F2](../../../Assets/Art/Converted/ExperimentalVillage/Motion/) · [Shader](../../../Assets/Scripts/Gallery/GalleryMotionSprite.shader) · [Ordenação de grupos na Unity](https://docs.unity3d.com/Manual/class-SortingGroup.html)

## Evidências do F2 inicial

Os GIFs são trechos renderizados com o controlador real, com duração de 6 s a 12 FPS. O clipe da Vila acelera a passagem do entardecer para a noite para mostrar a integração. O ponto de repetição do GIF reinicia o trecho. Os ciclos mecânicos completos foram conferidos separadamente.

- Vila com transição de luz (acervo local) · Moinho e Parque (acervo local) · Detalhe do Parque à noite (acervo local).
- Fontes, corrente, lago e folhagem (acervo local) · Chamas, fumaça e tecidos (acervo local).
- Vila em escala de jogo à tarde (acervo local), à noite (acervo local) e em escala nativa (acervo local).
- Vistas individuais a 96 e 32 px/u na pasta [provas](provas/).

A Unity **6000.3.25f1** conferiu os pivôs fixos, os ganchos, a troca de profundidade dos cavalos, o encosto das hastes e as três máscaras móveis nas quatro fases. A roda foi amostrada em 95 poses. O Editor renderizou cada efeito com iluminação fixa e conferiu que repetir o mesmo instante reproduz a imagem. `KingdomValidation.Run` passou **790 verificações**. [Resultados do Editor](provas/validacao-editor.txt)

### Windows Player na Radeon Vega 8

O mesmo ensaio do F1 rodou em Direct3D 12, com câmera renderizada explicitamente numa textura de **1600 × 900**, janela de 1360 × 768, VSync desligado e limite de 120 FPS. A vista integrada manteve todas as animações ligadas. O ensaio usou ciclo de **12 s** para atravessar as transições. O prefab mantém **600 s**. [Medição anterior do F1](../pacote-f1/provas/validacao-player.txt)

| Cenário | Quadro mediana / p95 | CPU principal mediana / p95 | Amostras |
| --- | ---: | ---: | ---: |
| Tarde | 8,33 / 8,73 ms | 0,96 / 1,59 ms | 473 |
| Noite | 8,33 / 8,73 ms | 1,07 / 1,64 ms | 474 |
| Ciclo acelerado | 8,33 / 8,74 ms | 1,08 / 2,10 ms | 1.469 |

O tempo de quadro ficou próximo do limitador. Na execução equivalente do F1, a mediana do quadro foi 8,33 ms e o p95 foi 8,73 ms. O ensaio compara duas composições de galeria e mede o quadro completo. Os timestamps isolados da GPU ficaram indisponíveis. A avaliação do mapa jogável e de sessões prolongadas permanece aberta. [Relatório do Player](provas/validacao-player.txt)

O Player aceitou as teclas **1–4**, retomou o ciclo em **0** e confirmou pausa e retomada real da roda em **Espaço** pelo Input System. O Canvas de prova manteve **RGB 46, 175, 149** nos quatro períodos. Amanhecer (acervo local) · — · Entardecer (acervo local) · —

## Limites

A corrente é visual. O vento e a fumaça usam a composição estática da galeria. A integração no mapa jogável e a política de congelamento durante a resposta experimental são etapas separadas. O F2 mantém a jogabilidade, o relógio econômico e a telemetria fora da sua área de atuação.
