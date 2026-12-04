# Pacote D — Proveniência da arte

As pranchas foram produzidas com ImageGen para o catálogo experimental. O [chalé de madeira](../../../Assets/Art/Converted/ExperimentalVillage/Residential/Sprites/Rustica_Base.png) e o [Castelo](../../../Assets/Art/Converted/Buildings/Castle.png) orientaram a paleta, os materiais e o acabamento. Nas revisões de perspectiva, os gabaritos definiram os eixos e a prancha de conceito serviu de referência visual.

Os PNGs selecionados, os conceitos usados nas revisões e os respectivos gabaritos estão em [fontes](fontes/). O processamento recortou a arte, limpou a franja alfa e fez redução proporcional por vizinho mais próximo. Os vidros das luminárias forneceram as máscaras pelo recorte dos pixels frios dentro das esquadrias e pela aplicação de cor quente. Jatos, tecidos e chama vieram de peças pintadas separadamente.

A revisão reutiliza os sprites e prefabs aprovados do Castelo e das casas, o aldeão original, a grama de `Village`, o Tile de pedra do Pacote B e os materiais da galeria. Os adereços novos têm suas próprias imagens. O reaproveitamento de obras e caminhos está restrito à montagem de revisão.

## Prompts de conceito e produção

As pranchas de famílias usam o cabeçalho comum abaixo seguido da descrição específica. A chama tem um prompt próprio.

> Create an extraction-ready transparent PNG sprite sheet of individual medieval fantasy village pixel-art props. Use very clear, evenly spaced layout, exact slots defined below; centers at the middle of equal-sized cells, generous transparent gutters, each item completely separate, no inter-slot overlaps. Render each item as a single complete isolated silhouette, no labels, numbers, captions, dividers, icons outside listed items, ground tiles, extended cast shadows, background decorations or scenery. A bottom plinth, basin or planter is part of the object. Artwork language of input 1 (the approved game cottage palette, granularity, and craftsmanship) and input 2 (the approved limestone castle materials). Restrained earth tones, worn oak, medieval limestone, slate and bronze, pixel clusters, beautiful silhouettes, light from screen top left also on all alternate views. Exact 2:1 village projection on true horizontal structural edges: +U descends one pixel per two to the right; +V ascends one pixel per two to the right. Vertical uprights remain vertical. Square-ish tops are true 2:1 diamonds, with both faces visible, exact parallel rims. Shape variations should be architecturally meaningful, readable at small pixel-art size, humble hand-built village aesthetic and proportions, no thick cartoon outlines. PNG alpha transparency around each separate component.

### Bancos

[Prancha](fontes/bancos-conceito.png)

> Exactly 6 items in 3 columns × 2 rows. Each column is the same bench design redrawn for both logical axes. Upper row: principal length from upper left to lower right, U slope +0.5. Lower row: principal length from lower left to upper right, V slope -0.5, redraw the lighting and visible faces, no mirror. Left column slatted oak backrest and timber feet; middle column low solid stone bench with carved feet and no back; right column ornate iron curls and oak seat with backs. Each item has intact legs and clean contact points. Color and shape clearly distinguish all three.

### Postes de luz

[Prancha](fontes/postes-imagegen.png)

> Exactly 3 items in a single row, centered at 1/6, 1/2, 5/6 width. Left, an iron lantern post with straight tapered stalk, square iron lantern with four panes, low stone square foot. Middle, hewn wooden post with curved wrought iron bracket, hanging hexagonal lantern slightly offset, iron straps, foot. Right, higher carved limestone pedestal with ribbed round lantern and copper cap, compact circular stone foot. All dark blue TEAL glass panes strongly distinguished from dark iron or oak frames, panes unlit, no halo, no warm areas in panes. Draw large enough panes to select the glass, show all inside material within mullions. Each grounded, full lamps without casting light.

### Poços

[Prancha](fontes/pocos-imagegen.png)

