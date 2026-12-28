# Etapa E4 — Banco Escalável de Estímulos Shepard–Metzler

> **Status:** Experimental — **não integrado** ao catálogo jogável (`Kingdom.asset` / `Assets/Data/Models/`), **não calibrado psicometricamente**, mantido estritamente local na branch `feature/stimulus-visual-redesign` aguardando aprovação manual de Gabriel antes da Etapa E5.

---

## 1. Resumo Quantitativo do Banco (`e4-bank-1.0.0`)

| Métrica | Valor Verificado |
| :--- | :---: |
| **Versão / Semente Determinística** | `e4-bank-1.0.0` / `20260401` |
| **Identidades Geométricas Únicas (excluindo espelhos/rotações)** | **266** (`100%` com $\ge 1$ par casado utilizável) |
| **Partição Estratificada (`TRAIN` / `HELDOUT_ASSESSMENT`)** | **212** treino / **54** reservados (~20% por nível) |
| **Contrapartes Espelhadas Persistidas (`_Mir.asset`)** | **266** (`532` malhas `.asset` + `266` prefabs `.prefab`) |
| **Configurações de Apresentação Avaliadas (individuais)** | **21.462** (`8.015` aprovadas / `13.447` rejeitadas) |
| **Pares Casados Utilizáveis (`MATCH` + `NON_MATCH` simultâneos)** | **2.632 pares** (**5.264** trials utilizáveis) |
| **Trials Utilizáveis por Condição (`MATCH` / `NON_MATCH`)** | **2.632 `MATCH`** / **2.632 `NON_MATCH`** (paridade exata 50/50) |
| **Câmera e Material Padronizados (aprovados em E3)** | `elevated_ortho_26_-34_0` + `Mat_E3_SlateBlueRefined.mat` |

---

## 2. Pipeline Determinístico e Validação Geométrica Exata

- **Implementação offline:** `Assets/Scripts/Editor/ShepardMetzlerBankBuilder.cs` (semente fixa `20260401`, zero dependência de `UnityEngine.Random`).
- **Família e restrição estrutural (padrão E3):** policubos ortogonais em árvore acíclica (`|E| = N - 1`, eliminando blocos compactos `2×2` que ocultam faces internas), grau máximo de ramificação `max_branch_degree <= 3`, extensão obrigatória nos 3 eixos (`X, Y, Z`) e simetria própria estritamente trivial (`proper_symmetry_order == 1`, grupo `C1`).
- **Censo combinatório exato de árvores quirais acíclicas (`maxBranchDegree <= 3`):**
  - **$N = 4$:** existe exatamente **1** par espelhado quiral, e ele possui simetria $C_2$ (`proper_symmetry_order == 2`; **0** identidades com `sym == 1`). Seguindo os achados de E3, $N = 4$ foi excluído do banco principal `sym == 1` para evitar colapso de disparidade angular efetiva.
  - **$N = 5$:** exatamente **4** pares espelhados quirais com `sym == 1` (todos os 4 incluídos).
  - **$N = 6$:** exatamente **39** pares espelhados quirais com `sym == 1` (**38** retidos após poda de `0` pares utilizáveis).
  - **$N = 7$:** pool amostral determinístico de **299** pares únicos `sym == 1` (**101** selecionados).
  - **$N = 8$:** pool amostral determinístico de **520** pares únicos `sym == 1` (**123** selecionados).
- **Verificação discreta exata (24 rotações próprias do grupo cúbico $O$):**
  - Cada candidato é canonizado lexicograficamente sobre todas as 24 rotações próprias com aritmética inteira exata.
  - Rejeitados automaticamente: duplicatas rotacionais, duplicatas transladadas, pares enantiomórficos duplicados (`mirror_pair_id` único), estruturas aquirais (`canon == mirrorCanon`), estruturas desconexas, simetrias próprias $> 1$ e geometrias sem pares utilizáveis (`6` podadas).
- **Identificadores estáveis:** `stimulus_id = SM_C{N:00}_{FNV1a24(canonical_geometry)}` e `mirror_pair_id = MP_C{N:00}_{FNV1a24(min(canon, mirrorCanon))}` dependem exclusivamente da geometria canônica, permanecendo imutáveis entre regenerações e expansões futuras do banco.
- **Correspondência numérica malha↔grade:** todas as `532` malhas (`Ref` + `Mir`) foram verificadas via `ShepardMetzlerPerceptualAuditor.VerifyMeshMatchesDiscreteCells` (`maxVertexDeviation = 0,0000 <= 0,002`, contagem exata de faces expostas e normais estritamente externas em winding CW).

