# Meu Pequeno Reino — Redesign Experimental de Estímulos de Rotação Mental (E1–E2)

- **Data:** 2026-12-19
- **Repositório:** `ciatec-org/ciatec-game-my-little-kingdom`
- **Branch:** `feature/stimulus-visual-redesign` (derivada do checkpoint consolidado `7121098988e0cca9149376696293b44fb925e914`)
- **Engine:** Unity `6000.3.25f1`, URP `17.3.0`, Input System `1.20.0` (exclusivamente)
- **Status:** **Protótipo experimental E1–E2 — não validado psicometricamente e não integrado ao catálogo jogável.**

> [!NOTE]
> **Nota de transparência sobre anexos:** Os dois relatórios científicos mencionados no enunciado (*Redesign of mental rotation stimuli* e *Heterogeneous and adaptive mental rotation stimuli*) não constavam anexados nem presentes no ambiente local durante esta execução. Os protótipos e verificações abaixo seguem estritamente os requisitos científicos, geométricos e artísticos especificados na solicitação, sem reivindicar propriedades empíricas não testadas.

---

## 1. Isolamento de escopo

- O catálogo jogável (`Assets/Data/Kingdom.asset`, 50 modelos em `Assets/Data/Models/*`, `Polycube.mat`, `TrialModel.cs`, `ModelPresentation.cs`, `TrialController.cs`, `TutorialController.cs`, `GameSession.cs`, `Telemetry/*`, `SGDD-1-Gabriel.md`, `ABD-1-Gabriel.md`) permanece **100% inalterado**.
- Todos os ativos experimentais estão isolados em `Assets/Experimental/StimulusRedesign/` e `Assets/Scripts/Experimental/StimulusRedesign/`.
- A rotação livre por arraste do mouse existe **exclusivamente** na cena isolada da galeria (`ExperimentalStimulusGallery.unity`) e nunca é ativada em trials medidos.

---

## 2. E1 — As cinco famílias geométricas (30 identidades originais)

Foram produzidas **6 identidades estruturais independentes por família** (**30 identidades no total**, todas com `isAppearanceVariantOnly = false`), com malhas persistentes separadas (`_Ref.asset` e `_Mir.asset`), prefabs persistentes (`Assets/Experimental/StimulusRedesign/Prefabs/*.prefab`) e metadados em `Assets/Experimental/StimulusRedesign/Data/*.asset` + manifesto completo em `Documentation/ExperimentalStimulusManifest.json`:

1. **Família A — Shepard–Metzler Simplificado (`A01`–`A06`):** cadeias ortogonais novas de 4 a 7 cubos (`A01_ChiralQuad4`, `A02_ShortHook5`, `A03_TwistStep5`, `A04_CraneArm6`, `A05_DoubleTurn6`, `A06_SpatialHook7`), preservando relações tridimensionais puras com menor complexidade visual.
2. **Família B — Policubos Compactos (`B01`–`B06`):** arranjos agrupados e compactos de 5 a 7 cubos com arestas chanfradas de bloco de brinquedo (`bevel = 0,085`), sem sobreposição estrutural com a Família A (`B01_BranchPeg5`, `B02_TerraceBlock6`, `B03_NestedPodium6`, `B04_CradleBlock6`, `B05_TwinTowers7`, `B06_CitadelStep7`).
3. **Família C — Volumes Esculturais Sólidos (`C01`–`C06`):** sólidos maciços com bordas amplamente arredondadas (soma de Minkowski caixa + esfera em malha suave, `cornerRadius = 0,18–0,22`) e geometria própria independente das Famílias A e B (`C01_CarvedRampCorner`, `C02_SculptedKeystone`, `C03_SteppedBastion`, `C04_TwistedCorbel`, `C05_ArchedPlinth`, `C06_CarvedSaddle`).
4. **Família D — Prismas Modulares (`D01`–`D06`):** composições abstratas de vigas retangulares, prismas triangulares, cunhas trapezoidais e prismas hexagonais/octogonais coerentes com a oficina medieval, sem semelhança funcional com ferramentas ou objetos reconhecíveis (`D01_TriBeamJunction`, `D02_HexaCantilever`, `D03_WedgeFrame`, `D04_OctaPillarElbow`, `D05_TrapezoidStep`, `D06_TriColumnCluster`).
5. **Família E — Volumes Geométricos Conectados (`E01`–`E06`):** combinações lúdicas e abstratas de esferas uniformes (`r = 0,40`) e conectores cilíndricos (`r = 0,21`), sem esferas diferenciadas por cor ou tamanho que criem atalhos locais (`E01_TriArmHub`, `E02_ChiralZigzag`, `E03_BranchTrunk`, `E04_HelixNodes`, `E05_OffsetTripod`, `E06_DoubleHubLink`).

