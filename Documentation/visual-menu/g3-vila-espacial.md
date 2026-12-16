# G4 — Refinamento espacial e ambiental da vila

Esta revisão do G4 usa a cena experimental G3 e a base artística de [PR #584](https://github.com/ciatec-org/ciatec-game-my-little-kingdom/pull/584), commit `7f96835`. As duas configurações usam o mesmo terreno e perímetro de 28 × 28. A cena permanece isolada do menu e da sessão de jogo.

## Inspeção

1. Abra [ExperimentalVillageG3.unity](../../Assets/Scenes/ExperimentalVillageG3.unity) na Unity 6000.3.25f1 e dê Play. Use Game View 1600 × 900 como referência.
2. Use **F1** para a vila inicial e **F2** para a concluída. **G** mostra a grade, os lotes em âmbar, os acessos em azul e as reservas livres em verde. **Home** volta ao mapa geral e **L** enquadra o lago sul.
3. Use **WASD**, setas ou o botão do meio para deslocar a câmera. Use a roda ou **+ / −** para alterar o zoom. Um passo da roda reduz o tamanho ortográfico em 16% ou aplica o inverso ao afastar, com interpolação em torno do cursor.
4. Use **1** para o amanhecer, **2** para a tarde, **3** para o entardecer e **4** para a noite. **0** retoma o ciclo visual F1 de 600 s. **Espaço** pausa ou retoma os mecanismos F2.

O menu **Meu Pequeno Reino → Experimental → G4 → Gerar vila** reconstrói a cena com [VillagePrototypeBuilder.cs](../../Assets/Scripts/Editor/VillagePrototypeBuilder.cs).

## Implantação e regras de colocação

- A planta de 28 × 28 usa a projeção 2:1 a 32 PPU. Cerca e muralha compartilham o perímetro. A ponte e o portão foram deslocados um módulo para o eixo da escadaria, em `U=−3,5; V=−12,5` no portão. O portão leste permanece em `U=13,5; V=4,5`. [Padrão da vila](padrao-projecao-vila.md)
- A via da ponte encontra a praça e a rua transversal do comércio. O ramal a oeste reúne Museu, Observatório e Laboratório. Outra rua atende ao Mercado e à Ferraria. A via leste separa os quarteirões residenciais e comerciais do setor recreativo e dá acesso ao Parque. Os ramais das casas opcionais aparecem na vila concluída.
- A casa inicial fica à direita do Castelo. A praça principal tem um passeio de pedra em torno de um quadrado gramado. A fonte fica no centro desde a vila inicial. O Parque tem um jardim próprio de 5 × 5 com uma segunda fonte na configuração concluída. Cada fonte tem um entorno reservado de 3 × 3 células.
- O calçamento de pedra atende aos dois estados. Terra à vista marca apenas os lotes obrigatórios vazios na vila inicial. O acabamento dos ramais usa as mesmas peças de pedra até as soleiras. Os sprites de terra para caminhos ficam disponíveis para a futura personalização.
- Os módulos se conectam nos cruzamentos desenhados. As peças de ruas adjacentes preservam suas bordas independentes. Os moradores seguem as mesmas conexões. A via rural e a avenida têm um desvio de ¼ de célula em U entre as rampas, resolvido sob o tabuleiro. O moinho tem um ramal em L até a porta. Castelo, moinho, Observatório e Mercado receberam pequenos ajustes de posição para alinhar seus acessos. As imagens, os pivôs de importação e as escalas de origem foram preservados.
- A vila concluída continua com cinco casas e quatro reservas que somam 56 células, frente às 59 da revisão anterior em 28 × 28. A capacidade futura depende da orientação, do acesso e da oclusão de cada casa.
- **Ocupação lógica** reserva as células do lote. **Acesso** reserva a célula de fora do lote e a próxima na direção da porta, conforme [VillagePlacementRules.cs](../../Assets/Scripts/Gallery/VillagePlacementRules.cs). A geração verifica ocupação, acesso, água, reservas, entorno das fontes e conectividade. A inspeção gráfica complementa esses controles nas soleiras e nas rampas.
- **Oclusão projetada** é aferida separadamente por [VillagePlacementAudit.cs](../../Assets/Scripts/Editor/VillagePlacementAudit.cs). A auditoria usa o alfa das texturas originais a 32 amostras por unidade, os pivôs, os espelhamentos e a ordem dos grupos. A cena exige que pelo menos 90% da silhueta de cada edifício permaneça visível. A fazenda é avaliada por inteiro, incluindo plantações e cercas. A inspeção em Play Mode complementa a amostragem para as peças em movimento e para a leitura dos acessos.
- O lago usa as 32 linhas de jusante da Tilemap de água original de `Village.unity`, deslocadas nove células em V para encaixar no rio do G3. A fazenda permanece na margem seca. O bosque conserva núcleos por espécie, clareiras e densidade crescente em direção aos limites.
- Os 12 animais circulam apenas em rotas externas secas, com margem de segurança em relação ao perímetro, à água e aos lotes. A vila inicial tem 8 moradores e a concluída, 26.

## Limites da avaliação

A auditoria de oclusão usa uma pose estática de referência. A validação em movimento é visual. Os moradores seguem rotas de demonstração e podem se cruzar. A inspeção dos lotes refere-se às entradas externas. A ocupação de futuras construções e decorações deverá ser validada com as dimensões dos objetos adicionados pelo jogador.

## Validação da revisão urbanística em 28 × 28

- A rede transitável tem 120 células na vila inicial e 152 na concluída. A inspeção dos módulos confirmou 122 emendas entre sprites de pedra na inicial e 159 na concluída. As rampas e soleiras foram conferidas nas imagens renderizadas.
- Os edifícios tiveram pelo menos 95,9% da silhueta visível na pose da auditoria. Ambas as fontes ficaram 100% visíveis. A fazenda permaneceu totalmente em terra firme.
- A Unity 6000.3.25f1 compilou o Windows Player sem erros ou avisos. `KingdomValidation` passou 790 checagens. A sonda do Player confirmou as duas configurações, o movimento dos moradores e animais, os períodos de iluminação, os controles da câmera e a cobertura de terreno nos extremos do zoom.
- A implantação anterior ficou salva em `D:/MPR-G4-Urbanismo/Anterior`, com os três arquivos conferidos por SHA-256. As capturas finais e os clipes ficam em `D:/MPR-G4-Urbanismo/Evidencias/Final`. A aprovação visual de Gabriel permanece pendente.

## Validação histórica da primeira revisão em 28 × 28

- A rede da vila inicial tem 151 células transitáveis conectadas e a concluída tem 164. A auditoria verificou a ocupação dos lotes, as faixas de acesso, o eixo dos portões e as áreas livres ao redor das fontes.
- Na pose de auditoria, os edifícios tiveram pelo menos 94,9% da silhueta visível. A fonte do Mercado ficou 100% visível e a fonte sul, 98,7%. A fazenda apresentou zero pixels projetados sobre a água.
- Unity 6000.3.25f1 compilou o Windows Player sem erros nem avisos. `KingdomValidation` passou 790 checagens. A sonda do Player confirmou os dois estados, a circulação dos moradores e animais, o zoom, o arraste, Home, o atalho do lago e a cobertura do terreno nos extremos do zoom. Na Radeon Vega 8, Direct3D 12, 1600 × 900, VSync desligado e alvo de 120 FPS, ambos os estados tiveram 8,33 ms de mediana e 8,72 ms no p95. São amostras de cinco segundos com limite de FPS.
- As capturas comparáveis e os clipes desta revisão ficam em `D:\MPR-G4-28\Evidencias`.

## Validação histórica do G4 em 24 × 24

- Unity 6000.3.25f1. `KingdomValidation` aprovou 790 verificações. Na cena, 211 GUIDs externos e 4.240 IDs locais referenciados foram resolvidos. A geração confirmou pelo menos 95,3% de silhueta visível por edifício e zero pixels da fazenda projetados sobre água.
- O Windows Player confirmou os dois estágios, a circulação de moradores, a permanência dos animais em terra seca fora dos muros e os quatro períodos de iluminação. A roda aproximou o tamanho ortográfico de 14,344 para 12,049 em um passo. A sonda verificou roda, teclado, arraste, Home, acesso rápido ao lago, escala da interface e cobertura do terreno nos cantos com tamanhos ortográficos de 3,6, 6, 10 e 14,34.
- Na Radeon Vega 8, Direct3D 12, 1600 × 900 renderizados, VSync desligado e alvo de 120 FPS, os dois estágios tiveram mediana de **8,33 ms** e p95 de **8,73 ms**, com 591 quadros em cinco segundos por estágio. A medição respeita o limite de FPS e não separa CPU e GPU.
- Os mapas, close-ups, logs da sonda e GIFs ficam em `D:\MPR-G4-Validation\Evidencias\Final`, fora do Git.
