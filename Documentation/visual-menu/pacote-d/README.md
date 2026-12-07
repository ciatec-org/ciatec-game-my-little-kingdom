# Pacote D — Adereços decorativos

O catálogo experimental reúne **38 modelos em 14 famílias**, com **10 orientações adicionais** pintadas para o outro eixo da grade. Cada variante tem sprite e prefab independentes. Os adereços estão reunidos numa área própria da galeria, junto de referências do Castelo, das casas e dos aldeões.

[Catálogo e vistas individuais](catalogo.md) · [Sprites](../../../Assets/Art/Converted/ExperimentalVillage/Decorations/Sprites/) · [Prefabs](../../../Assets/Art/Converted/ExperimentalVillage/Decorations/Prefabs/) · [Proveniência e prompts](prompts.md)

## Ocupação e encaixe

A arte usa a projeção de `Village` a **32 PPU**, U = (+16, +8) px e V = (+16, −8) px. A convenção usa Y crescente para baixo no PNG. O pivô representa o ponto no chão usado para posicionar e ordenar a peça. O catálogo informa a reserva sugerida de terreno em U × V. Beirais, placas suspensas, tecidos e braços de lanterna podem ultrapassar a reserva em altura ou na silhueta. Confira visadas e pontos de passagem ao montar a futura Vila.

Bancos e arcos ocupam 2 × 1 ou 1 × 2 conforme o eixo. As orientações de bancos, arcos, mesas e placas vêm de desenhos próprios. As placas usam a mesma reserva de 1 × 1 nos dois eixos. Os arcos têm vão visível entre apoios, e o acesso depende de uma futura verificação de largura e passagem. Aldeões e os Tiles de pedra usados nas ruas mantêm a escala original. O traçado das ruas e dos lotes mostrado aqui serve à revisão dos sprites.

## Luz e componentes

Os três postes e as três peças da família de lanternas e tochas têm `Origem da Luz` e `Âncora de iluminação no chão`. Na galeria, o traço âmbar marca a origem e o ciano marca o ponto projetado no chão. Os cinco vidros iluminados têm máscara independente com tela, pivô, escala e posição idênticos aos da base. A tocha usa uma chama independente ancorada no pavio. As vistas de noite e amanhecer habilitam essas camadas e usam tonalizações estáticas distintas.

Cada fonte tem uma camada de água móvel sobre uma bacia com água parada. Cada bandeira ou estandarte combina um suporte e um tecido, ligados por um ponto de encaixe no prefab. As peças já podem ser selecionadas e substituídas de forma independente no Inspector. A iluminação funcional, o alcance, a intensidade e as animações definitivas ficam para o Pacote F, incluindo a iluminação pendente do Parque de Diversões.

## Galeria

Abra [VillageAssetGallery.unity](../../../Assets/Scenes/VillageAssetGallery.unity) na Unity **6000.3.25f1**. Na Hierarchy, expanda **Pacote D - Aderecos**. Desabilite a câmera **Vista Dia** do Pacote A e habilite uma câmera do Pacote D por vez. As famílias ficam lado a lado no catálogo. Use uma Game View de aproximadamente 3:2 nas famílias e na rua. As câmeras de luz mostram dia com âncoras, amanhecer e noite. A câmera de componentes mostra água, tecido, máscaras e chama separados.

- Catálogo em escala nativa (acervo local) · Componentes separados (acervo local)
- Rua de dia (acervo local) · Rua ao amanhecer (acervo local) · Rua à noite (acervo local)
- Luz de dia e âncoras (acervo local) · Luz ao amanhecer (acervo local) · Luz à noite (acervo local)

## Validação executada

A Unity 6000.3.25f1 reabriu a cena e gerou **70 capturas reais**, com Direct3D 12, a **32 px por unidade** na vista nativa e **96 px por unidade** nas vistas à escala da Vila em 900 px de altura. A conferência verificou 48 prefabs, seis origens de luz, cinco máscaras de vidro, sete componentes, as referências da cena e os pivôs. A inspeção visual cobriu as famílias, o posicionamento na grade, a oclusão entre adereços e casas e as combinações com os caminhos de pedra já existentes. Nas dez medidas representativas de apoios e arestas, a diferença vertical em relação a 2:1 ficou entre 0 e 1 px.

[Prancha de projeção e medidas](provas/projecao.md) · [Saída da validação](provas/validacao.txt)

`KingdomValidation.Run` passou **790 verificações** na cópia isolada. O Git manteve o índice vazio e `git diff --check` passou.

A galeria documenta arte estática e ocupações de referência. As folgas em movimento, a escolha dos lotes definitivos e a resposta de iluminação sobre o chão ficam para a integração com o mapa jogável.