> Exactly 2 individual wells in one row, centered. Left classic round pale limestone well, carved rim, open into deep dark interior, two wood posts and peaked shingle canopy with bucket and crank. Right square compact limestone well with a smaller angular timber frame and iron winding handle, without roof, visible bucket on hook and rope. Square well rim four edges true 2:1 and clear stone contact. Do not add ground or stray objects besides directly attached hardware.

### Fontes

[Prancha](fontes/fontes-imagegen.png)

> Exact grid of 2 columns × 2 rows for a modular fountain sheet. Top left a low round pale limestone fountain with rounded full basin, inner water is dark deep still teal turquoise, high central dry carved column and broad visible spout. Top right a broad octagonal medieval limestone fountain with a sculpted short central pedestal and contrasting rim, still deep teal basin water. Each fountain complete without any spray or moving water on the base. Bottom left and bottom right ONLY separate blue-white spray sprites with alpha transparency and tiny sparse droplets, neither ground nor container nor pools. Left spray narrow cascade forming a bell with short drips for round fountain, right spray two gentle arcs from center for octagonal fountain. Both distinct and modular, zero colored glow. Pseudo-isometric tops for both basin rims, all separate.

### Placas

[Prancha](fontes/placas-conceito.png)

> Exactly 6 items in 3 columns × 2 rows. Each column same sign redrawn for both logical orientations, top row sign plane length U descending to right, bottom row sign plane length V ascending to right. Left carved arrowboard attached to single oak post, no letters. Middle tavern-style hanging clover-shaped illustrated timber sign on iron bracket, no letters. Right two-legged low noticeboard, small canopy, a parchment without text. Standalone placements with visible post feet. Crisp directional wooden edges. Avoid giant sign sizes, prioritize simple silhouette and hardware.

### Estátuas

[Prancha](fontes/estatuas-imagegen.png)

> Exactly 3 assets in one row. Left limestone statue of a seated stylized heraldic lion on a squared plinth. Middle small stylized robed chronicler holding a stone book on a tall square plinth, no real person. Right abstract bronze armillary sphere on a short square masonry plinth, no scientific diagrams. All plinths show true 2:1 horizontal edges, each single art asset, use dark cloth-like stone shadows but strong warm masonry highlights. Village-scale, vary overall silhouette and role.

### Caixas e barris

[Prancha](fontes/cargas-imagegen.png)

> Exactly four individual items, 2 columns × 2 rows. Top left a square planked oak transport crate with iron corners. Top right an elongated half-height slatted wood fruit crate closed with straw-colored fabric liner only inset inside. Bottom left one classic dark oak standing barrel, two iron hoops. Bottom right one smaller squat pale wood barrel with heavy metal spigot and darkest hoops. No stacks. Precisely 2:1 top and horizontal board edges on two-axis crates, ellipse appropriately foreshortened for barrel lids. Slightly worn useful village transport props.

### Bandeiras e estandartes

[Prancha](fontes/estandartes-imagegen.png)

> Exactly eight separated art pieces in 4 equal columns × 2 rows. Top row, four empty full hardware sets: simple wooden grounded pole with short cap; tall iron flagpole with finial; upright stone-foot ashwood T-crossbar; wall-style descending brass hook on its own grounded carved post. Bottom row, corresponding four detached fabric-only pieces: side-attached short crimson triangular pennant; fly-out dark royal blue swallowtail flag; hanging wine-red heraldic rectangular banner with simple pale stitched diamond; dark teal hanging taper banner with gold trim. Cloth has no poles or bars baked in. Every flag colored rich muted jewel tones, pixel-style highlights from upper left, natural slight fold, readable at 20 pixel dimensions. Cloth must be able to be independently positioned at the matching pole. Leave the top quarter of each pole body visibly clear for anchor attachment.

### Gazebos

[Prancha](fontes/gazebos-imagegen.png)

