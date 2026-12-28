# Etapa E5 — Integração em Produção do Banco de Estímulos Shepard–Metzler

> **Status:** Integrado localmente na branch `feature/stimulus-visual-redesign` (sem commit/push/PR/merge), aguardando revisão e aprovação manual de Gabriel no executável Windows completo.

---

## 1. Resumo Executivo e Contagens Verificadas

| Dimensão | Valor Verificado em Produção |
| :--- | :---: |
| **Versão do Banco Integrado** | `e4-bank-1.0.0` (semente de geração `20260401`) |
| **Identidades Acessíveis em Treino (`TRAIN`)** | **212** identidades únicas (todas `sym == 1`, `EXACT_CHIRAL_VERIFIED`) |
| **Configurações Utilizáveis em Treino (`TRAIN`)** | **4.166** (`2.083 MATCH` + `2.083 NON_MATCH`, pares casados aceitos) |
| **Identidades Reservadas Protegidas (`HELDOUT_ASSESSMENT`)** | **54** identidades (`1.098` configs) estritamente bloqueadas em treino e tutorial |
| **Trials na Sessão Padrão (5 construções)** | **50** trials (**25 `MATCH`** + **25 `NON_MATCH`**; `5/5` por construção) |
| **Casos no Tutorial Visual (Tela 1 + Tela 2)** | **9** casos `N1` distintos (`6` passivos alternados + `2` guiados + `1` prática) |
| **Identidades Únicas Usadas por Sessão Completa** | **59** identidades `TRAIN` distintas (**0** repetições, **0** `HELDOUT`, **0** rejeitadas) |
| **Câmera e Material Padronizados (E3–E4)** | Ortográfica `Euler(26°, -34°, 0°)`, `fill=0,90` + `Mat_E3_SlateBlueRefined.mat` |
| **Catálogo Legado (`Assets/Data/Models`)** | **Removido da produção** após auditoria de `0` referências (preservado no histórico Git) |

---

## 2. Arquitetura de Integração e Promoção de Ativos

Os componentes reutilizáveis de E3–E4 foram promovidos para diretórios e namespaces de produção preservando 100% dos GUIDs `.meta` (`AssetDatabase.MoveAsset` e `[MovedFrom]`):

- **Scripts de produção (`Assets/Scripts/Trials/StimulusBank/`, namespace `MeuPequenoReino.StimulusBank`):**
  - `ShepardMetzlerBankTypes.cs` — separação explícita entre **Identidade Geométrica**, **Configuração de Apresentação** e **Estimativa Empírica Futura** (não calibrada).
  - `ShepardMetzlerStimulusBank.cs` — catálogo mestre versionado com consulta determinística e filtragem por complexidade, cubos, eixo, ângulo, condição, partição e histórico de exposição.
  - `ShepardMetzlerPerceptualAuditor.cs` — auditor discreto exato (24 rotações próprias de $O$) + verificação malha↔grade + triagem perceptual autocontida (zero dependência de `Assets/Scripts/Experimental/`).
  - `StimulusSelectionPolicy.cs` — define `BuildingStimulusProfile`, `ResolvedTrialSpec`, a interface plugável `IStimulusSelectionProvider` (pronta para futuro provedor adaptativo) e o seletor temporário `DeterministicStimulusSelector`.
- **Ativos promovidos (GUIDs preservados):**
  - `Assets/Materials/Stimuli/ShepardMetzlerRefined.shader` e `Mat_E3_SlateBlueRefined.mat` (aplicado a todos os `ModelPresentation` em `ModelPresentation.prefab`, `Panel.prefab`, `Trial.prefab`, `TutorialRotation.prefab` e `TutorialReflection.prefab`).
  - `Assets/Data/StimulusBank/` (`532` malhas `.asset`, `266` prefabs `.prefab`, `ShepardMetzlerStimulusBank.asset` e `stimulus-bank-v1.json`).