### Acabamentos de material (`ExperimentalStimulus.shader`)
Quatro materiais persistentes em `Assets/Experimental/StimulusRedesign/Materials/`, com iluminação hemisférica determinística idêntica entre referência e candidato, **sem veios direcionais de madeira, sem marcas, sem códigos de cor e sem pistas de resposta**:
- `Mat_MatteSlateClay` (Argila Ardósia Fosca)
- `Mat_MatteWarmSandstone` (Pedra Calcária Fosca)
- `Mat_SmoothMapleToy` (Madeira Clara — Brinquedo, acetinado isotrópico)
- `Mat_WarmWalnutToy` (Madeira Nogueira Fosca)

---

## 3. Verificação matemática de quiralidade e unicidade rotacional

Implementada em `Assets/Scripts/Experimental/StimulusRedesign/StimulusChiralityValidator.cs` e verificada sobre a **malha final renderizada** (incluindo chanfros, arredondamentos e prismas):

1. **Verificação exata em grade cúbica (Famílias A e B, 12 formas):**
   - Testa todas as **24 rotações próprias do grupo octaédrico $O$** (`det = +1`), normalizando por translação e ordenação canônica.
   - Comprova conectividade 6-vizinhos, extensão genuína nos 3 eixos, quiralidade estrita (`canonical(S) != canonical(mirror(S))`), ausência de duplicatas rotacionais entre A e B, e registra a ordem de simetria própria (`A01_ChiralQuad4` tem `sym = 2`; todas as demais 11 têm `sym = 1`).
2. **Verificação exata de congruência na malha final (todas as 30 formas):**
   - Calcula o centroide ponderado pela área de superfície e o tensor de covariância 3×3 exato integrado analiticamente sobre todos os triângulos da malha final (`Ref` e `Mir`), obtendo autovalores $\lambda_1 \le \lambda_2 \le \lambda_3$ e autovetores via Jacobi (precisão $< 10^{-12}$).
   - **Teorema utilizado:** quando os três momentos principais são estritamente distintos (`minInertiaGapRatio = min((λ2−λ1)/λ3, (λ3−λ2)/λ3) > 0,02`), toda isometria própria $R \in SO(3)$ que leve $M \to M'$ deve mapear os eixos principais entre si, limitando o espaço de soluções a **exatamente 4 rotações próprias do grupo de Klein** (testadas junto a uma varredura adicional das 24 rotações cúbicas).
   - Distância de Hausdorff simétrica normalizada pelo `framingRadius` sobre 420 amostras quase-uniformes da superfície (`limiar de quiralidade >= 0,08`, `tolerância de congruência <= 0,015`). Formas com autovalores quase degenerados (`gap <= 0,02`) são sinalizadas automaticamente como `NeedsManualReviewDegenerateInertia` em vez de reivindicarem prova.
   - **Resultado:** **30/30 formas matematicamente comprovadas como quirais** (`ProvenGrid24AndMeshInertia` = 12; `ProvenMeshInertiaExact` = 18; `NeedsManualReview` = 0; `FailedAchiral` = 0), com `minInertiaGapRatio` entre `0,022` e `0,442`, `minMirrorHausdorffNormalized` entre `0,222` e `0,457`, e **0 duplicatas rotacionais** entre pares de formas.
