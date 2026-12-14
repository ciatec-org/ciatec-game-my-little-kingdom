# Pacote E — Proveniência da arte

As pranchas foram produzidas com ImageGen a partir do [chalé de madeira](../../../Assets/Art/Converted/ExperimentalVillage/Residential/Sprites/Rustica_Base.png) e do [Castelo](../../../Assets/Art/Converted/Buildings/Castle.png), que orientaram escala, paleta e acabamento. A [Casa de jardim](../../../Assets/Art/Converted/ExperimentalVillage/Residential/Sprites/Jardim_Base.png) e um gabarito geométrico orientaram as sebes. Os PNGs de origem e o gabarito estão em [fontes](fontes/).

O processamento recortou cada objeto, removeu a franja de transparência e reduziu a imagem proporcionalmente por vizinho mais próximo. Frutos e o miolo de encaixe vieram de objetos artísticos separados nas pranchas. As três frutas são associadas às copas no prefab por pontos pintados de folhagem escolhidos na revisão. Os contornos de grade e copa são guias de inspeção da galeria.

As composições usam a grama, a terra e a água originais, caminhos e módulos do Pacote B, Castelo e Ponte do Pacote A, casas do Pacote C, poste do Pacote D e o aldeão original. A procedência conhecida do terreno e do aldeão consta em [ThirdPartyAssets.md](../../ThirdPartyAssets.md).

## Abertura comum dos prompts

> Paint an extraction-ready transparent sprite sheet for a medieval pixel-art village landscape. Follow the exact arrangement and cells asked below: each sprite centered in its equal-sized cell, with generous transparent gutters and nothing crossing a cell boundary; keep all roots, canopy and petals wholly visible. One object silhouette per cell except natural clumps defined below. No background, shadow outside the silhouette, text, layout markers, scenery, templates or grass ground pads. Natural medieval-fantasy flora and landscape elements with crisp opaque shapes, controlled palette of bark browns and sage/olive/mid green, slight warm beige highlights, clear clusters, shaded lower right, light from screen top left. Match the quality and scale sense of reference 1's approved wooden chalet and reference 2's castle. Actual sprite at implied native 32 pixels per world unit. Place all ground contacts on the game's 2:1 isometric projection (U +16,+8, V +16,-8 in screen pixels); let organic leaf shapes and natural rock faces be natural. Tiny species silhouettes remain distinct at pixel scale.

## Descrições por prancha

### Árvores comuns

[Prancha de origem](fontes/arvores-imagegen.png)

> Exactly FIVE trees in a 3 columns × 2 rows atlas, last bottom-right cell empty. First row: 1 broad mature oak, irregular vernacular canopy and knotted root flares; 2 vertical tapering cypress with small broken silhouette; 3 pale birch with an airy upright canopy and white split trunk. Second row: 4 spreading drooping green willow with two asymmetrical skirts and exposed low trunk; 5 tall broad-tier spruce with clean separate conifer layers and short visible trunk; 6 no sprite. Keep full canopies and genuinely varied root/stem/leaf structures. Oak heavy but less large than Castle scale, birch narrow, conifer darker natural hue.

### Árvores frutíferas

[Prancha de origem](fontes/frutiferas-imagegen.png)

> Exactly six items in a 3 columns × 2 rows atlas for detachable fruit. First row has three mature medium fruit trees with green foliage but absolutely NO fruit or flowers baked into the tree images: left green rounded gnarled apple tree, center compact pear tree with upright triangular branches, right thick forked plum whose lumpy crown is slightly lower and wider. Second row exact independent pieces on alpha: left a compact red apple with a tiny green top leaf at its stem, center a slightly golden-yellow pear with clearly tapered narrow neck and leafy stem, right a pair of violet oval plums with a shared leaf. The detached pieces will be placed independently onto the canopy. Tiny fruit silhouettes must be readable at 7-10 native pixels, bold colors with controlled highlights. No baskets, stakes, discs or cast shadows.

