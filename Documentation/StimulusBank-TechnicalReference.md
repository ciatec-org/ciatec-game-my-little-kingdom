# Referência Técnica Consolidada — Banco de Estímulos Shepard–Metzler (E1–E6)

> **Escopo:** Síntese técnica autoritativa do ciclo completo de redesenho, validação computacional e integração em produção dos estímulos de rotação mental em *Meu Pequeno Reino* (CIATec / EACH-USP / FAPESP). Os registros detalhados por etapa permanecem preservados em `ExperimentalStimulusRedesign-E1E2.md`, `ExperimentalStimulusRedesign-E3.md`, `ExperimentalStimulusRedesign-E4.md` e `ExperimentalStimulusRedesign-E5.md`, junto às auditorias JSON (`E3-PerceptualAudit.json`, `E4-StimulusBank-Audit.json`).

---

## 1. Decisões de Design e Arquitetura (E1–E5)

### 1.1 Família geométrica única: policubos Shepard–Metzler simplificados
- Em E1–E2 foram prototipadas 5 famílias quirais 3D (30 formas persistentes). A avaliação manual de Gabriel em E3 selecionou exclusivamente a **Família A (policubos ortogonais inspirados em Shepard–Metzler)** por oferecer maior legibilidade espacial, baixa carga semântica e controle geométrico rigoroso. As famílias B–E permanecem isoladas em `Assets/Experimental/StimulusRedesign/` apenas como referência histórica, fora do jogo e do build de produção.
- A restrição estrutural para o banco E4–E5 adota **árvores ortogonais acíclicas** (`|E| = N - 1`, sem blocos compactos `2×2` que ocultam faces internas), com $N \in [5, 8]$ cubos unitários, `max_branch_degree <= 3` (evitando núcleos de grau $\ge 4$, cuja legibilidade caiu para `13,3%` em E3), extensão obrigatória nos 3 eixos e **simetria própria trivial** (`proper_symmetry_order == 1`, grupo `C1`). O único tetracubo quiral ($N = 4$) possui simetria $C_2$ (`sym = 2`) e foi excluído do banco principal para eliminar confusão entre disparidade nominal e efetiva.

### 1.2 Geração determinística, validação discreta exata e identificadores estáveis
- **Pipeline reprodutível:** `Assets/Scripts/Editor/ShepardMetzlerBankBuilder.cs`, versão `e4-bank-1.0.0`, semente fixa `20260401` (`System.Random`, independente de `UnityEngine.Random`).
- **Verificação discreta exata (`ShepardMetzlerPerceptualAuditor.AuditDiscreteGeometry`):** canonização lexicográfica exata sobre todas as **24 rotações próprias do grupo cúbico $O$** em aritmética inteira, garantindo 6-conectividade, extensão 3D, quiralidade exata (`canon != mirrorCanon`), equivalência `MATCH`, não-equivalência `NON_MATCH`, unicidade rotacional, ausência de pares espelhados duplicados (`mirror_pair_id` único) e `proper_symmetry_order == 1`.
- **Verificação numérica malha↔grade:** todas as malhas persistidas (`Ref` e `Mir`) passam por `VerifyMeshMatchesDiscreteCells` (`maxVertexDeviation = 0,0000 <= 0,002`, contagem exata de faces expostas e normais estritamente externas em winding CW).
- **IDs estáveis baseados em conteúdo:** `stimulus_id = SM_C{N:00}_{FNV1a24(canonical_geometry)}` e `mirror_pair_id = MP_C{N:00}_{FNV1a24(min(canon, mirrorCanon))}` permanecem imutáveis sob regenerações ou futuras expansões do catálogo.
- **Descritores brutos preservados (`stimulus-bank-v1.json`):** cada identidade mantém todos os descritores estruturais brutos independentemente do escore composto (`canonical_geometry`, `cube_count`, `adjacency_graph`, `degree_sequence`, `branch_count`, `max_branch_degree`, `is_linear_chain`, `direction_change_count` — definido exclusivamente para cadeias lineares e `null`/`-1` em estruturas ramificadas —, `elbow_and_junction_count`, `segment_length_distribution`, `spatial_extent_x/y/z`, `exposed_face_count`, `compactness_metrics`, `proper_symmetry_order`, `mirror_pair_id` e `geometry_validation_status`).

