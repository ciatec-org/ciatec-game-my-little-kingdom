# Telemetria local dos trials

Cada sessão de jogo produz um arquivo JSON UTF-8 com a versão do esquema **2.0** (para novas sessões integradas ao banco `e4-bank-1.0.0`; arquivos históricos gravados em **1.0** permanecem inalterados), os estímulos apresentados em ordem e as respostas aceitas pelo jogo. Os IDs são GUIDs aleatórios de uso local. O arquivo contém dados da tarefa, como a condição, a resposta e o tempo, sem identificação do jogador ou do dispositivo.

## Arquitetura

`GameApplication` cria um `TrialTelemetrySession` para cada `GameSession` e o entrega ao `TrialController`. O controlador comunica as apresentações, respostas, pausas e retomadas usando os dados do estímulo exibido e o resultado já calculado por `GameSession.IsCorrect`. O gabarito vem de `TrialDefinition.structuralMatch`, o mesmo campo usado para escolher a malha da candidata e julgar a resposta.

`TrialTelemetrySession` mantém o registro de sessão, as ocorrências e as tentativas em memória. `TrialTelemetryRecords.cs` define objetos de dados serializáveis, com campos simples e listas. `TrialTelemetryJsonStore` serializa esses objetos com `JsonUtility` e publica o arquivo local. O serviço observa o fluxo existente de jogo. Cada execução da aplicação e cada uso de **Reiniciar** começam uma nova sessão no menu. A demonstração do tutorial fica fora da lista `trials`.

## Local e gravação

O arquivo fica em `Application.persistentDataPath/Telemetry/session_<session_id>.json`. Nesta configuração Windows, `Application.persistentDataPath` corresponde a `C:\Users\<usuário>\AppData\LocalLow\DefaultCompany\MeuPequenoReino`. O jogo a cria na primeira gravação. Abra a pasta colando o caminho na barra do Explorador e abra um arquivo JSON com um editor de texto. O caminho base varia conforme a plataforma e as configurações de produto da Unity.

O jogo abre o arquivo de telemetria ao iniciar um novo jogo. O menu e o retorno ao menu após reiniciar não gravam sessões vazias. O jogo grava ao revelar um trial novo, a cada resposta aceita, ao retomar uma pausa explícita, ao interromper uma ocorrência e ao encerrar a sessão. A resposta correta e o estado `completed` entram juntos na mesma gravação. Uma ocorrência aberta também recebe `interrupted` se a aplicação for encerrada normalmente, o objeto da aplicação for destruído ou a sessão for reiniciada antes do acerto. A conclusão do reino encerra a coleta ao chegar à vila final.

Cada gravação escreve um temporário exclusivo na mesma pasta, fecha e publica o arquivo por movimentação na primeira gravação e por substituição nas seguintes. A publicação inicial recusa sobrescrever qualquer arquivo existente. Se uma gravação falhar, o Console registra o erro e a próxima gravação tenta publicar o estado em memória, incluindo eventos registrados desde a última gravação bem-sucedida. Uma falha abrupta pode deixar um temporário e perder eventos ainda em memória. O último JSON publicado permanece como estava, inclusive com `in_progress` se o trial estava ativo. A próxima execução cria outro arquivo sem tentar reparar ou reclassificar o anterior.

## Campos do JSON