### Mudas

[Prancha de origem](fontes/mudas-imagegen.png)

> Exactly TWO very young saplings in 2 columns × 1 row, one per cell. Left a slender young sweet oak with three leaves groups, low fork and an uneven slender trunk. Right a little spruce seedling with low bushy silhouette and short exposed bare lower stem, distinguish from mature tree proportions. Roots emerge from ground alpha. No stakes, rocks, dirt islands, pots or external grass.

### Arbustos

[Prancha de origem](fontes/arbustos-imagegen.png)

> Exactly FOUR wild bushes in 2 columns × 2 rows. Top left rounded soft hawthorn with small irregular lobes, top right broad low spreading juniper with subtle cool tones and fine needle texture. Bottom left loose, upright little hazel with two or three branching stems; bottom right densely mounding bramble with scattered pale pink buds, no large flowers. Only bush silhouettes and natural twigs visible. Varied branch structures, heights and foliage masses.

### Canteiros

[Prancha de origem](fontes/canteiros-imagegen.png)

> Exactly FOUR low planted ground-level flowerbeds in 2 columns × 2 rows. Top left a square cottage bed with inset earth, short red poppies and patchy small naturally embedded stone edging in the 2:1 isometric ground plane. Top right a long narrow cultivated strip aligned U (down one per two right) with lavender spikes in short grouped rows, low exposed darker soil and edge of stones. Bottom left small oval bed of spreading white daisies and low leaves, contained low soil, no container. Bottom right a compact diamond-shaped wild garden bed with tiny mixed buttercups and thyme, natural mulch and a pair of low flush edging stones. No built planters, boxes or vases, these are directly planted in the land. Ground contact edges strictly 2:1 on square/rectangular beds.

### Flores silvestres

[Prancha de origem](fontes/flores-imagegen.png)

> Exactly FIVE small clusters of wildflowers, 3 columns × 2 rows, bottom right empty. Upper left crocuses with tall purple cup petals and slim leaves. Upper center tiny white chamomile daisies with yellow centers, few forked stems. Upper right sunny yellow buttercups with low rounded leaves. Lower left upright white yarrow, flat small branching heads over feathery foliage. Lower center small red field poppies, three unmistakable papery round blossoms and thready stems. No tall grass background, earth patch, vase, stones, cast shadows. Pick distinct silhouettes, clear roots and taper.

### Gramíneas altas

[Prancha de origem](fontes/gramineas-imagegen.png)

> Exactly FOUR species-shaped clumps of tall natural grass, 2 columns × 2 rows. Upper left long fescue leaves splaying low and wide with uneven tips. Upper right tall thin meadow grass with recognisable wheat-green seed spikes. Lower left dense arching roadside bunch with sweeping blades, dark green. Lower right low marsh sedge with broad angular blades growing upward and narrow pyramidal head on one stem. Color differences small and coherent with Village grass, main distinctions silhouette, stem count and shape. Nothing else on ground.

### Rochas naturais

[Prancha de origem](fontes/rochas-imagegen.png)

> Exactly FOUR different natural rocks in 2 columns × 2 rows. Top left low rounded gray limestone worn by water, top right upright broken slate with diagonal strata and sharp angular profile. Bottom left broad paired boulders united by a tiny dark seam, subdued warm gray; bottom right small angular moss-tinted granite chunk with clean geometric faceted faces where natural. No squared masonry or constructed walls. Small props with dark grounded underside, no artificial terrain strip or shadow. Top-left light.

### Cogumelos

[Prancha de origem](fontes/cogumelos-imagegen.png)

> Exactly THREE mushroom clumps in one row, 3 columns. Left paired small red woodland caps with muted cream freckles, one taller and one younger; center three honey ochre clustered chanterelles with frilled cap edges; right short broad oyster mushrooms in pale gray-buff overlapping shelves over a couple of slim stalks. Fairy-tale decorative natural forms, suitable at implies 15x16 game pixels, independent in alpha, no wood interwoven, no litter or turf.