### 1.3 Aparência aprovada, câmera padronizada e triagem perceptual
- **Material e fronteiras entre cubos:** `Assets/Materials/Stimuli/Mat_E3_SlateBlueRefined.mat` (`ShepardMetzlerRefined.shader`) — azul-ardósia fosco uniforme com 3 patamares direcionais de luminância, micro-vinco perimetral sutil e linhas de fronteira anti-aliased em espaço de tela (`fwidth(uv)`), sem especularidade, marcações, frestas, X-ray ou diferenciação entre `MATCH` e `NON_MATCH`. Contraste WCAG sobre pergaminho `#F0E3BF`: `5,39:1` (normal), `5,42:1` (escala de cinza), `4,95:1` (protanopia), `5,68:1` (deuteranopia) e `5,30:1` (tritanopia).
- **Câmera padronizada (`ModelPresentation.cs`):** projeção ortográfica uniforme `Euler(26°, -34°, 0°)` com `framingFill = 0,90` (vencedora do benchmark de 1.800 poses em E3 com `0` faces de perfil e `0` quase-colinearidade; superior à perspectiva suave/moderada).
- **Triagem perceptual simétrica por pares casados:** rasterizador determinístico `96×96` por cubo aplicado igualmente a referência, `MATCH` e `NON_MATCH` sobre 4 orientações neutras da grade cúbica (`R0..R3`) e os 15 pares aprovados `(X, Y, Z) × (45°, 90°, 135°, 180°, 225°)`. Uma configuração só entra em `usableConfigurations` quando **Referência**, **`MATCH`** e **`NON_MATCH`** atendem simultaneamente a todos os critérios provisórios (`0` cubos ocultos, `0` oclusões severas, `3/3` eixos de face visíveis, sem colinearidade degenerada, `mirrorSilhouetteIoU <= 0,86`), garantindo paridade exata 50/50 e vazamento `0,0000` por descritores. A auditoria GPU em 100 renders URP finais confirmou `Empty = 0`, `BorderClipped = 0`, `MinWCAG = 3,39:1` e paridade pixel-a-pixel (`MeanLum M=0,1078 vs NM=0,1074`).
- **Disparidade nominal vs. efetiva em $SO(3)$:** cada configuração separa explicitamente `nominalAngleDeg` (protocolo aprovado `45°..225°`), `geodesicAngleDeg` (`225° → 135°`) e `effectiveDisparityDeg`. Em `NON_MATCH`, o ângulo refere-se exclusivamente à rotação aplicada à contraparte canônica espelhada.

### 1.4 Classificação provisória, partições e integração em produção
- **Classificação estrutural provisória (5 níveis):** índice normalizado $S \in [0, 1]$ ponderando 6 descritores brutos (`cube_count` 0,26; `elbow_and_junction_count` 0,24; `branch_count` 0,18; fragmentação de segmentos 0,14; isotropia 3D 0,10; auto-similaridade de segmentos 0,08) particionado nos limiares `< 0,37 / 0,48 / 0,58 / 0,68` (`N1` a `N5`), sem forçar grupos artificiais iguais.
- **Partições `TRAIN` vs. `HELDOUT_ASSESSMENT`:** divisão estratificada determinística (~80/20 por nível). `DeterministicStimulusSelector` impõe guarda rígida impedindo acesso a `HELDOUT_ASSESSMENT` ou a configurações rejeitadas no gameplay e no tutorial.
- **Integração com construções, tutorial e narrativa:**
  - `BuildingDefinition.stimulusProfile` desacopla construções de identidades geométricas fixas (`Observatorio` N1–N2, `Museu` N2–N3, `Ferraria` N3, `Ponte` N3–N4, `Moinho` N4–N5); novas construções futuras consomem o banco sem catálogo manual.
  - `TutorialController` utiliza 9 configurações `N1` distintas do pool `TRAIN` (6 passivas alternadas + 2 guiadas com balão de pensamento + 1 prática independente), preservando equivalência exata em `MATCH`, reflexão em `NON_MATCH` e isolamento completo da telemetria.
  - Ilustrações `IntroCard1`–`IntroCard4` preservadas (Cartas 2–4 já coerentes com a família azul-ardósia com fronteiras nítidas); `NarrativeIntroModel_L4.asset` regerado com winding CW externo e `Mat_E3_SlateBlueRefined.mat`.
  - Catálogo legado `Assets/Data/Models/` removido da produção após auditoria de `0` referências (preservado no histórico Git).