- **Desacoplamento de construções:** cada `BuildingDefinition` declara apenas seu `BuildingStimulusProfile` (faixa de complexidade provisória, total de trials e meta de peças compatíveis), sem vincular identidades geométricas fixas. Qualquer nova construção futura (ex.: Casa, Padaria) consome o banco diretamente sem criação manual de catálogo:
  - `Observatorio`: N1–N2 (`10` trials: `5 MATCH`, `5 NON_MATCH`)
  - `Museu`: N2–N3 (`10` trials: `5 MATCH`, `5 NON_MATCH`)
  - `Ferraria`: N3 (`10` trials: `5 MATCH`, `5 NON_MATCH`)
  - `Ponte`: N3–N4 (`10` trials: `5 MATCH`, `5 NON_MATCH`, pré-requisito preservado)
  - `Moinho`: N4–N5 (`10` trials: `5 MATCH`, `5 NON_MATCH`, pré-requisito `Ponte` preservado)

---

## 3. Política Temporária de Seleção, Tutorial e Ilustrações Narrativas

- **Política temporária (`DeterministicStimulusSelector`):**
  - Semente determinística configurável (`KingdomDefinition.stimulusSelectionSeed = 20260501`) via `System.Random` (nunca `UnityEngine.Random`), garantindo reprodutibilidade exata sem randomização irrestrita.
  - Barreiras rígidas não contornáveis: apenas partição `TRAIN`, apenas configurações `accepted && matchedPairAccepted`, apenas `properSymmetryOrder == 1` e `meshCorrespondencePassed == true`.
  - Controle de exposição na sessão: `usedStimulusIds` compartilhado entre tutorial (`9` casos) e as 5 construções (`50` trials) impede repetição de identidades geométricas ao longo de toda a sessão.
  - **Limitação da política temporária:** não realiza adaptação por desempenho, calibração IRT/Elo nem reordenação dinâmica; tais mecanismos permanecem no backlog oficial.
- **Tutorial visual (`TutorialController.cs` e `TutorialView.cs`):**
  - Todos os 9 casos (6 demonstrações passivas alternadas, 1 guiada compatível, 1 guiada incompatível e 1 prática independente) utilizam configurações `N1` aprovadas do pool `TRAIN` (preferindo `refPresetIndex == 0` e maior visibilidade mínima por cubo).
  - Rotações aplicam `Quaternion.AngleAxis(angle, axis) * ReferenceInitialPose → ReferenceInitialPose`, garantindo equivalência geométrica exata em `MATCH`, reflexão autêntica em `NON_MATCH`, identidade exata entre a cópia no balão de pensamento e `PEÇA`, e restauração da orientação original antes da resposta.
  - Todas as respostas do tutorial permanecem estritamente fora da telemetria, pontuação e progressão.
- **Ilustrações narrativas (`IntroCard1`–`IntroCard4`):**
  - Auditoria visual confirmou que `IntroCard2_VillagersPiecesRevised.png`, `IntroCard3_ComparePieces.png` e `IntroCard4_MentalRotationCard3Match.png` já retratam policubos azul-ardósia com fronteiras nítidas coerentes com a família Shepard–Metzler aprovada.
  - A malha 3D isolada `Assets/Data/Tutorial/NarrativeIntroModel_L4.asset` exibida no balão de pensamento da Carta 4 foi regerada com winding CW estritamente externo e conectada a `Mat_E3_SlateBlueRefined.mat`, alinhando visualmente a peça 3D giratória às peças ilustradas sobre a mesa.

---

## 4. Contrato de Telemetria JSON v1.0 (Extensão Aditiva Retrocompatível)

A auditoria do contrato anterior (`schema_version = "1.0"`) constatou que os campos anteriores (`model_id` inteiro, `condition`, `rotation_angle_degrees`, `rotation_axis`) eram **insuficientes** para reconstruir univocamente uma configuração do banco E4, pois não identificavam `stimulus_id`, versão do catálogo, orientação inicial de referência (`R0..R3`) nem disparidade geodésica efetiva (`135°` para rotação nominal `225°`).

Foram preservados **100% dos campos, tipos e semânticas existentes** (`schema_version = "1.0"`, `trial_id`, `model_id`, `condition`, `rotation_angle_degrees`, `rotation_axis`, `expected_answer`, `attempts`, `response_time_ms`, pontuação, `paused_duration_ms`, `status`), adicionando **6 campos estritamente aditivos e retrocompatíveis** em `TelemetryTrialRecord` (documentados também em `Documentation/TrialTelemetry.md`):