| Objeto | Campo | Tipo e significado |
| --- | --- | --- |
| Sessão | `schema_version` | Texto. Versão do contrato local: **`2.0`** para novas sessões com `e4-bank-1.0.0` (era `1.0` no catálogo legado de 50 `TrialModel`). |
| Sessão | `session_id` | Texto. GUID aleatório da sessão, também usado no nome do arquivo. |
| Sessão | `game_version` | Texto. `Application.version`, configurado em Player Settings e atualmente `1.0`. |
| Sessão | `started_at_utc` | Texto. Instante de criação em UTC no formato ISO 8601, com sufixo `Z`. |
| Sessão | `trials` | Array de ocorrências, em ordem de apresentação. |
| Trial | `trial_id` | Texto. GUID aleatório da ocorrência, preservado em todas as tentativas e retomadas. |
| Trial | `trial_index` | Inteiro. Posição da ocorrência na sessão a partir de 1, contínua entre construções. |
| Trial | `building_id` | Texto. ID da construção em `BuildingDefinition.id`. |
| Trial | `candidate_index` | Inteiro. Posição do estímulo na sequência fixa da construção, a partir de 0, conforme `GameSession.CandidateIndex` na revelação. |
| Trial | `started_at_utc` | Texto. Instante em UTC em que a telemetria abre a ocorrência, na revelação, antes de ativar os modelos. |
| Trial | `ended_at_utc` | Texto. Instante em UTC em que a telemetria fecha a ocorrência por acerto ou interrupção detectada. String vazia (`""`) enquanto `in_progress`. |
| Trial | `model_id` | Inteiro. **Mudança semântica em `2.0`:** em `1.0` referenciava o ID fixo (`0..49`) dos 50 `TrialModel` legados; em **`2.0`** referencia o índice (`LegacyModelIndex`, base `0..265`) da identidade geométrica dentro de `e4-bank-1.0.0` (ou `TrialModel.modelId` em fallback legado de testes isolados). |
| Trial | `condition` | Texto. `rotated` para a malha de referência rotacionada ou `mirrored_rotated` para a malha espelhada rotacionada. |
| Trial | `rotation_angle_degrees` | Número. Rotação nominal em graus, lida da definição do estímulo. |
| Trial | `rotation_axis` | Texto. `X`, `Y` ou `Z` para o eixo positivo configurado. Um eixo fora do esquema produz aviso no Console e campo vazio. |
| Trial | `expected_answer` | Texto. `SERVE` ou `NAO_SERVE` conforme o gabarito da definição. |
| Trial | `stimulus_catalog_version` | Texto (**provisório E5 — pendente de confirmação do orientador**). Versão do banco de estímulos (ex.: `e4-bank-1.0.0`); vazio em arquivos `1.0`. |
| Trial | `stimulus_id` | Texto (**provisório E5 — pendente de confirmação do orientador**). Identificador canônico estável da geometria (`SM_C07_E277F4`). |
| Trial | `presentation_config_id` | Texto (**provisório E5 — pendente de confirmação do orientador**). Identificador único da configuração validada (`SM_C07_E277F4_NON_MATCH_Y_045_R0`). |
| Trial | `reference_orientation_preset` | Inteiro (**provisório E5 — pendente de confirmação do orientador**). Índice `0..3` da orientação inicial neutra da referência (`R0..R3`). |
| Trial | `effective_disparity_degrees` | Número (**provisório E5 — pendente de confirmação do orientador**). Disparidade geodésica principal em $SO(3)$ (ex.: `135` para rotação nominal `225`). |
| Trial | `provisional_complexity_level` | Inteiro (**provisório E5 — pendente de confirmação do orientador**). Nível estrutural provisório (`1..5`, engenharia — não calibrado psicometricamente). |
| Trial | `attempts` | Array de respostas aceitas, em ordem. |
| Trial | `paused_duration_ms` | Inteiro. Tempo de pausa explícita acumulado nessa ocorrência, em milissegundos. |
| Trial | `status` | Texto. `in_progress` na revelação, `completed` no acerto ou `interrupted` no encerramento detectado de um trial ativo. |
| Tentativa | `attempt_index` | Inteiro. Posição da resposta dentro do trial a partir de 1. |
| Tentativa | `player_answer` | Texto. `SERVE` ou `NAO_SERVE`. |
| Tentativa | `is_correct` | Booleano. Resultado da avaliação feita pelo jogo para essa resposta. |
| Tentativa | `response_time_ms` | Inteiro. Tempo ativo medido para essa tentativa, em milissegundos. |
| Tentativa | `streak_before` | Inteiro. Acertos consecutivos na sessão antes da resposta aceita. |
| Tentativa | `streak_after` | Inteiro. Streak após a resposta. Soma 1 no acerto e zera no erro. |
| Tentativa | `base_points` | Inteiro. Base configurada na sessão, inclusive no erro. O padrão é 100. |
| Tentativa | `streak_multiplier` | Número. Fator aplicado ao acerto conforme a faixa da streak após a resposta. Zero no erro. |
| Tentativa | `points_earned` | Número. Produto da base pelo fator aplicado, sem arredondamento para inteiro. Zero no erro. |