> Exactly two standalone assets in one row. Left: open octagonal pale stone pavilion with low slate hip roof, thin carved limestone columns, visible floor inside, no opaque walls. Right: square timber shelter with chamfered oak columns and rustic terracotta gabled roof with small ridge finial, dais edges exact along the 2:1 axes, sparse border. Clear view through entrance and sides, floor connected to architecture, no benches, furniture or vegetation baked in. Fit in modest 3x3 village lots, front columns readable.

### Lagos ornamentais

[Prancha](fontes/lagos-imagegen.png)

> Exactly two assets in one row. Left: constructed diamond-shaped small ornamental pool with a square 2:1-plan cut low pale stone curb and a subtly reflective teal surface. Right: rounded asymmetric small pool in an octagonal dark worn riverstone border, a handful of single isolated lily pads floating ON the water only. Flat surface, no cascades, no extending terrain, trees, grasses or unrelated objects, fully independent. Align straight rim portions with the 2:1 axes. Quiet dark-blue highlights, both open water textures clear at small scale.

### Mesas ao ar livre

[Prancha](fontes/mesas-conceito.png)

> Exactly four separate assets, two columns × two rows, standalone tabletop and legs. Left long solid two-legged farmhouse table in oak with braces, rectangular; right compact limestone table with small apron and clipped octagonal top, sturdy masonry legs. Top row U major horizontal edge down toward right; bottom row same designs redrawn V ascending toward right, exact 2-to-1 slope. Right tabletop octagonal but give two longer visible parallel sides distinguishing rotation. No chairs, food, dishes or exterior objects. Top-down enough to see tabletops; structural edges and foot placement exact and clear.

### Floreiras

[Prancha](fontes/floreiras-imagegen.png)

> Exactly 3 individual items in one row. Left dark oak elongated low raised square garden planter with brass straps and a few tiny red blossoms in the container. Middle round ochre ceramic bowl with small pale blue flowers and rich texture. Right hexagonal limestone planter with carved bead rim and small pink flowers. Plant material limited to container, silhouette emphasizes planter; no plants outside. All tops visibly in 2:1 plan perspective, no long ground shadow. Strict individual silhouettes and top-left highlight.

### Arcos decorativos

[Prancha](fontes/arcos-imagegen.png)

> Exactly four pieces, 2 columns × 2 rows. Left clean tall limestone round arch with shallow lintel cap, two thin squared stone feet. Right oak pergola arch, carved square wooden pillars with subtle iron banding, empty slatted top, no plants. Top row passage structure runs U from upper left toward lower right, bottom row same designs drawn V from lower left toward upper right. Foot-to-foot spacing runs exactly 2 pixels per one vertical along chosen axis. Leave open alpha in each archway. Two grounded separate supports, roof or top crossbeam follows foot orientation.

### Componente de tocha

[Prancha](fontes/chama-imagegen.png)

> One isolated small flame sprite only. Tight upright amber and honey-orange medieval torch flame left-lit with deliberate chunky pixel art, slight curving asymmetry, richer orange edge and modest warm pale core, transparent background. No smoke trail, shadows, spark shower, support or glow circle. Intended at roughly 7x12 native game pixels, internally legible. Match the supplied cottage palette.

### Lanternas e tochas

[Prancha](fontes/lanternas-imagegen.png)

> Exactly 3 unrelated individual small props in one row. Left a freestanding short heavy square lantern on a stone foot, dark blue glass inset with dark iron mullions. Middle distinctive medieval hanging brass lantern on a compact planted shear-hook, again blue teal unlit glass. Right a wooden planted torch with metal wrap and visible dry desaturated wick, unlit, above exposed low stone support. All complete and grounded, tiny architectural details. No orange colored panes. All three leave space in own grid cell. The lanterns will be color masked using only glass pixels later. The torch base should have a recognizable dark wick head so an independent small flame can sit immediately above without covering handle.

## Revisões guiadas pela projeção

### Bancos

Gabarito (acervo local) · [Prancha selecionada](fontes/bancos-imagegen.png)

