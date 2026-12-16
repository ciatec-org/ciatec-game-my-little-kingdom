# Integração da vila autoral

A composição do jogo vem de `Assets/Scenes/VillageAuthoring.unity`. `Kingdom.unity` carrega `Village.unity`, que contém as placas interativas do jogo, e a cena autoral, que contém o mapa, as duas fases, os atores, as animações e a iluminação. O protótipo G3 continua disponível para a regressão de migração do Editor da Vila. O build inclui a cena autoral. O worktree foi reconciliado com `develop` em `c93bcb7`.

## Fluxo em execução

- O menu mostra a fase Concluída, com câmera fixa no centro definido pela autoria, enquadramento adaptado à proporção da tela, vinheta e um ciclo visual de 40 segundos, independente do ciclo jogável de 600 segundos. Cada período de luz dura cerca de 10 segundos e usa a transição e os emissores existentes. Durante o menu, as placas do jogo ficam inativas. O Editor da Vila mantém seus próprios atalhos em modo de prévia.
- A vila jogável usa a fase Inicial ao longo da sessão. As cinco obras de `KingdomDefinition` continuam a usar as regras existentes de `GameSession`. A arte liberada de cada obra substitui a reserva correspondente, no mesmo ponto de ancoragem. As demais reservas, a infraestrutura e o cenário mantêm a composição Inicial mesmo após a última obra.
- O mapa usa arraste, WASD, roda e teclas +/−. A câmera respeita os limites de `VillagePrototype` e fica bloqueada durante a revelação de uma obra. As luzes reaproveitam o ciclo autoral de 600 s, com origem na primeira entrada jogável da sessão. A volta de um ensaio retoma a fase visual correspondente ao tempo decorrido.
- Moradores seguem o grafo das vias autorais, respeitando a ocupação e as conexões nos dois sentidos. Animais percorrem terra externa fora de vias, praça, tabuleiro e áreas ocupadas. As rotas incompatíveis com a fase são reconstruídas em memória. Reaproveitam-se as animações e luzes da própria autoria.

## Identificadores para manutenção

Cada placa serializa `lotId`. O `BuildingDefinition.id` identifica a obra na regra de jogo e `VillagePlacement.StableId` identifica o lote na autoria, independentemente da posição. Preserve os dois ao editar o mapa ou projetar um formato de save.

| Obra | Identificador da autoria |
| --- | --- |
| Observatório | `g4-Observatory` |
| Museu | `g4-Museum` |
| Ferraria | `g4-Forge` |
| Ponte | `ponte` |
| Moinho | `g4-Mill` |

Na vila jogável, o rio fica sem a Ponte no início da sessão. A placa de construção fica no acesso seco da margem interna. A conclusão ativa a Ponte autoral e inclui seu tabuleiro na navegação dos moradores. Na margem interna da Inicial, o grafo liga a rampa à via por uma célula seca livre. O Tilemap mantém o traçado salvo. O Moinho conserva seu pré-requisito. No menu, a Ponte já aparece como parte da composição Concluída.

## Auditoria da composição salva

A auditoria usou o Unity 6000.3.25f1. As sobreposições abaixo são achados sobre a autoria manual e ficam disponíveis para revisão visual.

| Verificação | Inicial | Concluída |
| --- | --- | --- |
| Vias pintadas sobre células de ocupação | 4 | 58 |
| Entradas sem ligação direta a via ou praça | 4 | 5 |
| Componentes do grafo de vias, incluindo o tabuleiro | 6, de 9 a 30 células | 5, de 1 a 140 células |
| Moradores com rota reconstruível | 8 de 8 | 25 de 25 |
| Animais com rota autoral válida | 12 de 12 | 12 de 12 |

Entre as obras do jogo, Museu, Ferraria e Observatório não têm ligação direta na fase Inicial. Na Concluída, a Ferraria continua sem ligação direta. A ponte tem cinco células declaradas de tabuleiro, quatro sobre água. No grafo final da Inicial, ela conecta dois componentes antes separados, de 20 e 30 células, com um contato seco em cada margem. A análise espacial usa a grade e a ocupação lógica. A cena não define colisores físicos 2D ou 3D.

O ensaio estático de oclusão marcou oito silhuetas da fase Concluída abaixo do limite de 90% de área visível, inclusive a Ferraria atrás da macieira (88,2%) e uma casa de pedra atrás do Castelo (71,8%). Uma casa da Inicial não foi medida pelo rasterizador. A amostragem dos mecanismos em 189 poses ao longo de 47 s encontrou zero interseções de caixas projetadas com outras ocupações na Inicial e três candidatas na Concluída. São a animação da Ferraria sobre a projeção do Castelo, a do Parque sobre uma casa rústica e uma crista de água sobre a projeção do Moinho. As caixas projetadas incluem áreas transparentes e sobreposição por profundidade. A revisão visual de Gabriel pode decidir se algum desses casos exige intervenção.