Os horários de sessão e de ocorrência vêm do relógio do sistema, em ISO 8601 com sufixo `Z`. Erros e pausas voluntárias conservam `trial_id`, `trial_index`, `candidate_index` e `started_at_utc`. A reapresentação após interrupção mantém a posição na construção e cria outro `trial_id`, outro `trial_index` e uma nova leitura de `started_at_utc`. O fechamento é gravado junto com o estado terminal e as respostas já aceitas.

Os três campos anteriores (`candidate_index`, `ended_at_utc` e `paused_duration_ms`) foram adicionados ainda na evolução do esquema **1.0**. Arquivos anteriores continuam válidos, sem regravação. Leitores devem aceitar a ausência desses campos em arquivos antigos e ignorar chaves desconhecidas. A ausência de `candidate_index` significa valor desconhecido, pois `0` identifica a primeira peça. Ausência de `ended_at_utc` em um arquivo antigo também significa valor desconhecido. Em arquivos novos, o texto vazio indica uma ocorrência ainda aberta no último estado publicado.

A pontuação e a streak acompanham apenas respostas aceitas. A pausa e a retomada preservam a streak, assim como uma interrupção sem nova resposta. Uma nova sessão começa com streak e total de pontos zerados. O asset `ScoringConfig` ligado ao `GameApplication` fornece a base e os multiplicadores provisórios, lidos ao iniciar cada sessão. As faixas 1–2, 3–4, 5–7 e 8+ têm fatores padrão de 1,00, 1,25, 1,50 e 2,00.

Os cinco campos de pontuação foram adicionados ainda na versão `1.0`. Em arquivos anteriores, a ausência indica dado indisponível. Leitores devem distinguir a ausência de um zero registrado em uma resposta. O cálculo da pontuação independe do RT.

## Evolução do esquema (`1.0` → `2.0`) e status provisório dos campos E5

