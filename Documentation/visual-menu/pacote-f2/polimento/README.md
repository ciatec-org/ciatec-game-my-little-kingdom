# F2 — polimento da galeria

O polimento atua no prefab de revisão do F2 e no shader de movimento. Os sprites aprovados, a cena, o código de movimento e os perfis do moinho e da fumaça foram preservados.

- **Parque.** Os acessos ganharam destaque com as luminárias fixas já existentes. As luminárias presas às gôndolas e a um cavalo foram retiradas da montagem. O raio horizontal do carrossel passou de **0,68 para 0,46 unidade**, e a elevação caiu para **0,025 unidade**. A volta de 17 s e os dois planos de oclusão foram preservados. Nas 205 poses, todos os apoios passaram dentro do envelope do tablado e cada cavalo ficou visível ao passar à frente.
- **Plantas e tecidos.** A auditoria isolada reproduziu os cortes com sprites de quadro único, em Point e com pivôs fixos. O deslocamento arredondado podia mudar entre fragmentos do mesmo pixel da arte ampliada. O shader passa a calcular o deslocamento no centro do texel. A bandeira horizontal também ganhou um limite para o deslocamento entre colunas vizinhas. A folhagem continua ancorada embaixo, o estandarte em cima e as bandeiras no mastro.
- **Fonte octogonal.** Os arcos foram elevados **20 pixels nativos**, mantendo escala unitária. O centro do jato coincide com o bico superior na conferência geométrica. A fonte circular conserva sua montagem.
- **Fornalha.** O material específico da Ferraria move o contorno ao longo do corpo da chama com uma ondulação lateral e vertical curta. A base fica presa à fornalha. A validação mediu mudanças de silhueta no corpo em 14 poses.

## Diagnóstico na Unity

| Amostra | Poses com corte antes | Poses com corte depois |
| --- | ---: | ---: |
| Taboa | 17/30 | 0/30 |
| Caniço | 20/30 | 0/30 |
| Nenúfares | 16/30 | 0/30 |
| Estandarte vertical | 30/30 | 0/30 |
| Bandeira horizontal | 28/30 | 0/30 |
| Bandeira do Castelo | 30/30 | 0/30 |

As amostras foram medidas a 96 px por unidade. A inspeção das cinco vistas também foi feita a 32 px por unidade, de tarde e à noite. Repetir a mesma pose deu a mesma imagem, e avançar o tempo alterou as cinco vistas nos dois períodos. A Unity **6000.3.25f1** executou `KingdomValidation` com **790 verificações aprovadas**. [Diagnóstico antes](provas/diagnostico-antes.txt) · [Validação final](provas/validacao-unity.txt)

O Windows Player confirmou pausa e retomada pela tecla **Espaço**, com ângulo da roda, tempo do shader e imagem estáveis durante a pausa. A troca para a noite manteve a cor da interface. A janela oculta descartou os primeiros eventos sintéticos. O ensaio final manteve a recepção em segundo plano somente no código de validação, com reconhecimento de cada tecla. [Relatório do Player](provas/validacao-player.txt) · Captura noturna do Player (acervo local)

## Clipes e capturas

Os clipes são trechos de **4,5 s a 12 FPS**, renderizados pela Unity em escala de jogo. As capturas de tarde e noite também estão disponíveis em escala nativa na pasta de provas. Caniço isolado em escala de jogo (acervo local).

| Foco | Animação | Captura |
| --- | --- | --- |
| Parque | Clipe à noite (acervo local) | — · — · — |
| Plantas da margem | [Clipe](provas/clipes/plantas.gif) | — · — · [Nativa](provas/plantas-tarde-nativa.png) |
| Fonte octogonal | — | — · — · — |
| Bandeira e estandarte | [Clipe à noite](provas/clipes/tecidos.gif) | — · — · — |
| Fornalha | [Clipe à noite](provas/clipes/fornalha.gif) | — · — · [Nativa](provas/fornalha-noite-nativa.png) |

[Prefab do F2](../../../../Assets/Art/Converted/ExperimentalVillage/Motion/VillageMotionGallery.prefab) · [Shader](../../../../Assets/Scripts/Gallery/GalleryMotionSprite.shader) · [Material da fornalha](../../../../Assets/Art/Converted/ExperimentalVillage/Motion/Materiais/Fornalha.mat)
