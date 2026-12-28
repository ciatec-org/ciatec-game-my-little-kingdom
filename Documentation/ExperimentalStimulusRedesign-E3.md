# Etapa E3 — Refinamento Shepard–Metzler e Validação Perceptual Experimental

> **Status:** Experimental — **não integrado** ao catálogo jogável (`Kingdom.asset` / `Assets/Data/Models/`), **não validado psicometricamente** e mantido estritamente local na branch `feature/stimulus-visual-redesign` aguardando aprovação manual de Gabriel.

## 1. Escopo e Decisões Aprovadas (E1–E2 → E3)

- **Família geométrica única:** Família A (policubos ortogonais originais inspirados em Shepard–Metzler). As famílias B–E de E1–E2 foram preservadas intactas apenas como referência histórica (`Assets/Experimental/StimulusRedesign/`), sem integração ao jogo.
- **Material aprovado:** azul-ardósia fosco uniforme (`Mat_E3_SlateBlueRefined.mat`), sem especularidade metálica, texturas direcionais, marcações ou cores dependentes da condição experimental (`MATCH`/`NON_MATCH`).
- **Prioridade visual:** demarcação nítida, uniforme e escalável das fronteiras entre cubos adjacentes — inclusive em faces coplanares — visível em escala real de jogo (`1024×768`, `1280×720` e `1600×900`).
- **Integridade científica preservada:** nenhum estímulo jogável, protocolo de rotação (`X/Y/Z` × `45°, 90°, 135°, 180°, 225°`), medição de tempo de reação, telemetria JSON v1.0, pontuação, tutorial, vila, `SGDD-1-Gabriel.md` ou `ABD-1-Gabriel.md` foi alterado.

## 2. Refinamento Geométrico (12 Protótipos E3)

Foram construídos 12 policubos originais (`Assets/Experimental/StimulusRedesign/E3/`), cobrindo 4 a 8 cubos, cadeias abertas e estruturas ramificadas. Todos os 12 foram submetidos a duas camadas distintas de verificação:

1. **Verificação discreta exata** (`ShepardMetzlerPerceptualAuditor.AuditDiscreteGeometry`, 24 rotações próprias do grupo cúbico $O$): 6-conectividade, extensão nos 3 eixos, quiralidade 3D exata, equivalência rotacional `MATCH`, não-equivalência `NON_MATCH`, unicidade rotacional, ausência de pares espelhados duplicados entre si e ordem do subgrupo de simetria própria $|\mathrm{Stab}_O(S)|$.
2. **Verificação numérica malha↔grade** (`VerifyMeshMatchesDiscreteCells`): contagem exata de quads expostos, simetria de vértices/triângulos entre `Ref` e `Mir`, normais estritamente apontando para fora e desvio máximo de vértice $\le 0{,}002$ (todos os 12 obtiveram `0,0000`).

| ID | Categoria | Cubos | Dobras | Grau Máx. | $|\mathrm{Stab}_O|$ | Quiral Exato | Aceit. Base (`22°`) | Aceit. Recom. (`26°`) | Visib. Mín. Média |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| `SM01_QuadTwist4` | Cadeia 4c ($C_2$) | 4 | 2 | 2 | **2** | Sim | 13/30 | 13/30 | 73,5% |
| `SM02_Hook5` | Cadeia 5c | 5 | 2 | 2 | 1 | Sim | 22/30 | 22/30 | 71,0% |
| `SM03_StepS5` | Cadeia 5c | 5 | 3 | 2 | 1 | Sim | 21/30 | 20/30 | 63,2% |
| `SM04_BranchT5` | Ramificado 5c | 5 | 2 | 3 | 1 | Sim | 21/30 | 22/30 | 60,6% |
| `SM05_Crane6` | Cadeia 6c | 6 | 2 | 2 | 1 | Sim | 24/30 | 24/30 | 80,4% |
| `SM06_DoubleTurn6` | Cadeia 6c | 6 | 3 | 2 | 1 | Sim | 17/30 | 17/30 | 58,3% |
| `SM07_ZigArch6` | Cadeia 6c | 6 | 3 | 2 | 1 | Sim | 20/30 | 21/30 | 62,6% |
| `SM08_ForkStep6` | Ramificado 6c | 6 | 3 | 3 | 1 | Sim | 10/30 | 9/30 | 41,4% |
| `SM09_OpenSpiral7` | Cadeia 7c | 7 | 3 | 2 | 1 | Sim | 15/30 | 16/30 | 55,0% |
| `SM10_WideStep7` | Cadeia 7c | 7 | 3 | 2 | 1 | Sim | 17/30 | 18/30 | 59,8% |
| `SM11_AsymCross7` | Ramificado 7c | 7 | 4 | **4** | 1 | Sim | **4/30** | **4/30** | **40,1%** |
| `SM12_ClassicOpen8` | Cadeia 8c | 8 | 3 | 2 | 1 | Sim | 19/30 | 19/30 | 62,9% |

