# G4 — Refinamento espacial e ambiental da vila

Esta etapa usa a cena experimental G3 e a base artística de [PR #584](https://github.com/ciatec-org/ciatec-game-my-little-kingdom/pull/584), commit `7f96835`. As duas configurações usam o mesmo terreno e perímetro de 24 × 24. A cena permanece isolada do menu e da sessão de jogo.

## Inspeção

1. Abra [ExperimentalVillageG3.unity](../../Assets/Scenes/ExperimentalVillageG3.unity) na Unity 6000.3.25f1 e dê Play. Use Game View 1600 × 900 como referência.
2. Use **F1** para a vila inicial e **F2** para a concluída. **G** mostra a grade, os lotes em âmbar, os acessos em azul e as reservas livres em verde. **Home** volta ao mapa geral e **L** enquadra o lago sul.
3. Use **WASD**, setas ou o botão do meio para deslocar a câmera. Use a roda ou **+ / −** para alterar o zoom. Um passo da roda reduz o tamanho ortográfico em 16% ou aplica o inverso ao afastar, com interpolação em torno do cursor.
4. Use **1** para o amanhecer, **2** para a tarde, **3** para o entardecer e **4** para a noite. **0** retoma o ciclo visual F1 de 600 s. **Espaço** pausa ou retoma os mecanismos F2.

O menu **Meu Pequeno Reino → Experimental → G4 → Gerar vila** reconstrói a cena com [VillagePrototypeBuilder.cs](../../Assets/Scripts/Editor/VillagePrototypeBuilder.cs). O Player de validação em `D:\MPR-G4-Validation\Player` abre direto na cena.

## Implantação e regras de colocação

- A projeção usa U = (+16, +8) e V = (+16, −8) em pixels de arte a 32 PPU, conforme o [padrão da vila](padrao-projecao-vila.md). Cerca, muralha e portões compartilham as mesmas posições. A faixa leste atravessa o eixo do portão em `U=11,5; V=4,5` pelas células `V=4` e `V=5`.
- A vila inicial contém o Castelo, uma casa, a cerca, os acessos principais e as reservas de construção. A concluída acrescenta os outros edifícios, a muralha, quatro casas, vias secundárias, fontes, bancos e iluminação. A redução de 13 para 5 casas libera espaço para circulação e evita que as casas se encubram. Permanecem três áreas livres com 26 células.
- **Ocupação lógica** reserva as células do lote. **Acesso** reserva a célula imediatamente fora do lote e a próxima na direção da porta, conforme [VillagePlacementRules.cs](../../Assets/Scripts/Gallery/VillagePlacementRules.cs). Pátios curtos completam a ligação entre a via e as soleiras desenhadas onde elas ficam afastadas do centro da célula. A geração verifica lotes, entradas, vias, água, reservas livres e apoios dos principais objetos decorativos. As vias formam uma rede de quatro vizinhos. O único trecho sobre água é o tabuleiro da ponte.
- **Oclusão projetada** é aferida separadamente por [VillagePlacementAudit.cs](../../Assets/Scripts/Editor/VillagePlacementAudit.cs). A auditoria usa o alfa das texturas originais a 32 amostras por unidade, os pivôs, os espelhamentos e a ordem dos grupos. A cena exige que pelo menos 90% da silhueta de cada edifício permaneça visível. A fazenda é avaliada por inteiro, incluindo plantações e cercas. A inspeção em Play Mode complementa a amostragem para as peças em movimento e para a leitura dos acessos.
- O lago recupera as 32 linhas de jusante da Tilemap de água original de `Village.unity`. Elas foram deslocadas nove células em V para encaixar no rio do G3, mantendo a travessia. A fazenda foi recuada sete células em V e ligada por um novo ramal na margem seca. Os bancos usam os tiles de transição aprovados e vegetação ribeirinha. O bosque usa núcleos por espécie, clareiras e densidade crescente em direção aos limites. As bétulas e plantas compatíveis alternam espelhamento.
- Os 12 animais circulam apenas em rotas externas secas, com margem de segurança em relação ao perímetro, à água e aos lotes. A vila inicial tem 8 moradores e a concluída, 26.

## Limites da avaliação

A auditoria de oclusão usa uma pose estática de referência. A validação em movimento é visual. Os moradores seguem rotas de demonstração e podem se cruzar. A inspeção dos lotes refere-se às entradas externas. A ocupação de futuras construções e decorações deverá ser validada com as dimensões dos objetos adicionados pelo jogador.

## Validação registrada

- Unity 6000.3.25f1. `KingdomValidation` aprovou 790 verificações. Na cena, 211 GUIDs externos e 4.240 IDs locais referenciados foram resolvidos. A geração confirmou pelo menos 95,3% de silhueta visível por edifício e zero pixels da fazenda projetados sobre água.
- O Windows Player confirmou os dois estágios, a circulação de moradores, a permanência dos animais em terra seca fora dos muros e os quatro períodos de iluminação. A roda aproximou o tamanho ortográfico de 14,344 para 12,049 em um passo. A sonda verificou roda, teclado, arraste, Home, acesso rápido ao lago, escala da interface e cobertura do terreno nos cantos com tamanhos ortográficos de 3,6, 6, 10 e 14,34.
- Na Radeon Vega 8, Direct3D 12, 1600 × 900 renderizados, VSync desligado e alvo de 120 FPS, os dois estágios tiveram mediana de **8,33 ms** e p95 de **8,73 ms**, com 591 quadros em cinco segundos por estágio. A medição respeita o limite de FPS e não separa CPU e GPU.
- Os mapas, close-ups, logs da sonda e GIFs ficam em `D:\MPR-G4-Validation\Evidencias\Final`, fora do Git.