| Campo Aditivo (`schema_version = "1.0"`) | Tipo | Justificativa Científica / Reprodutibilidade |
| :--- | :---: | :--- |
| `stimulus_catalog_version` | `string` | Identifica a versão exata do banco (`e4-bank-1.0.0`). |
| `stimulus_id` | `string` | ID estável baseado no hash da geometria canônica (`SM_C07_E277F4`). |
| `presentation_config_id` | `string` | Identifica univocamente o par validado (`SM_C07_E277F4_NON_MATCH_Y_045_R0`). |
| `reference_orientation_preset` | `int` | Índice `0..3` da orientação inicial neutra da referência (`R0..R3`). |
| `effective_disparity_degrees` | `float` | Disparidade geodésica principal em $SO(3)$ (distingue `225°` nominal de `135°` efetiva). |
| `provisional_complexity_level` | `int` | Nível estrutural provisório (`1..5`, engenharia — não calibrado psicometricamente). |

Nenhum dado pessoal ou identificador fora da tarefa científica foi introduzido. A medição de RT (`Time.realtimeSinceStartupAsDouble` + `WaitForEndOfFrame`), pausas, interrupções e gravação atômica permaneceram inalteradas.

---

## 5. Validação, Performance e Comparação de Custo em Execução

- **Regressões automatizadas (100% aprovadas):**
  - `KingdomValidation.Run`: **PASS — 922 checks** (`Exit=0`).
  - `TrialTelemetryChecks.RunStorage` e `TrialTelemetryChecks.RunPlay`: **PASS** (`Exit=0`), validando inclusive os 6 campos aditivos de proveniência E4/E5.
  - `VillageInteractionChecks.Run`: **PASS** (`Exit=0`).
  - `PlayModeFlowChecks.Run`: **PASS (97 verificações)** — percurso completo do menu, tutorial, 50 trials, 5 construções, observatório, vila final e reinício.
  - NUnit `EditMode`: **31/31 passaram** (`failed=0`).
  - NUnit `PlayMode`: **35/35 executados passaram** (`failed=0`, 2 pré-existentes ignorados), incluindo `E5ProductionIntegration_AllTrialsAndTutorials_UseApprovedE4TrainBankWithZeroHeldoutOrRejectedLeakage`.
- **Performance e tamanho do build Windows x64 (`MeuPequenoReino.exe`):**
  - **Resolução da sessão (`ResolveSessionTrials`, 59 trials sobre banco de 266 identidades):** média de **`16,02 ms/sessão`** (executada **uma única vez** em `StartSession()`, antes da abertura do primeiro trial — **zero carregamento ou instanciação de malhas após início da medição de RT**).
  - **Execução no Windows Player (`1280×720`):** boot limpo (`LaunchedCleanly=True`), WorkingSet de **`185,9 MB`**, **`0` erros** no `Player.log`.
  - **Tamanho total do build Windows x64:** **`129,06 MB`** (contendo todas as `532` malhas do banco E4, vila, oficina e aldeões modulares).
  - **Pegada no repositório (`Assets/Data/StimulusBank/`):** `12,71 MB` em YAML/JSON (não LFS conforme `.gitattributes`).

---

## 6. Limitações Científicas e Técnicas Remanescentes

1. Os 5 níveis estruturais (`N1–N5`) e os limiares da triagem perceptual continuam sendo **hipóteses provisórias de engenharia** — exigem validação empírica com crianças (acurácia e TR piloto) antes de qualquer calibração psicométrica ou ativação de algoritmo adaptativo.
2. O contrato de telemetria estendido aditivamente permanece em `schema_version = "1.0"`; caso a coordenação científica deseje exigir os 6 novos campos como obrigatórios em parsers externos, recomenda-se futura revisão formal de versão (`1.1`) acompanhada de atualização do SGDD.
3. O fluxo completo interativo no Windows Player com entrada física humana (teclado/mouse do menu à vila concluída) deve ser confirmado manualmente por Gabriel no executável entregue antes da publicação/merge.