**Achados estruturais:**
- `SM01_QuadTwist4` foi mantido intencionalmente com simetria própria $C_2$ (`sym = 2`) para evidenciar no auditor e na galeria a diferença entre disparidade angular nominal e efetiva em $SO(3)$.
- Núcleos centrais de grau 4 (`SM11_AsymCross7`) sofrem queda drástica de legibilidade (`4/30` poses sem oclusão severa), pois 4 das 6 faces do cubo central ficam coladas a vizinhos, deixando apenas 2 faces expostas. Cadeias abertas (`SM02`, `SM05`, `SM07`, `SM12`) atingem `63%–80%` de poses livres de alerta mesmo sem ajuste de orientação inicial.

## 3. Material Azul-Ardósia, Fronteiras entre Cubos e Contraste (Escala de Cinza / CVD)

- **Shader refinado (`ShepardMetzlerRefined.shader`):** sombreamento estritamente fosco em 3 patamares direcionais de luminância (sem especularidade, sem textura direcional, sem marcações por cubo), combinado a:
  1. **Micro-vinco perimetral sutil** (`_PerimeterInset = 0.065`, `_PerimeterShade = 0.14`) junto às bordas UV de cada face unitária;
  2. **Linha de fronteira anti-aliased em espaço de tela** baseada em `fwidth(uv)` (`_BoundaryWidthPx = 2.15`, `_BoundaryStrength = 0.88`, cor `#0F1C2E`), mantendo espessura uniforme em `1024×768`, `1280×720` e `1600×900`, sem frestas artificiais, sulcos profundos nem arestas ocultas (X-ray).
- **Três micro-variantes de azul-ardósia avaliadas:** `Mat_E3_SlateBlueRefined` (recomendado), `Mat_E3_SlateBlueDeep` e `Mat_E3_SlateBlueSoft`, comparáveis ao vivo contra o material E1 original (`Mat_MatteSlateClay`) na galeria.
- **Avaliação quantitativa sobre o pergaminho real (`#F0E3BF`, luminância relativa `0,772`):**

| Condição de Visão | Luminância Objeto (`p10 / p50 / p90`) | Contraste WCAG (Face Média vs. Pergaminho) | Contraste WCAG (Face Clara vs. Pergaminho) | Amplitude entre Faces (`p90/p10`) |
| :--- | :---: | :---: | :---: | :---: |
| Normal (Refinado E3) | `0,034 / 0,103 / 0,224` | **5,39 : 1** | 3,00 : 1 | 3,28 : 1 |
| Escala de Cinza (Rec.709) | `0,033 / 0,102 / 0,223` | **5,42 : 1** | 3,02 : 1 | 3,29 : 1 |
| Protanopia (Viénot 1999) | `0,037 / 0,112 / 0,240` | **4,95 : 1** | 2,77 : 1 | 3,34 : 1 |
| Deuteranopia (Viénot 1999) | `0,032 / 0,096 / 0,214` | **5,68 : 1** | 3,15 : 1 | 3,21 : 1 |
| Tritanopia (Brettel/Machado) | `0,034 / 0,104 / 0,228` | **5,30 : 1** | 2,94 : 1 | 3,31 : 1 |

## 4. Benchmark de Câmera e Triagem Perceptual (1.800 Poses)

Foram avaliadas 5 câmeras padronizadas sobre todas as combinações `12 protótipos × 3 eixos (X,Y,Z) × 5 ângulos aprovados (45°, 90°, 135°, 180°, 225°) × 2 condições (MATCH, NON_MATCH)` = **360 poses/câmera (1.800 poses totais)** via rasterizador determinístico de Z-buffer por cubo (`96×96`), aplicando critérios provisórios **idênticos e simétricos** para `MATCH` e `NON_MATCH` (registro bruto em `Documentation/E3-PerceptualAudit.json`):

| Câmera Candidata | Projeção | Ângulo (`pitch, yaw, roll`) | Poses Aceitáveis (Provisório) | Cubo Oculto | Oclusão Severa | Face de Perfil (`<3` eixos) | Eixos Quase Colineares | Alto IoU Espelho (`>0,86`) |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **`elevated_ortho_26_-34_0` (Recomendada)** | **Ortográfica** | **`26°, -34°, 0°`** | **205/360 (56,9%)** | 13 | 119 | **0** | **0** | **32** |
| `baseline_ortho_22_-34_0` (Atual) | Ortográfica | `22°, -34°, 0°` | 203/360 (56,4%) | 7 | 123 | 0 | 0 | 36 |
| `trimetric_ortho_25_-35_7` | Ortográfica | `25°, -35°, 7°` | 203/360 (56,4%) | 7 | 115 | 4 | 0 | 40 |
| `gentle_persp20_22_-34_0` | Persp. FOV 20° | `22°, -34°, 0°` | 176/360 (48,9%) | 14 | 141 | 17 | 0 | 44 |
| `moderate_persp28_26_-34_0` | Persp. FOV 28° | `26°, -34°, 0°` | 147/360 (40,8%) | 28 | 130 | 79 | 0 | 42 |