---

## 3. Descritores Estruturais e Classificação Provisória (5 Níveis)

### 3.1 Descritores brutos preservados (`stimulus-bank-v1.json` / `GeometricIdentityRecord`)

Todas as 266 identidades armazenam integralmente seus descritores brutos independentemente do escore composto:
`stimulus_id`, `stimulus_family`, `catalog_version`, `generation_seed`, `dataset_partition`, `canonical_geometry`, `cube_count`, `adjacency_graph` (arestas não-direcionadas sobre índices canônicos), `degree_sequence`, `branch_count` (vértices de grau $\ge 3$), `max_branch_degree`, `is_linear_chain`, `direction_change_count` (**definido exclusivamente para cadeias lineares; `null`/`-1` para estruturas ramificadas**, sem valores inventados), `elbow_and_junction_count` (bem definido em todas as árvores), `segment_length_distribution`, `spatial_extent_x/y/z`, `exposed_face_count` ($6N - 2|E| = 4N + 2$), `compactness_metrics` (`bbox_fill_ratio`, `surface_to_volume_ratio`, `radius_of_gyration`, `mean_pairwise_manhattan_dist`), `proper_symmetry_order`, `symmetry_group`, `mirror_pair_id` e `geometry_validation_status`.

### 3.2 Índice provisório de complexidade estrutural (hipótese de engenharia)

> **Ressalva:** Os 5 níveis abaixo são **hipóteses estruturais provisórias de engenharia** — **não** representam dificuldade cognitiva calibrada empiricamente.

Escore normalizado $S \in [0, 1]$ composto por 6 atributos geométricos ponderados:

1. Contagem de cubos normalizada $f_1 = \mathrm{clamp}_0^1((N - 5)/3)$ — peso **0,26**
2. Dobras e junções $f_2 = \mathrm{clamp}_0^1((\text{elbowAndJunctionCount} - 2)/4)$ — peso **0,24**
3. Ramificação $f_3 \in \{0{,}00;\; 0{,}60;\; 1{,}00\}$ para `branch_count` $= 0, 1, \ge 2$ — peso **0,18**
4. Fragmentação de segmentos $f_4 = 1 - (\max\text{SegLen} - 1)/(N - 1)$ — peso **0,14**
5. Isotropia / distribuição 3D $f_5 = \mathrm{clamp}_0^1((\min(e)/\max(e) - 0{,}35)/0{,}65)$ — peso **0,10**
6. Auto-similaridade de comprimentos de segmento $f_6 = 1 - (|\text{distinctSegLens}| - 1)/|\text{segs}|$ — peso **0,08**

Faixas uniformes calibradas ao domínio observado $[0{,}172;\; 0{,}815]$ (sem forçar grupos artificiais iguais onde a combinatória de 5–6 cubos é naturalmente mais escassa):

| Nível | Faixa $S$ | Rótulo | Identidades (`TRAIN` / `HELDOUT`) | Média Cubos | Média Ramos | `MATCH` Utilizáveis | `NON_MATCH` Utilizáveis |
| :---: | :---: | :--- | :---: | :---: | :---: | :---: | :---: |
| **N1** | `< 0,37` | `N1_CadeiaCurtaAberta` | **25** (20 / 5) | 6,08 | 0,28 | 307 | 307 |
| **N2** | `[0,37; 0,48)` | `N2_CadeiaMedia` | **53** (42 / 11) | 6,83 | 0,64 | 593 | 593 |
| **N3** | `[0,48; 0,58)` | `N3_MultiDobraOuRamoSimples` | **74** (59 / 15) | 7,35 | 1,05 | 789 | 789 |
| **N4** | `[0,58; 0,68)` | `N4_RamificadaOuArticulada3D` | **69** (55 / 14) | 7,58 | 1,28 | 620 | 620 |
| **N5** | `>= 0,68` | `N5_AltaArticulacao3D` | **45** (36 / 9) | 7,96 | 1,62 | 323 | 323 |

---

## 4. Dimensão Angular Independente, Triagem Perceptual e Auditoria de Renders