A passagem da Ponte foi conferida na grade nas duas margens. A revisão artística do alinhamento de todo o perímetro permanece visual. A prévia dos quatro períodos usa os SpriteRenderers emissores e os clarões de chão existentes, com as referências vazias ignoradas na cache em execução.

## Verificação e revisão

`KingdomValidation` cobre a resolução de referências, a correspondência obra–lote e a abertura do tabuleiro no grafo. `PlayModeFlowChecks` e `VillageInteractionChecks` exercitam o fluxo do jogo, as placas e o Input System. `TrialTelemetryChecks` usa dados sintéticos. `VillageAuthoringChecks` trabalha em uma cópia da cena para verificar ações de autoria e persistência sem mudar a composição.

O rascunho #586 registra o protótipo espacial experimental. Após a aprovação local, a revisão da integração deve partir de `develop` e incluir o fluxo jogável e o menu. O PR #590 entrou em `develop` durante a validação. A versão local combina o `ScoringConfig` do upstream com a abertura da telemetria em Novo jogo. As tentativas, os trials e o esquema JSON permanecem no contrato existente.

## Resultado dos testes locais

- Na base `c93bcb7`, o Unity 6000.3.25f1 passou 808 checagens semânticas, 31/31 EditMode, 5/5 testes de primeiro trial no Play Mode e 10 verificações de armazenamento e 28 de jogo em `TrialTelemetryChecks`.
- O fluxo gráfico passou 87 checagens e a interação da vila passou 11, incluindo arraste e roda do mouse sintetizados pelo Input System. Esses dois validadores correram na base anterior ao avanço do upstream. O percurso no Windows Player foi repetido na base `c93bcb7`.
- O Editor da Vila passou a prévia gráfica e o ensaio de edição por fase, com verificação de Undo/Redo e reabertura. O hash da cena autoral coincidiu com o checkpoint até a correção aprovada da estrada. Essa correção afetou apenas o Tilemap da via inicial.
- O Windows Player foi compilado e aberto sem instrumentação. A compilação separada de teste produziu capturas nas três resoluções do menu e nove clipes, incluindo as quatro condições de iluminação. O JSON sintético registrou 50 estímulos concluídos na configuração aprovada, 51 respostas brutas, uma resposta incorreta e a pausa. Os campos de pontuação vieram do upstream.
- Gabriel aprovou manualmente a composição, a integração funcional e os refinamentos finais do menu no Windows Player. A validação científica permanece pendente.

## Ajustes após revisão visual

A câmera do menu desloca o centro 1,25 unidade para a esquerda e 0,4 unidade para cima, apresentando a vila mais abaixo e à direita. A escala mantém a fórmula anterior para cada proporção. Na fase Inicial, duas células de terra em (7, 7) e (8, 7) unem o ramal a leste do Castelo à via inferior, com conexões recíprocas e junção automática. A fase Concluída já liga esses pontos pelo pavimento.

Fazenda, Laboratório, Parque de Diversões e Mercado têm arte ou reservas no cenário autoral e ainda não estão cadastrados como obras jogáveis em `KingdomDefinition`. O Moinho está cadastrado e sua disponibilidade depende da conclusão da Ponte.

O selo CIATec abre a organização no GitHub pelo navegador padrão. A navegação por teclado alcança o selo a partir de Sair e mostra seu contorno de foco. Os dois cursores dourados usam texturas de 32 × 32 pixels, amostragem Point e hotspots (3, 2) e (11, 2). Mão indica Novo jogo, Sair e o selo CIATec. Ao sair do menu, volta o cursor padrão do sistema.

## Validação dos refinamentos finais

No Unity 6000.3.25f1, passaram 808 checagens de `KingdomValidation` e 31 de 31 testes EditMode. O Windows Player foi compilado com zero erros e avisos. A compilação de validação conferiu o menu a 1024 × 768, 1280 × 720 e 1600 × 900, gravou um ciclo completo de iluminação e verificou o foco do selo CIATec, os hotspots dos cursores e a restauração do cursor do sistema ao iniciar o tutorial. No executável de entrega, clicar no selo abriu o navegador padrão e o jogo continuou no menu. Os arquivos de captura e os builds foram mantidos localmente.

O PR de integração sucede o protótipo do #586. Preserva a cena experimental G3 e suas ferramentas para reprodução e regressão. O menu e o jogo usam a composição posterior, mantida em `VillageAuthoring.unity`.