### Vegetação aquática

[Prancha de origem](fontes/aquaticas-imagegen.png)

> Exactly FOUR separate aquatic shore sprites in 2 columns × 2 rows. Top left upright cattails with two brown cylindrical heads and bending leaves, cut sharply at water level with no painted water. Top right thin bankside reed fan with muted sage leaf color, tall angular reed tips and no water patch. Bottom left three low lake lily pads with one small unopened bloom; pads lying naturally parallel to the isometric 2:1 water plane, no water or ripple pixels around. Bottom right little yellow wild iris on the water's edge with upright blue-green blades, clear silhouette. No landscape, terrain, stones, container or assigned background. Separate root motion-friendly silhouettes.

### Troncos e tocos

[Prancha de origem](fontes/madeira-imagegen.png)

> Exactly THREE naturally decaying wood pieces in 3 columns × 1 row. Left broad low oak stump with rings on the visible cut face, ragged bark and root flare; center horizontal fallen log whose long trunk axis follows U exactly, down one per two right, torn bark, growth ring visible at right near end, one tiny bare branch spur; right broken hollow hardwood snag, diagonally resting along V if there are long edges, with an irregular dark broken opening and a short splintered stump section naturally attached. No chainsaw, carts, fences, turf or scattered furniture. Medieval gameplay pixel art.

### Sebes modulares

[Prancha de origem](fontes/sebes-imagegen.png) · Gabarito dos eixos (acervo local)

> Repaint reference 1 as a terrain-free, transparent PNG atlas of modular medieval village hedges in polished handcrafted pixel art. Exact 4 columns by 2 rows, same geometric slots as guide, total seven isolated sprites with bottom-right cell deliberately empty. Top row U straight, V straight, rounded terminal U, rounded terminal V. Bottom row two elbow profiles following the guide axes, then one small matching round clipped hedge tuft for sealing joints. A precise two-cell straight span follows +16,+8 or +16,-8 screen pixels per cell, and the short arms follow those same axes. Save complete transparent spacing and follow guide profile and equal height very closely. Shape of foliage full at endpoints, so leaf texture can overlay between modules without open gaps. All leaf density, palette, surface lighting and height uniform across pieces. Densely clipped European boxwood in olive and sage, clear small leaf clusters, warm upper-left lighting, no trunk, pot, soil island, cast shadow, roots sticking out, signs or text. Retain a naturally uneven textured foliage silhouette above each meaningful ground center line. Reference 2 is the approved game house style and natural color language.

## Superfície contínua da área de revisão

[Textura de origem](fontes/agua-superficie-imagegen.png) · [Tile de revisão](../../../Assets/Art/Converted/ExperimentalVillage/Landscape/Terrain/AguaContinua.asset)

A textura contínua usa a paleta de `Ground_104`. O recorte aplica o alfa do losango de origem ao campo de água criado no ImageGen. O novo tile tem 32 × 16 px e a mesma célula no mundo. A referência de diagnóstico foi o recorte da captura da Unity que mostrou as linhas escuras repetidas no interior do corpo d’água.

> Create a single seamless interior calm-water game texture swatch from reference 1's turquoise top surface. It is a raw planar color sample to be clipped by the original tile silhouette after generation. The palette is exact muted light turquoise #73BED3, with at most two very short subdued low-contrast one-pixel turquoise ripple flecks confined to the MIDDLE 25 percent of the swatch. Flat unpatterned outer 75 percent painted same exact turquoise as the center water base. The outer corners and all four edges must have that same fill. Use a large rectangular opaque square canvas of just this water surface, no perspective tile shape and no border whatsoever. Do not add dark edges, painterly gradients, vegetation, foam, borders, shadow, boats, rocks or scenario. Reference 2 diagnoses the problem to eliminate: dark baked outlines must never appear at the seams between water cells. Pure isolated material PPU swatch in pixel-art flat color.