- **Independência estrutural × angular:** nenhuma geometria é vinculada a um único ângulo; cada identidade é avaliada em todos os **15** pares aprovados `(X, Y, Z) × (45°, 90°, 135°, 180°, 225°)` sob 4 orientações neutras da grade cúbica (`R0=(0,0,0)`, `R1=(0,90,0)`, `R2=(90,0,0)`, `R3=(0,0,90)`).
- **Distinção explícita $SO(3)$ e reflexão:** cada configuração registra separadamente `nominal_angle_deg`, `geodesic_angle_deg` (`225° → 135°`), `effective_angular_disparity_deg` e `candidate_relative_quaternion`. Em `NON_MATCH`, o ângulo refere-se explicitamente à rotação aplicada sobre a **contraparte canônica espelhada**, nunca descrevendo reflexão como rotação própria.
- **Triagem simétrica por pares casados:** uma configuração só entra em `usableConfigurations` quando **Referência**, **`MATCH`** e **`NON_MATCH`** no mesmo `(stimulus_id, refPreset, axis, nominalAngle)` satisfazem simultaneamente todos os critérios provisórios (`0` cubos ocultos, `0` oclusões severas, `3/3` eixos de face visíveis, sem colinearidade degenerada, `mirrorSilhouetteIoU <= 0,86`).
- **Principais motivos de rejeição (13.447 rejeições individuais em 21.462 avaliações):**
  - `Cand:SevereOcclusion`: 6.982 (`MATCH=3.395`, `NON_MATCH=3.587`)
  - `Ref:SevereOcclusion + Cand:SevereOcclusion`: 2.001 (`MATCH=968`, `NON_MATCH=1.033`)
  - `Ref:SevereOcclusion`: 1.526 (`MATCH=789`, `NON_MATCH=737`)
  - `Cand:FullyHiddenCube`: 1.069 (`MATCH=485`, `NON_MATCH=584`)
  - Demais combinações (ocultamento em referência, faces de perfil ou alto IoU espelhado): 1.869 (detalhamento completo em `Documentation/E4-StimulusBank-Audit.json`).
- **Paridade experimental entre `MATCH` e `NON_MATCH`:**
  - **Vazamento por descritores geométricos ou angulares:** **0,0000** (paridade exata 50/50 garantida por construção em pares casados).
  - **Paridade na triagem computacional:** `MinCubeVis` (`M=0,6891` vs. `NM=0,7110`), `Overlap` (`M=0,0616` vs. `NM=0,0558`), `MirrorIoU` (`M=0,5335` vs. `NM=0,5335`).
  - **Auditoria real em GPU (50 pares estratificados = 100 renders URP finais com `ShepardMetzlerRefined.shader` sobre `#F0E3BF`):** `Empty=0`, `BorderClipped=0`, `MinWCAG(mid vs bg)=3,39:1`, `MeanFill(M=0,2209, NM=0,2182)` e `MeanLum(M=0,1078, NM=0,1074)` — sem atalhos visuais entre condições nos pixels efetivamente renderizados.

---

## 5. Matrizes de Cobertura

### Por contagem de cubos e eixo de rotação

| Cubos | Identidades | `MATCH` / `NON_MATCH` | Eixo | `MATCH` / `NON_MATCH` | Ângulo Nominal (Efetivo $SO(3)$) | `MATCH` / `NON_MATCH` |
| :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **5c** | 4 | 52 / 52 | **X** | 998 / 998 | **45°** (45°) | 557 / 557 |
| **6c** | 38 | 378 / 378 | **Y** | 894 / 894 | **90°** (90°) | 554 / 554 |
| **7c** | 101 | 1.045 / 1.045 | **Z** | 740 / 740 | **135°** (135°) | 512 / 512 |
| **8c** | 123 | 1.157 / 1.157 | — | — | **180°** (180°) | 506 / 506 |
| **Total** | **266** | **2.632 / 2.632** | **Total** | **2.632 / 2.632** | **225°** (135°) | 503 / 503 |

### Matriz conjunta `Complexidade Provisória × Ângulo Nominal` (cada célula = pares casados = `MATCH` = `NON_MATCH`)