> Paint a transparent 3-columns by 2-rows medieval village bench spritesheet. Image 1 is the GEOMETRY guide: keep the exact corners of the SIX bench seats, exact paired 2:1 orthogonal flat directions, both front long edges conform to ruler straight 2 right 1 down on upper row, 2 right 1 up on lower row, follow the seat angle literally. Correct the guide by connecting feet flush underneath both ends of top deck. Do not reuse its colors/simplistic drawing. Image 2 is approved design concept ONLY: repaint the individual oak plank, heavy stone slab, and wrought iron carved oak bench shapes and all detailed materials; do not reuse its insufficiently steep projection. Same column motifs/slatted backrest, no backrest on stone, lively wrought iron backs. Top-left screen lighting in both rows. Clean exact opaque edges, located mid-cells, generous transparent gutters. Authentic pixel art game assets, no ground, text, shadow, dividers or extra items. Do not show the benches frontally, shorten the height of the wood back if needed. Keep the span slope strictly as image 1, between the two matching lowest foot joints as well.

### Placas

Gabarito (acervo local) · [Prancha selecionada](fontes/placas-imagegen.png)

> Make a single refined transparent medieval sprite atlas repaint. Image 1 is exact rough orthographic 2:1 geometry, follow its 26.565 degree diagonal for the long floor-plane edges, faces and distances between matching supports down to their foot contacts. The approved style/detailed artwork concepts are in image 2, whose flatter projection is intentionally replaced. Do not horizontally stretch or reuse image 2's geometry; freshly paint each piece on the geometry of image 1. Keep transparent clear gutters, full separated individual assets, no shadows, ground grids, names or layout markings. Perspective and cells must match Image 1. 3 × 2 equal slots, oak arrow left, bracket with a hanging clover or shield plaque center, small two-foot wood framed public notice board with pale blank parchment right. Use the exact image 1 plane angles, top row +0.5, bottom row −0.5, and add masonry footings. The plaque can have a decorative motif but no real text. Strong pixel silhouettes, old dark iron, oak and linen. Image 2 is the design reference only.

### Mesas ao ar livre

Gabarito (acervo local) · [Prancha selecionada](fontes/mesas-imagegen.png)

> Make a single refined transparent medieval sprite atlas repaint. Image 1 is exact rough orthographic 2:1 geometry, follow its 26.565 degree diagonal for the long floor-plane edges, faces and distances between matching supports down to their foot contacts. The approved style/detailed artwork concepts are in image 2, whose flatter projection is intentionally replaced. Do not horizontally stretch or reuse image 2's geometry; freshly paint each piece on the geometry of image 1. Keep transparent clear gutters, full separated individual assets, no shadows, ground grids, names or layout markings. Perspective and cells must match Image 1. 2 × 2 equal slots, oak trestle table left, clipped limestone table with carved apron right. Exact image 1 directional face and tabletop edges (top row +0.5, bottom row −0.5), maintain supports coupled to the top. Upper-left lighting on both rows. Shape/material details and oak/limestone identities from image 2.

### Gazebo de madeira

Gabarito (acervo local) · [Arte selecionada](fontes/gazebo-madeira-imagegen.png)

> Render a single transparent sprite of the wooden roofed gazebo shown on the RIGHT of visual reference 2. Use the drawing in reference 1 as the exact geometric plan and silhouette, particularly its floor (a full projected 2:1 diamond at rest with all feet on corners and +0.5 or −0.5 edge slopes). Keep the same square floor tile and the same join between feet and floor, not the flat/slightly frontal projection of reference 2. Render in the weathered oak posts, stone footings, worn terracotta roof, fine joinery, and small peak ornament of the right wooden gazebo from reference 2. Open clear transparent gaps on both visible sides, architectural wood, stone and clean planks. Game scale implied 75x75 pixels, top-left light and visible material pixel clusters. One isolated item, do not include the stone gazebo, background shadows, vegetation, ground, text or extra props.