- **Performance em execução:** resolução determinística de 59 trials em `StartSession()` custa `16,02 ms/sessão` (zero carregamento/instanciação durante a medição de RT); build Windows x64 completo (`MeuPequenoReino.exe`): `129,06 MB`, `WorkingSet = 185,9 MB`, `0` erros no `Player.log`.

### 1.5 Contagens finais verificadas e caminhos de referência

| Item | Contagem / Caminho |
| :--- | :--- |
| Identidades geométricas únicas (`e4-bank-1.0.0`) | **266** (`212 TRAIN` + `54 HELDOUT_ASSESSMENT`), `100%` com $\ge 1$ par utilizável |
| Malhas e prefabs persistidos | **532** malhas (`Ref` + `Mir`) e **266** prefabs (`12,71 MB` YAML/JSON, não LFS) |
| Configurações avaliadas (individuais) | **21.462** (`8.015` aceitas / `13.447` rejeitadas) |
| Configurações utilizáveis totais (pares casados) | **5.264** (`2.632 MATCH` + `2.632 NON_MATCH`) |
| Configurações utilizáveis `TRAIN` / `HELDOUT` | **4.166** (`2.083/2.083`) em `TRAIN` / **1.098** (`549/549`) em `HELDOUT` |
| Sessão padrão de produção | **50** trials (`25 MATCH` + `25 NON_MATCH`) + **9** tutorial = **59** IDs `TRAIN` únicos |
| Banco mestre e JSON | `Assets/Data/StimulusBank/Data/ShepardMetzlerStimulusBank.asset` e `stimulus-bank-v1.json` |
| Scripts de produção | `Assets/Scripts/Trials/StimulusBank/` (`ShepardMetzlerBankTypes.cs`, `ShepardMetzlerStimulusBank.cs`, `ShepardMetzlerPerceptualAuditor.cs`, `StimulusSelectionPolicy.cs`) |
| Material e shader aprovados | `Assets/Materials/Stimuli/Mat_E3_SlateBlueRefined.mat` e `ShepardMetzlerRefined.shader` |
| Galeria isolada de inspeção | `Assets/Experimental/StimulusRedesign/Scenes/ExperimentalStimulusGallery.unity` |

---

## 2. Distinção Científica e Limitações Remanescentes

Devem ser rigorosamente distinguidos quatro níveis de evidência — **os três primeiros não estabelecem o quarto**:

1. **Corretude geométrica exata:** provada matematicamente em grade discreta (24 rotações de $O$, quiralidade, `sym == 1`, correspondência malha↔grade).
2. **Triagem perceptual computacional:** critérios provisórios de engenharia (Z-buffer por cubo, oclusão, faces visíveis, IoU espelhado e auditoria GPU) para eliminar projeções degeneradas.
3. **Aprovação visual e funcional manual de Gabriel:** valida clareza estética, legibilidade aparente e fluxo de interação no build Windows.
4. **Validação psicométrica empírica (PENDENTE):** **não estabelecida** nesta etapa. Não se deve afirmar que os estímulos, os níveis `N1–N5` ou a triagem estejam cientificamente validados para crianças típicas ou autistas.

**Requisitos científicos pendentes antes de conclusões clínicas ou calibração adaptativa:**
- Calibração empírica da complexidade estrutural (`EmpiricalItemEstimate` permanece intencionalmente vazio: `sampleSizeN = 0`).
- Validação de adequação etária da dificuldade e distribuição de acurácia/TR com participantes reais.
- Análise empírica do efeito de disparidade angular (incluindo equivalência comportamental de `225°` vs. `135°`).
- Investigação de estratégias cognitivas alternativas (ex.: pareamento por característica local vs. rotação mental holística).
- Avaliação de ambiguidade perceptual residual com participantes humanos.
- Estudos de transferência de aprendizagem utilizando a partição reservada `HELDOUT_ASSESSMENT` (54 identidades).
- Validação física de latência de apresentação/TR em hardware-alvo (primeiro quadro físico no monitor e latência de entrada).
- Calibração futura dos limiares do algoritmo adaptativo.