3. **Pares `MATCH` e `NON_MATCH`:**
   - `MATCH` usa a mesma malha `referenceMesh` sob rotação rígida controlada (`Quaternion.AngleAxis`).
   - `NON_MATCH` usa `mirroredMesh`, construída por reflexão geométrica real $(x, y, z) \mapsto (-x, y, z)$ com inversão exata da orientação dos triângulos e normais externas, preservando contagem exata de vértices, triângulos, `framingRadius` e material.

---

## 4. E2 — Galeria interativa experimental

- **Cena isolada:** `Assets/Experimental/StimulusRedesign/Scenes/ExperimentalStimulusGallery.unity`
- Reaproveita uma instância vinculada de `Assets/Prefabs/UI/Trial.prefab` (sem alterá-lo), mantendo exatamente os painéis `MODELO` e `PEÇA`, a câmera ortográfica (`View = Euler(22, -34, 0)`, `orthographicSize = framingRadius / 0,91f`) e a ambientação da oficina real.
- **Controles interativos disponíveis:** seleção das 5 famílias (`1`–`5`), navegação entre as 6 identidades (`◀`/`▶`), seleção dos 4 acabamentos (`F`), alternância `MATCH` / `NON_MATCH` (`M`), eixo `X`/`Y`/`Z` (`A`), disparidade angular `0°–180°` (`↑`/`↓`), arraste livre independente sobre `MODELO` ou `PEÇA` (somente na galeria), `Resetar Poses` (`R`) e alternância para a **Visão Comparativa das 5 Famílias** (`Tab`, 10 peças simultâneas em 3 páginas sob câmera e iluminação idênticas).

---

## 5. Análise perceptual, limitações técnicas e recomendações para E3

- **Não assumir dificuldade a priori:** menos componentes ou determinada família (por exemplo, `A01` com 4 cubos vs. `E04` helicoidal) **não** garantem menor dificuldade cognitiva; a dificuldade depende de auto-oclusão, simetria própria (`A01` possui `sym = 2`, reduzindo a disparidade efetiva máxima), ângulo de visão e familiaridade individual, devendo ser calibrada empiricamente apenas em etapas futuras.
- **Possíveis ambiguidades e oclusões observadas:**
  - Na Família E (`E02_ChiralZigzag`, `E03_BranchTrunk`, `E05_OffsetTripod`), poses que alinham uma haste cilíndrica diretamente ao longo do eixo da câmera podem ocultar parcialmente uma esfera traseira; recomenda-se filtrar ângulos de apresentação em E3 para evitar alinhamento axial exato.
  - Na Família C (`C01`–`C06`), as intersecções entre blocos arredondados usam união geométrica direta (sem malha booleana retopologizada), o que mantém a malha leve e legível sem artefatos de sombreamento, mas pode ser refinado em E3 caso se deseje concordância contínua (fillet) nas junções internas.
  - Em `A01_ChiralQuad4`, a simetria rotacional própria $C_2$ (`sym = 2`) faz com que certas rotações de 180° sejam equivalentes à identidade — deve ser considerado explicitamente se a peça for selecionada para condições de grande disparidade angular.
- **Recomendações para E3:**
  1. Inspeção manual por Gabriel no executável Windows da galeria para selecionar 1–3 famílias prioritárias e o acabamento definitivo (ex.: `Madeira Clara` ou `Argila Ardósia Fosca` conforme contraste preferido).
  2. Avaliar a necessidade de um segundo nível de contraste de aresta para crianças com baixa sensibilidade ao contraste, mantendo ausência total de pistas assimétricas.
  3. Definir conjunto controlado de ângulos/eixos sem auto-oclusão severa antes de qualquer estudo piloto ou substituição do catálogo jogável.