| Nível | 45° | 90° | 135° | 180° | 225° (135° ef.) | Total Pares |
| :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **N1** | 68 | 65 | 52 | 60 | 62 | **307** |
| **N2** | 122 | 130 | 107 | 115 | 119 | **593** |
| **N3** | 165 | 170 | 149 | 154 | 151 | **789** |
| **N4** | 133 | 129 | 129 | 117 | 112 | **620** |
| **N5** | 69 | 60 | 75 | 60 | 59 | **323** |
| **Total** | **557** | **554** | **512** | **506** | **503** | **2.632** |

---

## 6. Arquitetura Adaptativa, Independência da Vila e Requisitos de Repositório

- **Separação dos 3 conceitos (`ShepardMetzlerBankTypes.cs` / `ShepardMetzlerStimulusBank.cs`):**
  - **A. `GeometricIdentityRecord`:** geometria canônica, descritores brutos e classificação provisória.
  - **B. `TrialPresentationConfig`:** parâmetros angulares, orientação de referência e resultado da triagem perceptual.
  - **C. `EmpiricalItemEstimate`:** estrutura 1:1 por `stimulus_id` preparada para futura calibração empírica/IRT (`UNCALIBRATED_AWAITING_EMPIRICAL_DATA`, `sampleSizeN = 0`), sem nunca alterar `stimulus_id`.
- **Consulta determinística e proteção de partição reservada:** `QueryIdentities`, `QueryUsableConfigurations` e `TrySampleDeterministicConfiguration` suportam filtragem por complexidade, cubos, eixo, ângulo, condição, `requiredPartition` (`TRAIN` vs. `HELDOUT_ASSESSMENT`) e exclusão por histórico de exposição (`excludeStimulusIds`).
- **Independência da vila:** nenhuma identidade está vinculada a construções específicas; prédios atuais e futuros consomem pools por critérios cognitivos e controle de exposição.
- **Git LFS e higiene:** conforme `.gitattributes`, ativos `.asset`, `.prefab`, `.mat`, `.meta`, `.unity` e `.json` são texto YAML/JSON (não LFS). Os ativos gerados sob `Assets/Experimental/StimulusRedesign/E4/` somam **12,71 MB** totais (`532` malhas + `266` prefabs + banco + JSON + `.meta`), sem binários pesados nem impacto em `Kingdom.asset`, `Trial.prefab`, telemetria v1.0, `SGDD-1-Gabriel.md` ou `ABD-1-Gabriel.md`.

---

## 7. Limitações Conhecidas e Recomendações para a Etapa E5

- **Limitações:**
  1. Os 5 níveis estruturais e os critérios de triagem perceptual são **provisórios de engenharia**; não substituem calibração psicométrica com crianças nem garantem acessibilidade universal sem estudo empírico.
  2. A amostra de 5 cubos possui apenas 4 identidades quirais acíclicas `sym == 1` na geometria discreta 3D — limitação matemática intrínseca, não falha do gerador.
  3. Pequena diferença residual de visibilidade média entre `MATCH` (`0,689`) e `NON_MATCH` (`0,711`) existe por assimetria geométrica entre um objeto quiral e seu espelho sob ângulo fixo; deve ser monitorada empiricamente nos dados piloto de E5.
- **Recomendações para E5 (Integração em Produção):**
  1. **Substituição controlada do catálogo jogável:** selecionar um subconjunto balanceado do pool `TRAIN` (mantendo os 54 itens `HELDOUT_ASSESSMENT` estritamente bloqueados fora do treino regular) cobrindo os níveis N1–N5 e os 15 pares `(eixo, ângulo)` aprovados, preservando integralmente o contrato de telemetria JSON v1.0 (sem quebrar campos existentes; qualquer novo metadado como `stimulus_id`/`config_id` deve ser avaliado formalmente antes de versionar o contrato).
  2. **Adoção da câmera padronizada `elevated_ortho_26_-34_0` e do material `Mat_E3_SlateBlueRefined.mat`** em `ModelPresentation` (e no tutorial) sob validação comparativa com Gabriel e revisão científica.
  3. **Módulo de seleção consciente de exposição:** desacoplar construções da vila de listas fixas de estímulos, delegando a seleção a um provedor determinístico sobre `ShepardMetzlerStimulusBank` que respeita histórico da sessão e partição `TRAIN`.
  4. **Calibração empírica posterior:** coletar acurácia e TR piloto em E5/estudo piloto para popular `EmpiricalItemEstimate` e recalibrar níveis antes de ativar adaptação dinâmica.