---

## 3. Transição para a Arquitetura Adaptativa Futura (Padrão CIATec / ABD US-09.1)

A arquitetura implementada já isola os seis conceitos exigidos para a futura adaptação orientada pelo backend CIATec (`ABD-1-Gabriel.md` US-09.1, `LG-Gab-06`, `§11.4`, `T-09.1.3`):

1. **Progressão narrativa/vila** (`BuildingDefinition`, `GameSession`, `VillageWorld`) — separada de identidades geométricas. Os `BuildingStimulusProfile` atuais (`N1–N2` até `N4–N5`) são **padrões provisórios**, não restrições permanentes; qualquer construção atual ou futura pode receber faixas ou parâmetros dinâmicos.
2. **Identidade geométrica** (`GeometricIdentityRecord`) — imutável e versionada por `stimulus_id`.
3. **Configuração de apresentação** (`TrialPresentationConfig`) — dimensão angular independente por identidade.
4. **Complexidade estrutural provisória** (`provisionalComplexityLevel`, `provisionalComplexityScore`) — hipótese inicial de engenharia.
5. **Dificuldade empiricamente calibrada futura** (`EmpiricalItemEstimate`) — slot 1:1 por `stimulus_id` pronto para receber `empiricalAccuracyRate`, `empiricalMedianRtMs`, `irtDifficultyB` e `irtDiscriminationA` sem alterar IDs nem ativos.
6. **Provedor externo de seleção/dificuldade** (`IStimulusSelectionProvider`) — ponto de extensão onde o futuro `IDifficultyProvider` (backend CIATec via API, sem entrada diagnóstica, operando sobre acurácia e TR) se conectará.

### Mapeamento previsto para o estado `difficulty_state` (`a<ângulo>-c<LOW|MID|HIGH>-s<1|2|3>`)

| Parâmetro ABD/API | Mapeamento no Banco `e4-bank-1.0.0` | Observação Técnica / Científica |
| :--- | :--- | :--- |
| `a<ângulo máximo>` (`45`, `90`, `135`, `180`) | `TrialPresentationConfig.effectiveDisparityDeg` (e `nominalAngleDeg`) | `225°` nominal mapeia para `135°` geodésico; o seletor consulta diretamente a faixa `<= a`. |
| `c<LOW\|MID\|HIGH>` | Provisório: `LOW = N1–N2`, `MID = N3`, `HIGH = N4–N5` | Substituível por faixas de `EmpiricalItemEstimate.irtDifficultyB` após calibração piloto, sem alterar `stimulus_id`. |
| `s<1\|2\|3>` (similaridade do distrator) | Provisório: tercis de `candMirrorSilhouetteIoU` (dentro de `<= 0,86`) ou descritores de auto-similaridade | Todos os `NON_MATCH` atuais são reflexões quirais exatas; caso `s1..s3` venha a incluir distratores estruturais no futuro, exigirá autorização científica e nova versão do banco. |

---

## 4. Contrato de Telemetria JSON v1.0 (Conferência E5–E6)

Conferência cruzada entre `Assets/Scripts/Telemetry/TrialTelemetryRecords.cs`, `TrialTelemetrySession.cs`, `Documentation/TrialTelemetry.md` e o registro sintético completo de 50 trials confirmou correspondência exata dos **6 campos estritamente aditivos** (mantendo `schema_version = "1.0"`, RT, pontuação, pausas, interrupções e gravação atômica intactos):

- `stimulus_catalog_version` (`string`)
- `stimulus_id` (`string`)
- `presentation_config_id` (`string`)
- `reference_orientation_preset` (`int`)
- `effective_disparity_degrees` (`float`)
- `provisional_complexity_level` (`int`)

**Pendência formal:** os 6 campos aditivos são retrocompatíveis com leitores v1.0, porém aguardam aprovação formal da coordenação científica para eventual consolidação na documentação oficial do protocolo (SGDD/ABD) ou promoção de versão de esquema (`1.1`) caso se tornem obrigatórios em consumidores externos.
