# Meu Pequeno Reino — Registro Técnico Consolidado do Redesign Modular de Aldeões e Recomposição Espacial da Oficina

- **Data:** 2026-12-17
- **Repositório:** `ciatec-org/ciatec-game-my-little-kingdom`
- **Branch:** `feature/villager-asset-redesign` (derivada do checkpoint `f4d0b86feb578a115541c17803781acd8933735d` de `feature/trial-ui-redesign`; `origin/develop` em `8c31c3e8a0223aae08f6bc2f5f29b79e39ecb0e3`)
- **Engine:** Unity `6000.3.25f1`, URP `17.3.0`, Input System `1.20.0` (exclusivamente)
- **Status:** Aprovado visualmente por Gabriel; consolidado como checkpoint experimental remoto sem abertura de PR (aguardando merge da PR #593 e revisão científica/pedagógica formal).

---

## 1. Decisões artísticas aprovadas e isolamento de escopo

- **Protótipo Facial A (referência definitiva desta etapa experimental):** olhos simples (`2×2 px` com 1 pixel sutil de íris natural, sem ampliar os olhos) e nariz sutil (`1–2 px` em sombra de pele), **sem boca, sem sobrancelhas e sem animação facial expressiva**.
- **Objetivo metodológico:** reduzir pistas expressivas e atencionais evitáveis durante a tarefa cognitiva de rotação mental sem reivindicar "neutralidade científica" ou validação empírica prévia (decisão experimental sujeita a revisão científica formal).
- **Escopo estrito na oficina e tutorial:** os novos aldeões modulares aplicam-se exclusivamente à oficina de trials (`Assets/Prefabs/UI/Trial.prefab`), ao tutorial de rotação mental (`TutorialRotation.prefab`, `TutorialReflection.prefab`) e à introdução contínua in-engine da oficina.
- **Residentes da vila preservados integralmente:** nenhum asset, sprite (`Villager_0..3.png`), escala, movimento, distribuição ou lógica de população da vila (`Village.unity`, `VillagePrototype`, `VillageWalker`, menu principal) foi alterado. Os protótipos isométricos avaliados na etapa de revisão de design foram arquivados fora da árvore de produção.

---

## 2. Arquitetura modular orientada a dados (`48×64 px`)

A implementação estende diretamente `VillagerAppearance`, `CharacterPortrait` e `TrialVillagerQueueView`, preservando compatibilidade com testes sintéticos legados e sem criar sistemas paralelos:

- **Shader de remapeamento de paleta:** `Assets/Shaders/VillagerPaletteSwap.shader` (`UI/VillagerPaletteSwap`) remapeia 4 bandas de luminância (contorno, sombra, meio-tom, brilho) nos canais primário (`G < 0.5`) e auxiliar (`G >= 0.5`), multiplicando por `IN.color` (`Image.color`) para suportar escurecimento de profundidade na fila e fade-out na saída com zero mutação de material por frame.
- **Catálogo (`ScriptableObject`):** `Assets/Scripts/Characters/VillagerCatalog.cs` + `Assets/Data/VillagerCatalog.asset` + `Assets/Art/Converted/Characters/Modular/VillagerPaletteSwapMat.mat`:
  - `bodyFrames`: 4 frames sincronizados de caminhada (`BodyBase_4Frames.png`).
  - `skinPalettes`: 6 tons naturais de pele (claros, intermediários e escuros).
  - `faceVariants`: 3 variações sutis do Protótipo A (`FaceOverlay_3Variants.png`).
  - `eyePalettes`: 5 cores naturais de olhos (castanho escuro, azul, verde, avelã, grafite).
  - `hairStyles`: 9 opções — 8 penteados autorais (`short_wavy`, `long_straight`, `short_swept`, `curly_afro`, `short_fade`, `curly_bob`, `long_braids`, `short_parted`) + `bald` (`HairStyles_8.png`).
  - `hairPalettes`: 7 cores naturais de cabelo (preto, castanho escuro, castanho, loiro dourado, loiro areia, ruivo/acobreado, grisalho).
  - `garmentStyles`: 5 vestimentas medievais calmas × 4 frames sincronizados (`GarmentStyles_5x4.png`: túnica com cinto, vestido medieval, avental de trabalho, túnica com calças, vestido com colete).
  - `garmentPalettes`: 6 paletas medievais de baixo ruído visual + paletas auxiliares de couro (`leatherAccent`) e linho creme (`creamAccent`).
- **Pool de materiais com limite fixo:** `Assets/Scripts/Characters/VillagerLayerRenderer.cs` aloca exatamente **4 materiais** por personagem (Corpo → Rosto → Vestimenta → Cabelo), totalizando **16 materiais** (1 aldeão ativo + 3 slots de fila), reutilizados sem realocação por frame e destruídos em `OnDestroy()`.
- **Memória medida (Unity Profiler):** 4 folhas modulares `48×64` RGBA32 Uncompressed (`FilterMode.Point`, `32 PPU`, sem mipmaps) somam **`843,5 KB`** (`863.744 bytes`) em memória de textura, com `16` materiais em pool e `3` câmeras ativas.

---

## 3. Procedência dos assets artísticos

| Asset de produção | Origem artística autoral | Processamento técnico aplicado | Observação transparente de procedência |
| --- | --- | --- | --- |
| `Assets/Art/Converted/Characters/Modular/BodyBase_4Frames.png` (`192×64`) | Folhas pixel-art geradas por ferramenta artística de geração de imagens (`modular_character_layers_sheet`, `villager_frontal_walk_spritesheet`) | Recorte, alinhamento de pivô `(0.5, 0)`, remoção de fundo, quantização em 4 bandas (pele no canal primário, botas no canal auxiliar) | 100% derivado de folhas artísticas geradas |
| `Assets/Art/Converted/Characters/Modular/HairStyles_8.png` (`384×64`) | Folhas pixel-art geradas (`modular_character_layers_sheet`, `villager_diversity_spritesheet_v2`) | Extração de 8 silhuetas de cabelo, remoção de interior facial, limpeza de franjas JPEG/pixels isolados, codificação em 4 bandas | 100% derivado de folhas artísticas geradas |
| `Assets/Art/Converted/Characters/Modular/GarmentStyles_5x4.png` (`192×320`) | Folhas pixel-art geradas (`modular_character_layers_sheet`, `villager_diversity_spritesheet_v2`) | Extração de 5 vestimentas × 4 frames alinhados à caminhada, separação canal primário/auxiliar (avental/mangas/couro), limpeza de ruído de compressão | 100% derivado de folhas artísticas geradas |
| `Assets/Art/Converted/Characters/Modular/FaceOverlay_3Variants.png` (`144×64`) | Referência visual do Protótipo A aprovado (`villager_prototypes_sheet_v2`) | Sobreposição de 3 variantes sutis (olhos `2×2 px` com 1 px de íris no canal primário + nariz `1–2 px` no canal auxiliar de sombra de pele) | **Divulgação explícita:** os ~10 pixels de olhos e nariz por variante foram gravados via script pixel a pixel sobre a grade `48×64` para reproduzir exatamente a geometria do Protótipo A aprovado e separar os canais de cor de íris e sombra do nariz |
| `Assets/Art/Converted/UI/TrialUI/WorkshopInterior.png` (`640×360`) e `WorkshopDoorwayForeground.png` (`176×360`) | Arte aprovada da oficina de `feature/trial-ui-redesign` (`f4d0b86`) | Recomposição arquitetônica escalando porta (`78×141`) e janela (`64×110`) uniformemente em `0,72×` na parede esquerda, com costura de reboco e piso preservando a metade direita intacta e os GUIDs originais | Derivado integralmente da arte aprovada do repositório |

---

## 4. Recomposição espacial da oficina

A oficina foi recomposta para corresponder às proporções da Referência 1 (mockup do Protótipo A), mantendo intactos todos os elementos experimentais à direita (`MODELO`, `PEÇA`, botões `440×150`, indicadores circulares e botão do castelo):

| Métrica espacial (`1600×900`) | Alvo (Referência 1) | Medido no Unity | Situação |
| --- | ---: | ---: | --- |
| Aldeão ativo / arco interno da porta | `0,85–0,91` | `0,775` (`252 / 325 px`) | Harmonizado sem invasão da janela |
| Aldeão frontal da fila / arco interno | `0,72–0,76` | `0,675` (`219,2 / 325 px`) | Profundidade monotônica (`0,675 → 0,597 → 0,520`) |
| Altura da janela / aldeão ativo | `~1,00` | `1,091` (`275 / 252 px`) | Próximo de 1:1, cabeça abaixo do peitoril |
| Largura do balcão / aldeão ativo | `1,75–2,20` | `2,33` (`336 / 144 px`) | Oclusão natural na cintura |
| Folga balcão → botão vermelho `X` | `> 0 px` | `94,6 px` (`1080p`), `78,8 px` (`900p`), `63,0 px` (`720p`), `50,4 px` (`1024×768`) | Zero sobreposição nas 4 resoluções |
| Deslocamento de `StimuliRow` no balão de pensamento | `0,0000 px` | `0,0000 px` (delta escala `0,0000`) | Invariante |

- `WindowSkyMask` realinhada exatamente à abertura da janela `0,72×`: `anchorMin = (0.230, 0.485)`, `anchorMax = (0.290, 0.720)`.
- `WoodenCounterForeground` (`336×182`) renderizado na frente de `Habitante em primeiro plano` e `VillagerQueue`; handoff FIFO sem salto (`arrivalStartPosition == slots[0].restAnchoredPosition`, `arrivalStartScale == slots[0].restScale`).

---

## 5. Geração de aparências e auditoria de distribuição

`Assets/Scripts/Characters/VillagerAppearanceGenerator.cs` utiliza um stream `System.Random` isolado por sessão (sem tocar `UnityEngine.Random`) e **shuffled bags Fisher-Yates** cegas à condição experimental, ao `modelId`, à resposta esperada e ao progresso.

- **Combinações teóricas vs. visualmente distintas:**
  - Tuplas teóricas de parâmetros: `6 × 3 × 5 × 9 × 7 × 5 × 6 = 170.100`.
  - Combinações **visualmente distintas**: `6 × 3 × 5 × (8 × 7 + 1) × 5 × 6 = 153.900` (pois `bald` não exibe `hairColor`, reduzindo os estados visuais de cabelo de `63` para `57`).
- **Simulação em 50 sessões × 50 estímulos reais do contrato (`OriginalTrialContract.json`, `MATCH = 25`, `NON_MATCH = 25`, total `2.500` trials):**
  - `Skin (6)`: `[418, 412, 417, 421, 421, 411]` (esperado `416,7`)
  - `FaceVariant (3)`: `[834, 833, 833]` (esperado `833,3`)
  - `EyeColor (5)`: `[500, 500, 500, 500, 500]`
  - `HairStyle (9)`: `[280, 271, 283, 281, 275, 282, 277, 276, 275]` (`bald = 275 = 11,0%`)
  - `HairColor (7)`: `[355, 358, 355, 356, 359, 360, 357]`
  - `GarmentStyle (5)`: `[500, 500, 500, 500, 500]`
  - `GarmentColor (6)`: `[419, 413, 414, 420, 417, 417]`
  - Repetições adjacentes em `2.450` pares: `Exatas = 0`, `Skin = 0 (0,00%)`, `HairStyle = 0 (0,00%)`, `GarmentStyle = 0 (0,00%)`, `GarmentColor = 0 (0,00%)`.
  - Independência entre `MATCH` e `NON_MATCH` (`max |P(trait|MATCH) - P(trait|NON_MATCH)|`): Skin `2,00%`, Face `1,52%`, Eye `1,76%`, HairStyle `1,60%`, HairColor `3,52%`, GarmentStyle `2,08%`, GarmentColor `2,88%`.

---

## 6. Salvaguardas científicas e incertezas científicas

- **Preservado integralmente:** todos os 50 estímulos experimentais, `modelId`, geometrias, eixos/ângulos, espelhamentos, gabaritos, ordem, medição de RT (`Time.realtimeSinceStartupAsDouble`), pontuação, streak, regras de construção e contrato JSON de telemetria v1.0 (nenhum campo novo adicionado).
- **Estabilidade e congelamento:** erros, pausas voluntárias e interrupções técnicas preservam exatamente as identidades FIFO ativa e em espera; durante o período de estabilização pré-revelação (`0,15 s`) e todo o trial medido, personagens e ambiente permanecem congelados em pose estática (`frame 0`).
- **Incertezas científicas abertas (não validadas):**
  - O Protótipo Facial A é uma escolha de design experimental baseada em redução de saliências expressivas evitáveis — **não** há evidência empírica direta validando seu efeito sobre crianças autistas ou neurodivergentes nesta tarefa específica de rotação mental, nem se deve assumir homogeneidade entre participantes.
  - As *shuffled bags* cegas à condição são uma estratégia **provisória** de apresentação para evitar agrupamentos visuais, **não** contrabalanceamento experimental validado cientificamente.
  - A validação de RT em milissegundos, primeiro quadro visível e efeitos atencionais com participantes reais permanece em aberto.

---

## 7. Matriz consolidada de conflitos Agile (Issues, SGDD e ABD)

| Área / Requisito oficial | Issues GitHub / Tasks ABD | Seções SGDD | Classificação | Observação |
| --- | --- | --- | --- | --- |
| Catálogo de 50 estímulos, condições, RT, telemetria JSON v1.0, pontuação e streak | `#444` (fechada), `T-02.1.2`–`T-02.1.4`, `T-02.4.3`, `T-02.4.4` | §4.1, §4.2.1–§4.2.4, §11 | **Independente** | 100% preservado sem alteração de contrato. |
| Aparência modular dos aldeões (Protótipo A) e fila FIFO na oficina | `#465` (aberta), `T-03.1.2`, `T-05.1.6` | §7.2–§7.3, §9.3 | **Sobreposição parcial** | Substitui o retrato legado por catálogo modular `48×64` (Protótipo A) com fila FIFO contínua e congelamento antes da revelação; preserva a perspectiva frontal 2D na oficina. |
| Narração, falas dos habitantes e placa de diálogo sobre o desafio | `#465` (aberta), `#466` (aberta), `T-03.1.2`, `T-03.1.3` | §7.2, §9.2–§9.3 | **Conflito direto** | A apresentação experimental atual é não verbal (sem falas textuais, painel de diálogo nem voz sintética) para reduzir carga de leitura/distração; pendente de decisão formal de design/pesquisa. |
| Feedback visual de resposta e placa de recompensa | `#458` (aberta), `#461` (aberta), `T-02.4.2`, `T-02.4.5` | §4.2, §9.2–§9.3 | **Sobreposição parcial / Conflito direto** | Usa ícones não verbais calmos (`✓` verde e seta âmbar neutra) sem textos de feedback ou placa de streak; preserva `feedback_shown` na telemetria. |
| Tutorial em 5 passos com narração, texto curto, "pular" e `TrainingRotator` | `#547`–`#550` (abertas), `US-08.1` | §4.4, §9.2–§9.3 | **Conflito direto** | Substituído por introdução visual (4 cartões + Etapa 5 in-engine) e tutorial passivo/guiado com balão de rotação e comparação mental (sem rotação física manual). |
| Microtutoriais contextuais da vila e telas secundárias | `#551`, `#552` (abertas), `T-08.1.6`, `T-08.1.7` | §4.4, §5.2 | **Independente (fora de escopo)** | Reservados para etapas futuras do roadmap. |
| Representação de população e residentes da vila | `T-05.2.3`, PR #593 | §5.1, §7.3 | **Independente** | Residentes minimalistas da vila e conversão provisória de população (100 pts = 1 habitante) preservados intactos, sem acoplamento 1:1 com a fila da oficina. |

---

## 8. Validação executada e limitações remanescentes

- **Suítes automatizadas:** `KingdomValidation` (809/809 PASS), `TrialTelemetryChecks` Storage/Play (PASS), `VillageInteractionChecks` (PASS), `PlayModeFlowChecks` (PASS), NUnit `EditMode` (31/31 PASS), NUnit `PlayMode` gráfico (incluindo `ModularVillagerPlayModeTests`, `Pr593RegressionTests`, `FirstTrialSmokeTests` e `TrialRefinement2PlayModeTests`) e build standalone Windows x64 com smoke test limpo (`0` erros no `Player.log`).
- **Limitações remanescentes:**
  - Nenhuma revisão formal do `SGDD-1-Gabriel.md` foi feita nesta etapa (programada para o encerramento do roadmap experimental).
  - Validação humana em hardware alvo (Ryzen 3 3200G / Vega 8), verificação física de teclado no Player standalone e validação pedagógica/científica com participantes permanecem pendentes.
  - A revisão visual de acessibilidade/descoberta de edifícios concluídos na vila (sugestão não bloqueante da PR #593) permanece adiada.