**Conclusões técnicas sobre câmera e ambiguidade:**
1. **Projeção ortográfica superou perspectiva suave e moderada em comparação direta (mesmos ângulos):** sob perspectiva, cubos frontais ampliam-se e ocultam mais cubos traseiros (`hidden` sobe de `7–13` para `14–28`) e raios periféricos geram degenerescência de faces de perfil (`edgeOn` sobe de `0` para `17–79`). Além disso, a projeção ortográfica mantém invariância métrica sem pistas artificiais de tamanho por profundidade.
2. **Nenhuma câmera fixa isolada elimina todas as poses ambíguas:** mesmo na melhor câmera (`56,9%` globais sem triagem), rotações específicas ainda sobrepõem braços sobre si mesmos. Logo, a solução recomendada para E4 combina **câmera padronizada única** (`elevated_ortho_26_-34_0`) com **triagem simétrica de orientações iniciais e pares `(eixo, ângulo)`**.

## 5. Padrões Recomendados para a Produção do Catálogo E4

> **Ressalva científica explícita:** Os limiares perceptuais abaixo são **critérios provisórios de engenharia** para filtrar projeções degeneradas antes da revisão humana/piloto; **não** constituem validação psicométrica nem preditores validados de dificuldade cognitiva.

1. **Geometria discreta (exata — obrigatória):**
   - Família única Shepard–Metzler com cubos unitários 6-conectados em 3D (`spansAllThreeAxes = true`).
   - Quiralidade 3D exata verificada sobre todas as 24 rotações próprias de $O$.
   - Unicidade rotacional e ausência de pares enantiomórficos duplicados no catálogo (`BelongToSameMirrorPair == false`).
   - **Simetria própria trivial (`properSymmetryOrder == 1`)** em todos os estímulos medidos, garantindo que a disparidade efetiva em $SO(3)$ coincida com a disparidade geodésica nominal (evitando o colapso demonstrado em `SM01_QuadTwist4`).
   - **Limite estrutural de ramificação:** `maxBranchDegree <= 3` (preferencialmente cadeias abertas `maxBranchDegree == 2`), proibindo núcleos internos de grau $\ge 4$ (`SM11_AsymCross7`).
   - Correspondência numérica malha↔grade com `maxVertexDeviation <= 0.002` e normais estritamente externas.
2. **Aparência visual (uniforme entre condições):**
   - Material único `Mat_E3_SlateBlueRefined.mat` (`ShepardMetzlerRefined.shader`), contraste WCAG $\ge 3{,}0{:}1$ sob visão normal, escala de cinza e CVD.
   - Proibição absoluta de marcações por cubo, cores por condição, texturas direcionais ou arestas ocultas (X-ray).
3. **Câmera padronizada e triagem simétrica por tentativa:**
   - Câmera ortográfica única `elevated_ortho_26_-34_0` (`Euler(26°, -34°, 0°)`, `framingFill = 0.90`) aplicada uniformemente a referência e candidata em todo o catálogo — sem ajuste de câmera específico por estímulo.
   - Triagem determinística via `ShepardMetzlerPerceptualAuditor.AuditOrientation` com regras **idênticas para `MATCH` e `NON_MATCH`**:
     - `fullyHiddenCubes == 0` (nenhum cubo 100% oculto);
     - `severelyOccludedCubes == 0` (retenção exposta $\ge 30\%$ e fração unitária $\ge 14\%$);
     - `visibleFaceAxisCount == 3` (as 3 direções ortogonais de face visíveis com $\ge 4\%$ da área);
     - `minProjectedAxisAngleDeg >= 14°` e `minProjectedAxisLength >= 0.16`;
     - `mirrorSilhouetteIoU <= 0.86` (evita projeções onde espelho e original colapsam na mesma silhueta 2D).
   - Preservação integral dos eixos (`X/Y/Z`) e ângulos aprovados (`45°, 90°, 135°, 180°, 225°`), ajustando apenas a orientação inicial padronizada do par quando uma pose específica falhar na triagem simétrica.

## 6. Galeria Interativa E3 e Limitações Conhecidas

- **Galeria isolada (`ExperimentalStimulusGallery.unity`):** inicia no modo E3 com os 12 protótipos, alternância `Visual: Refinado E3` vs. `Original E1` (`V`), 3 tons de azul-ardósia (`F`), alternância `Câm: Recom. (26°)` vs. `Atual (22°)` (`C`) + ciclo nas 5 câmeras (`Shift+C`), orientação inicial (`O`), pulo direto para poses sinalizadas (`P`), condição (`M`), eixo (`A`), ângulos aprovados (`↑/↓`), rotação livre por arraste e **HUD Diagnóstico de Desenvolvedor** (`D`, estritamente isolado da jogabilidade), mantendo o arquivo histórico E1–E2 acessível via `Arquivo E1-E2`.
- **Limitações pendentes:**
  - Os critérios de triagem perceptual são computacionais e provisórios — exigem validação manual por Gabriel e futura validação empírica com crianças antes de qualquer conclusão psicométrica.
  - A quantidade de cubos não deve ser assumida como proxy isolado de dificuldade cognitiva.
  - Nenhuma alteração foi integrada ao catálogo jogável (`Kingdom.asset`) nesta etapa; a substituição dos 50 estímulos permanece reservada para E4 após aprovação formal de E3.