- **Motivo da promoção para `schema_version = "2.0"` (revisão do orientador no PR #604, 21/12/2026):** com a substituição do catálogo legado pelo banco `e4-bank-1.0.0`, o campo `model_id` mudou de significado semântico (deixou de apontar para os 50 `TrialModel` antigos e passou a indexar `ShepardMetzlerStimulusBank.identities` em base `0..265`). Incrementar a versão para `2.0` impede a mistura silenciosa entre sessões históricas (`1.0`) e sessões novas (`2.0`).
- **Imutabilidade histórica:** arquivos `1.0` já gravados no disco **nunca** são migrados, reescritos ou sobrescritos. Novos arquivos recebem `schema_version = "2.0"` e um novo `session_id` GUID.
- **Ambiguidade em aberto sobre os 6 campos aditivos E5:** o orientador aprovou o banco de estímulos e pediu para segurar campos novos de telemetria visando simplicidade do futuro backend (adiado para 2027), sem explicitar ainda se os 6 campos já introduzidos em E5 (`stimulus_catalog_version`, `stimulus_id`, `presentation_config_id`, `reference_orientation_preset`, `effective_disparity_degrees`, `provisional_complexity_level`) devem permanecer no esquema `2.0` ou ser removidos. Eles foram mantidos provisoriamente sem acréscimo de novos campos até esclarecimento formal:
  - **Implicações de mantê-los:** cada JSON `2.0` permite reconstruir diretamente o estímulo exato, o preset de referência (`R0..R3`) e a disparidade efetiva sem depender apenas de `model_id`, porém amplia a superfície de contrato a ser considerada no futuro backend.
  - **Implicações de removê-los:** reduz o payload e a superfície de contrato para o backend, mas torna a reconstrução do estímulo/preset (`R0..R3`) dependente de consulta local à tabela do banco `e4-bank-1.0.0` (e exige preservar `reference_orientation_preset` ou fixa-lo por `model_id` para não perder reprodutibilidade geométrica).

## Temporização e limites

Os horários UTC situam a ocorrência no calendário e podem refletir ajustes do relógio do sistema. O cálculo do RT e das pausas continua usando o relógio monotônico, com origem e limites próprios.

O controlador usa `Time.realtimeSinceStartupAsDouble` e mantém uma máquina `VALID` por ensaio experimental. As demonstrações do tutorial continuam fora da coleta. A origem do RT passou do callback de revelação para o fim do primeiro quadro em que a URP renderiza as duas câmeras dos estímulos e o canvas contém os controles habilitados. O controlador prepara os botões antes de desenhar o quadro e só aceita respostas depois de registrar a origem em `WaitForEndOfFrame`. O instante da resposta aceita em `TrialController.Answer` é capturado antes de feedback, logging e gravação. O tempo equivale à soma dos trechos ativos da tentativa, convertida em milissegundos e arredondada para o inteiro mais próximo.

Após um erro, a tentativa termina no instante da resposta aceita. O mesmo ensaio mantém o `trial_id` e as respostas já gravadas. Após o feedback de 1,2 s, a próxima tentativa usa uma nova origem no fim do quadro em que as decisões voltam a estar disponíveis.

Ao usar a opção de visitar a vila, o cronômetro preserva o trecho ativo anterior. O trecho seguinte começa no fim do quadro de retomada que atende aos mesmos critérios de renderização. `paused_duration_ms` soma os intervalos entre a pausa explícita aceita e o comando aceito de retomar. Se a sessão for encerrada durante uma pausa, soma o trecho até o encerramento. A preparação entre a retomada e a liberação fica fora do tempo da resposta e da pausa explícita. Em um fechamento abrupto durante uma pausa, apenas os intervalos já gravados ficam disponíveis.

O fim de quadro fornece um timestamp de software. A apresentação física no monitor, a latência de entrada, a perda de foco e a suspensão do sistema operacional ainda exigem validação experimental. Uma suspensão fora dos controles do jogo pode aparecer no relógio de tempo real. A gravação é síncrona e ocorre antes de abrir ou após fechar os trechos ativos. Em armazenamento lento ela pode atrasar a apresentação ou o feedback. Uma plataforma em que a substituição de arquivo falhar preserva o último arquivo e registra o erro no Console.

## Interrupção de uma ocorrência ativa

Uma perda de foco, um quadro acima de 100 ms, uma alteração nas dimensões da janela do jogo ou 75 s ativos sem resposta fecham imediatamente a janela de resposta. O controlador verifica essas condições em `Update` e antes de aceitar uma resposta ou a pausa. O callback de perda de foco fecha um ensaio ativo sem esperar o próximo quadro. As medidas do quadro são independentes de `timeScale` e incluem tanto o intervalo reportado pela Unity quanto o tempo já decorrido no quadro em que chega a entrada. O limiar de 100 ms é provisório.

`TrialTimeout.asset`, vinculado ao `TrialController` na cena Kingdom, define 45 s para a futura pergunta neutra e 75 s para a interrupção. A contagem começa na origem do RT da resposta corrente. Uma pausa voluntária conserva apenas o tempo ativo acumulado. Preparação, feedback e pausa ficam fora dessa contagem. Após um erro começa outra contagem, com o mesmo `trial_id`. Os 75 s ainda precisam de validação no piloto.

O controlador desabilita a entrada, cancela o trabalho de renderização pendente e grava a ocorrência como `interrupted`, com todas as respostas brutas já registradas. A sessão continua e, quando foco, quadro e tamanho da janela estiverem estáveis, a mesma peça reaparece com outro `trial_id` e outra origem de RT no fim de quadro. A reapresentação aguarda a liberação de clique ou confirmação que ainda esteja pressionada. Nenhuma resposta ou RT é criado pela interrupção. Preparação, feedback e pausa voluntária podem aguardar uma janela estável sem fechar a ocorrência. O JSON local (`1.0` e `2.0`) registra o fechamento da ocorrência sem distinguir os motivos de interrupção.

O Core segue o ABD T-02.2.4 e reapresenta a mesma peça aos 75 s. O SGDD §5.1 (LG-Gab-21) descreve a pergunta neutra aos 45 s e o abandono aos 75 s, com opções de seguir para outra peça ou parar. A pergunta e a política de expansão pertencem à US-05.2. O marco do RT é de software. O início físico no monitor e o efeito dessas regras na validade experimental continuam pendentes.

## Reproduzir as verificações

Use uma cópia do projeto com um nome de produto de teste, para criar os registros sintéticos em outra pasta. Em Unity 6000.3.25f1, use `-batchmode -projectPath "<cópia>" -executeMethod TrialTelemetryChecks.RunStorage -quit` para os testes da gravação. Para o cenário de Play Mode, use `-projectPath "<cópia>" -executeMethod TrialTelemetryChecks.RunPlay` com o Editor gráfico e a aba Game ativa para que `WaitForEndOfFrame` seja executado. Os resultados ficam em `Library/TelemetryValidation/storage.txt` e `Library/TelemetryValidation/play.txt`. Com os mesmos requisitos de renderização, `PlayModeFlowChecks.Run` percorre o tutorial, os 50 trials, a vila, o observatório e o reinício.

O cenário de telemetria usa amostras controladas para simular foco e acelerar os 75 s. Os testes PlayMode também simulam quadros longos e redimensionamento antes da próxima atualização. Para verificar o ambiente real, abra o Windows Player com um produto de teste, erre uma vez, aguarde a volta do mesmo ensaio e alterne para outro aplicativo. Confira o JSON enquanto o jogo estiver fora de foco. Volte, compare os dois IDs e os metadados da peça, redimensione a janela durante um ensaio ativo e repita deixando-o 75 s sem resposta. Acerte a peça reapresentada e confira a ocorrência concluída. Verifique separadamente que visitar a vila e retomar preserva o ID.

### Evidência da validação da interrupção

Na Unity 6000.3.25f1, em cópias isoladas, passaram 16/16 EditMode, 5/5 PlayMode no Editor gráfico, 790 checagens semânticas e 59.907 verificações de referências em `KingdomValidation`, 82 verificações em `PlayModeFlowChecks`, 12 em `VillageInteractionChecks` e 7 de armazenamento e 21 de jogo em `TrialTelemetryChecks`. O percurso completo fechou os 50 estímulos. A primeira ocorrência guardou o erro bruto como `interrupted` e a reapresentação da mesma peça, com outro ID, foi concluída. O armazenamento passou ao repetir com a pasta temporária da cópia. A interação da vila passou na repetição gráfica após uma falha de arraste sintético em batch.

Em um Windows Player com o PR #580 aplicado apenas à cópia, a perda real de foco persistiu o JSON antes de voltar ao jogo, preservando a resposta anterior. Permanecer fora de foco não abriu outra ocorrência. Redimensionar a janela para 1024×576 reapresentou a mesma peça com outro ID. Um bloqueio de 160,6 ms da thread principal rejeitou uma resposta enviada na mesma chamada, antes do próximo `Update`. Esse teste forçou um quadro longo no Player, sem simular o relógio.

O roteiro acelerado no mesmo Windows Player adicionou 75 s à amostra monotônica, manteve a configuração da cena e confirmou a interrupção, a resposta bruta preservada, o novo ID, a navegação até VILA pelo teclado e o acerto com uma nova origem do RT. As esperas cronometradas no Windows foram invalidadas por novas perdas de foco antes dos 75 s. Confirmar os 75 s contínuos em um Player mantido em primeiro plano é uma verificação manual pendente.

## Integração futura

O consumidor deve interpretar o arquivo como o retrato mais recente de uma sessão identificada por `session_id`, preservando `trial_id` e `attempt_index` ao deduplicar dados. Uma sessão pode terminar com um trial parcial. Mudanças incompatíveis exigem nova versão do esquema. O destino local está concentrado em `TrialTelemetryJsonStore`, o que permite substituí-lo ou adicionar outro consumidor dos registros sem mover a lógica de coleta para o controlador. O protocolo de envio, a política de sincronização e o mapeamento semântico ficam para a integração posterior.

## Validação anterior à sincronização do primeiro quadro

A execução usou Unity 6000.3.25f1 (e1dba0a9aba4) no Windows. Os testes automatizados de armazenamento passaram em **7 verificações**, incluindo recuperação após falha de I/O. O cenário focado em Play Mode passou em **13 verificações**, com erro, acerto posterior, pausa, retomada, reinício e encerramento. A primeira execução do cenário focado atingiu o limite de tempo. O roteiro foi ajustado para conduzir o tutorial em quadros separados e foi executado novamente.

A regressão completa passou em **81 verificações**. O percurso concluiu os 50 estímulos na ordem configurada, completou cinco construções e percorreu vila, observatório e reinício. A validação estrutural registrou **790 checagens semânticas** e **59.906 verificações de referências serializadas**. Um parser independente leu quatro arquivos, comparou os 50 estímulos com o contrato original e confirmou, em ordem, os valores das **53 respostas** registradas também no Console. Os cenários usaram os eventos dos botões na cena real em Play Mode.

## Exemplo da execução anterior à sincronização

O primeiro trial teve erro aos **379 ms** e acerto aos **651 ms**. A pausa de **1.366 ms** ficou no campo próprio. O segundo trial estava pausado quando foi reiniciado e foi gravado como interrompido, com **312 ms** de pausa e sem respostas.

```json
{
    "schema_version": "1.0",
    "session_id": "49938327a5c4465482e631b9a7e30fa3",
    "game_version": "1.0",
    "started_at_utc": "2026-11-26T13:31:38.1114152Z",
    "trials": [
        {
            "trial_id": "eac4d83828e54a34b7f61b6a1653465b",
            "trial_index": 1,
            "building_id": "Observatorio",
            "model_id": 0,
            "condition": "mirrored_rotated",
            "rotation_angle_degrees": 45.0,
            "rotation_axis": "Y",
            "expected_answer": "NAO_SERVE",
            "attempts": [
                {
                    "attempt_index": 1,
                    "player_answer": "SERVE",
                    "is_correct": false,
                    "response_time_ms": 379
                },
                {
                    "attempt_index": 2,
                    "player_answer": "NAO_SERVE",
                    "is_correct": true,
                    "response_time_ms": 651
                }
            ],
            "paused_duration_ms": 1366,
            "status": "completed"
        },
        {
            "trial_id": "330d911261984e7e9e2b9d6f6a77d772",
            "trial_index": 2,
            "building_id": "Observatorio",
            "model_id": 1,
            "condition": "rotated",
            "rotation_angle_degrees": 45.0,
            "rotation_axis": "Y",
            "expected_answer": "SERVE",
            "attempts": [],
            "paused_duration_ms": 312,
            "status": "interrupted"
        }
    ]
}
```
