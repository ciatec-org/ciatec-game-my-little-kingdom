# Meu Pequeno Reino — Registro Técnico Consolidado do Redesign da Interface de Trials e Tutorial (Refinamentos 1–7)

- **Data:** 2026-12-17
- **Repositório:** `ciatec-org/ciatec-game-my-little-kingdom`
- **Branch:** `feature/trial-ui-redesign` (baseada no commit `6449072b719f0330084b05c8a41d0cb8ce67e044` do PR #593; `origin/develop` em `8c31c3e8a0223aae08f6bc2f5f29b79e39ecb0e3`)
- **Engine:** Unity `6000.3.25f1`, URP `17.3.0`, Input System `1.20.0` (exclusivamente)
- **Status:** Aprovado visual e interativamente por Gabriel (Refinamentos 1–7 completos); pendente de merge do PR #593 em `develop`, autorização explícita de PR e revisão pedagógica/científica formal.

---

## 1. Comportamento final implementado

1. **Menu Principal (acessibilidade por teclado):**
   - Navegação vertical (`Setas Cima/Baixo`, `W/S`) e confirmação (`Enter`, `Numpad Enter`, `Space`) nos controles habilitados (`Novo jogo`, `Sair`), pulando ações desabilitadas.
   - Recuperação de foco após clique no fundo (`Assets/Scenes/Kingdom.unity`: `m_DeselectOnBackgroundClick = 0` + `UIKeyboardNavigator`), prevenção de envios duplicados e bloqueio de teclas mantidas pressionadas após transições.
2. **Introdução narrativa visual independente de leitura (4 cartões + Etapa 5 in-engine):**
   - **Cartão 1:** casa medieval em construção (`IntroCard1_BuildHouse.png`).
   - **Cartão 2:** aldeões carregando peças geométricas policúbicas 3D (`IntroCard2_VillagersPiecesRevised.png`).
   - **Cartão 3:** referência geométrica estática de 4 cubos em L sobre pergaminho (`IntroCard3_ComparePieces.png`).
   - **Cartão 4:** rotação mental rígida contínua da peça L exata de 4 cubos isolada (`IntroCard4_MentalRotationCard3Match.png` + `Assets/Data/Tutorial/NarrativeIntroModel_L4.asset`, `modelId = -1`, coordenadas `(0,0,0), (1,0,0), (2,0,0), (2,1,0)`), com ciclo: espera estacionária `1.5 s` (`-14°`) → rotação própria rígida `2.4 s` (`+30°`) → confirmação calma `1.6 s` + `✓` verde. Peças físicas na mesa permanecem 100% estáticas.
   - **Etapa 5 (in-engine na oficina real — `TutorialController.Stage.WorkshopIntro`):** executada diretamente na hierarquia ativa de `ui.tutorialFirst` (`TutorialRotation.prefab`), sem cena duplicada nem sistema paralelo de NPCs: estabelecimento da oficina vazia (`0.45 s`) → entrada dos aldeões em fila indiana pela porta de pedra (`1.05 s`) → aproximação do primeiro aldeão ao balcão (`1.08 s`) → fade-in suave de `StimuliRow` na posição definitiva (`0.45 s`) → handoff contínuo para `PassiveDemonstrations`, preservando exatamente as mesmas identidades FIFO e o mesmo cenário. Avançável a qualquer momento por mouse ou teclado (`Enter`/`Space`, com guarda contra tecla mantida).
3. **Tutorial passivo e guiado não verbal (`TutorialController`, `TutorialView`, `TutorialSpotlightOverlay`, `TutorialInputDemoOverlay`):**
   - **Tela 1 — Demonstrações passivas:** 6 casos alternados (`MATCH`, `NON_MATCH` ×3) usando modelos quirais existentes sem alteração; botão dourado de avanço desbloqueia somente após 1 caso compatível completo + 1 incompatível completo com foco de janela íntegro.
   - **Tela 2 — Treino guiado (1 compatível + 1 incompatível) com balão de pensamento expansível:**
     - Painéis físicos `MODELO` e `PEÇA` permanecem **100% estacionários** (`0,0000 px` de deslocamento/escala).
     - Balão de pensamento na região superior central com corpo separado da cauda apontando para `PEÇA`: compacto `268×206` (`CloudBody 268×178` + cauda `28 px`), modelo imaginado `150×150` centralizado exatamente em `(0,0)` de `CloudBody` (excluindo a cauda).
     - **Fase A (`ShowThoughtBubble` `0.28 s` → `RecognitionHold` `1.50 s`):** cópia imaginada da `PEÇA` estacionária na pose inicial (`0°` de rotação após `alpha == 1.0`).
     - **Fase B (`RotateDemonstration` `2.20 s` + `0.40 s`):** rotação rígida própria apenas da cópia imaginada; `MODELO` e `PEÇA` físicos imóveis.
     - **Fase C (`ExpandForComparison` `0.45 s` → `CompareObservation` `1.00 s`):** expansão horizontal suave para `440×206` (`CompactCloud` → `WideCloud`, cauda direita não esticada acompanhando `x = +92 → +132`), introduzindo a cópia imaginada exata do `MODELO` físico à esquerda (`x = -128`, `150×150`) e mantendo o candidato rotacionado à direita (`x = +128`, `150×150`), observáveis lado a lado sem símbolo de resultado.
     - **Fase D (`ShowResult` `1.50 s`):** exibição calma no centro (`64×64`) de `✓` verde (`MATCH`) ou `X` vermelho (`NON_MATCH`), comunicando compatibilidade geométrica sem texto, flashes ou efeitos punitivos.
     - **Fase E (`RestoreOrientation` fade-out `0.22 s` + `0.70 s` → `AwaitGuidedResponse`):** limpeza completa do balão e desativação do rig de câmera de referência (`OnDisable()`), spotlight exclusivo no botão correspondente (`✓` à direita para `MATCH`; `X` à esquerda para `NON_MATCH`) + demonstrações visuais calmas de mouse (cursor dourado) e teclado (`←`, `→`, `Enter`), nunca enviando resposta automaticamente.
   - **Prática independente:** sem spotlight, sem balão de pensamento, sem auto-rotação, ambos os botões habilitados, política não punitiva de repetição (ícone âmbar neutro de tentar novamente) e transição ao fluxo experimental sem contaminação.
4. **Interface de trials experimentais (`Trial.prefab`, `TrialView`, `TrialController`, `TrialEnvironmentController`, `TrialVillagerQueueView`, `CharacterPortrait`):**
   - Interior medieval em pixel art (`WorkshopInterior.png`, porta de pedra com camada frontal `WorkshopDoorwayForeground.png`, janela dinâmica sincronizada ao ciclo de 600 s de `GalleryLightingCycle`, balcão e aldeões em escala `130%`).
   - Cabeçalhos textuais e frases redundantes removidos; apenas os rótulos `MODELO` e `PEÇA` permanecem visíveis.
   - Botões somente iconográficos (`440×150` em `1600×900`, `X` vermelho à esquerda = `NAO_SERVE`, `✓` verde à direita = `SERVE`), foco neutro inicial, navegação por teclado (`←`/`→`/`Enter`/`Space`) e suporte completo a mouse com cursores dourados.
   - Fila narrativa contínua em fila indiana com pool limitado e identidades FIFO persistentes (`VillagerAppearance`), desacopladas de estímulos restantes, `modelId`, condição, pontuação ou streak; ciclo `DepartedHidden` garantindo zero reaparição de 1 frame na saída.
   - Indicadores circulares de progresso vinculados ao contrato da construção (`requiredPieces`), sem avanço em erro e congelados antes da revelação do estímulo.
   - Feedback experimental não verbal (`✓` verde no acerto, seta âmbar neutra no erro).
   - Retorno à vila substituído por ícone de castelo minimalista e restrito antes da conclusão da primeira construção (`restrictVillageBeforeFirstCompletion = true`).
   - Congelamento ambiental/decorativo estrito antes da revelação do estímulo experimental (`preRevealStabilizationSeconds = 0.15 s`), sem saltos (catch-up) ao retomar.

---

## 2. Arquitetura e componentes afetados

- **Scripts novos (7 + 1 shader + 1 suíte PlayMode):**
  - `Assets/Scripts/Characters/VillagerAppearance.cs`
  - `Assets/Scripts/Characters/TrialVillagerQueueView.cs`
  - `Assets/Scripts/Trials/TrialEnvironmentController.cs`
  - `Assets/Scripts/UI/NarrativeIntroView.cs`
  - `Assets/Scripts/UI/TutorialSpotlightOverlay.cs`
  - `Assets/Scripts/UI/TutorialInputDemoOverlay.cs`
  - `Assets/Scripts/UI/UIKeyboardNavigator.cs`
  - `Assets/Shaders/TutorialSpotlight.shader`
  - `Assets/Tests/PlayMode/TrialRefinement2PlayModeTests.cs`
- **Scripts modificados (15):**
  - `Assets/Scripts/Characters/CharacterPortrait.cs`, `Assets/Scripts/Core/GameApplication.cs`, `Assets/Scripts/Gallery/GalleryLightingCycle.cs`, `Assets/Scripts/Trials/TrialController.cs`, `Assets/Scripts/Tutorial/TutorialController.cs`, `Assets/Scripts/UI/AccessibleButton.cs`, `Assets/Scripts/UI/GameUI.cs`, `Assets/Scripts/UI/MenuView.cs`, `Assets/Scripts/UI/TrialView.cs`, `Assets/Scripts/UI/TutorialView.cs`, `Assets/Scripts/UI/VillageDayNightClock.cs`, `Assets/Scripts/Village/VillageWorld.cs`, `Assets/Scripts/Editor/PlayModeFlowChecks.cs`, `Assets/Scripts/Editor/TrialTelemetryChecks.cs`, `Assets/Tests/PlayMode/FirstTrialSmokeTests.cs`.
- **Prefabs, cena e dado isolado de tutorial:**
  - `Assets/Prefabs/UI/Menu.prefab`, `Trial.prefab`, `TutorialRotation.prefab`, `TutorialReflection.prefab`.
  - `Assets/Scenes/Kingdom.unity` (1 linha: `m_DeselectOnBackgroundClick: 1 → 0`).
  - `Assets/Data/Tutorial/NarrativeIntroModel_L4.asset` (`modelId = -1`, isolado do catálogo experimental).

---

## 3. Salvaguardas científicas verificadas

- **Catálogo experimental intacto:** `Assets/Data/Kingdom.asset` e todos os 50 estímulos em `Assets/Data/Models/` não possuem nenhuma alteração. IDs, geometrias, eixos/ângulos, espelhamento, gabaritos e ordem preservados e validados por `KingdomValidation` (809 verificações).
- **Medição de RT e telemetria v1.0 intactas:** `Assets/Scripts/Core/GameSession.cs`, `ScoringRules.cs` e `Assets/Scripts/Telemetry/*` não foram modificados. `TrialController` mantém `Time.realtimeSinceStartupAsDouble`, início do RT após primeiro frame renderizado, registro de todas as tentativas brutas, pausas, timeout ativo, interrupções técnicas e persistência JSON atômica.
- **Isolamento do tutorial e introdução:** introdução narrativa (Cartões 1–4 + Etapa 5), demonstrações passivas, treino guiado e prática independente não geram tentativas experimentais, RT medido, pontos, streaks nem progresso de construção.
- **Integridade geométrica da comparação mental:** modelos imaginados usam exclusivamente `referenceMesh` / `mirroredMesh` reais dos `TrialModel` com `localScale == Vector3.one` (zero escala negativa, reflexão artificial, morphing ou substituição de malha).

---

## 4. Matriz consolidada de conflitos Agile e requisitos SGDD/ABD

| Área / Requisito oficial | Issues / Tasks ABD | Seções SGDD | Classificação | Observação consolidada |
| --- | --- | --- | --- | --- |
| Catálogo de 50 estímulos, condições de rotação/espelhamento, RT, telemetria JSON v1.0, pontuação e streak | `T-02.1.2`–`T-02.1.4`, `T-02.4.3`, `T-02.4.4`, `T-04.1.1` | §4.1, §4.2.1–§4.2.4, §11 | **Independente** | 100% preservado sem alteração de contrato. |
| Layout responsivo, dimensões mínimas de botões (`≥ 380×150` em `1600×900`, `440×150` mantido) e navegação por teclado | `T-04.2.1`, `T-04.2.2` | §10.1–§10.3 | **Conflito direto (apresentação)** | Dimensões (`440×150`) e teclado preservados, mas rótulos textuais `SERVE`/`NÃO SERVE` foram removidos (somente ícones) e as posições invertidas (`X` à esquerda / `✓` à direita). Sujeito a revisão científica formal quanto à equivalência experimental. |
| Feedback visual de resposta e frases curtas de explicação | `#458`, `#461`, `T-02.4.1`, `T-02.4.2`, `T-05.1.5` | §4.2, §9.2–§9.3 | **Sobreposição parcial / Conflito direto** | Substituição do banner textual por ícones não verbais calmos (`✓` verde e seta âmbar neutra), mantendo `feedback_shown` e sem punição; diverge das 4 falas textuais em rodízio (`T-05.1.5`). |
| Apresentação dos aldeões, fila narrativa e congelamento ambiental em `TRIAL_ACTIVE` | `#465`, `#466`, `T-05.1.6`, `T-05.2.3` | §7.2–§7.3, §9.3 | **Sobreposição parcial** | Fila FIFO contínua em 130% desacoplada de `modelId`/condição e congelamento antes da revelação (`0,15 s` de estabilização). |
| Tutorial em 5 passos com texto curto, narração sintética, botão "pular" e rotação manual (`TrainingRotator`) | `#547`–`#552`, `US-08.1`, `T-08.1.1`–`T-08.1.5` | §4.4, §9.2–§9.3 | **Conflito direto** | Substitui o tutorial textual/narrado e descarta rotação manual física (`TrainingRotator`) por introdução narrativa visual (4 cartões + Etapa 5 in-engine), demonstrações passivas (6 casos) e treino guiado com balão de rotação e comparação mental + prática independente. |
| Acesso à vila bloqueado antes da conclusão da primeira obra | `T-04.1.1`, `LG-Gab-05` | §5.1, §10.3 | **Sobreposição parcial** | Restringe retorno à vila durante a primeira construção (`restrictVillageBeforeFirstCompletion = true`); preservado integralmente a partir da conclusão da primeira obra. |
| Microtutoriais contextuais na vila, Grande Livro e Configurações | `T-05.1.1`–`T-05.1.4`, `T-08.1.6`–`T-08.1.7` | §4.4, §5.2 | **Independente (fora de escopo)** | Reservados para etapas futuras do roadmap. |

---

## 5. Procedência de assets artísticos (`Assets/Art/Converted/UI/TrialUI/`)

Todos os 36 assets ativos em `Assets/Art/Converted/UI/TrialUI/` são sprites originais em pixel art produzidos via ferramenta artística de geração/edição ou derivados diretos (recorte/espelhamento) desses originais aprovados (sem arte final procedural), importados com `FilterMode.Point`, `Uncompressed`, `32 PPU`, `mipmapEnabled = false` e transparência limpa:

- **Ambiente da oficina e janela dinâmica (9):** `WorkshopInterior.png`, `WorkshopDoorwayForeground.png`, `TrialWoodenCounter.png`, `WindowSun.png`, `WindowMoon.png`, `WindowClouds.png`, `WindowStars.png`, `WindowShootingStar.png`, `VillagerLowerBodyParts.png`.
- **Molduras, botões, feedback, progresso e spotlight (14):** `TrialStimulusFrame.png`, `TrialSpeechPanel.png`, `TrialButtonServeNormal.png`, `TrialButtonServeHover.png`, `TrialButtonRejectNormal.png`, `TrialButtonRejectHover.png`, `TrialButtonNeutralNormal.png`, `TrialButtonDisabled.png`, `TrialProgressEmpty.png`, `TrialProgressFilled.png`, `IconRetryNeutral.png`, `IconReturnToVillageCastle.png`, `IconTutorialAdvanceArrow.png`, `TutorialSpotlightMat.mat`.
- **Introdução narrativa (4 cartões ativos):** `IntroCard1_BuildHouse.png`, `IntroCard2_VillagersPiecesRevised.png`, `IntroCard3_ComparePieces.png`, `IntroCard4_MentalRotationCard3Match.png`.
- **Tutorial guiado — balão expansível e teclas (9):** `TutorialThoughtBubbleCloudCompact.png`, `TutorialThoughtBubbleCloudWide.png`, `TutorialThoughtBubbleTailRight.png`, `KeyLeftNormal.png`, `KeyLeftPressed.png`, `KeyRightNormal.png`, `KeyRightPressed.png`, `KeyEnterNormal.png`, `KeyEnterPressed.png`.
- **Histórico arquivado fora da árvore Git (8 PNGs não referenciados + `.meta` e `SHA256SUMS.txt`):** `IntroCard2_VillagersHelp.png`, `IntroCard4_ImagineRotation.png`, `IntroCard5_UnderstandMentalRotation.png`, `IntroCard5_WorkshopArrivalActual.png`, `IntroCard6_ArriveAtWorkshop.png`, `TutorialThoughtBubble.png`, `TutorialThoughtBubbleDown.png`, `TutorialThoughtBubbleRight.png`.

---

## 6. Validação executada e limitações conhecidas

- **Regressão Unity (executada após a versão final):**
  - `KingdomValidation.Run`: **PASS (809 verificações)** (`exit=0`)
  - `TrialTelemetryChecks.RunStorage` e `RunPlay`: **PASS** (`exit=0`)
  - `VillageInteractionChecks.Run` e `PlayModeFlowChecks.Run`: **PASS** (`exit=0`)
  - NUnit `EditMode`: **31/31 PASS** (`0` falhas, `0` ignorados)
  - NUnit `PlayMode` (modo gráfico): **17/17 executáveis PASS** (`15/15` do projeto + `2/2` integração InputSystem; `0` falhas; `2` testes nativos de mouse do pacote InputSystem ignorados)
  - Build Windows x64 + smoke test: `ExitCode=0`, `LaunchedCleanly=True`, `PlayerLogErrorLines=0`
  - Auditorias visuais e de invariância (`1024×768` a `1920×1080`): `MaxPanelDeltaPx = 0.0000 px` em `823` frames; `0` violações de reaparição/FIFO em `195` frames.
- **Limitações conhecidas:**
  - A aprovação visual e interativa não substitui validação pedagógica com crianças nem validação científica formal (especialmente para inversão dos botões `X`/`✓`, tempos provisórios do tutorial e precisão experimental do RT em ms).
  - Atualização abrangente do `SGDD-1-Gabriel.md` adiada para o encerramento do roadmap experimental.
  - Redesign dos sprites de aldeões planejado para a etapa experimental subsequente (`feature/villager-asset-redesign`).
