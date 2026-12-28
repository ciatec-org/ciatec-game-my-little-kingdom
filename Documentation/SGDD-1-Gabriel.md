# CIATec — GLIDE Framework

# DOC 1 — GAME DESIGN DOCUMENT CIENTÍFICO

*Scientific Game Design Document (SGDD)*

**Versão:** v1.7-experimental — consolidação integral do redesign experimental C1–C6 para revisão (20/12/2026). Base formal aprovada: v1.5 (26/11/2026) + atualização de início da telemetria v1.6.1 (16/12/2026).
**Framework:** GLIDE — Game Lifecycle for Inclusive Development and Evaluation
**Paradigma científico:** Mental Rotation / Shepard–Metzler

---

## 1. IDENTIFICAÇÃO DO PROJETO

**Nome do jogo:** *Meu Pequeno Reino*
**Versão do documento:** v1.7-experimental — consolidação integral do redesign experimental (`feature/authorial-animal-redesign`, checkpoint técnico C5 `7c7b61bb`)
**Projeto vinculado:** CIATec — Plataforma Aberta de Jogos Adaptativos para Educação Inclusiva
**Organização:** CIATec
**Posição no Triple Diamond:** *a confirmar junto à coordenação do GLIDE*. O jogo encontra-se em transição da consolidação técnica do protótipo experimental (etapas C1–C5 concluídas) para revisão formal de documentação, backlog e validação empírica.
**Ciclos de PPI incorporados:** Relatório PPI TEA v1.0 — Fase 1 de co-design, abril a maio de 2026, incorporado de forma contextual e parcial
**Pesquisador responsável:** Gabriel Milagres
**Data de criação:** 15/09/2026
**Última atualização:** 20/12/2026

### Histórico de versões

| Versão | Data | Mudança |
| --- | --- | --- |
| v1.1 | 28/09/2026 | Especificação pragmática para prototipagem. |
| v1.2 | 26/11/2026 | Decisões do orientador sobre as 22 lacunas do SGDD (LG-Gab-01 a 22), validadas por ele jogando um protótipo web: eixo da rotação, peças por construção, reino por código de criança, pausa em todas as telas, ritmo do ciclo, os quatro resultados, anoitecer, tutorial, mediador, configurações, dados locais e o conteúdo provisório da Vila. O índice está na §13B; cada seção tocada cita a lacuna. |
| v1.2.1 | 26/11/2026 | Perguntas abertas do ABD decididas pelo orientador, sem mudar o que ele validou no protótipo web: SAIR no menu do build Windows; código da criança como código da telemetria, com o reino só no aparelho; tutorial visto por código; painel do pesquisador numa aba do painel do mediador; eixo vertical dos estímulos antigos como pendência da equipe científica. |
| v1.3 | 26/11/2026 | Alinhado ao protótipo validado: plataforma Unity (Windows, WebGL, Android); subida da adaptação em rodízio e `difficulty_state`; blocos de 4 para MATCH/NON_MATCH; botão “adulto” no menu; pausa fora do menu e das configurações; tentativa `PAUSED` respondida; `INTERRUPTED` pelo mediador; limite da sessão e assentimento nas pendências. |
| v1.4 | 26/11/2026 | Alinhado ao código do repositório do aluno, por decisão do orientador: onde o código já decide, o SGDD o segue, marcado “conforme a implementação do aluno”. A primeira obra é o Observatório; só o `MATCH` aceito soma peça e a obra fecha no 10º estímulo; no erro a mesma peça volta; os estímulos mantêm a rotação original em x, y e z; cada obra tem uma sequência fixa de 10; a pausa do desafio leva à Vila; o REINICIAR continua; o habitante sai do modelo da peça; o mapa tem os limites da câmera da Vila. Quatro pendências novas na §13. |
| v1.5 | 26/11/2026 | A adaptação da demanda é executada pelo backend, via API (padrão CIATEC, decisão do orientador): a regra da §4.3 fica como especificação do backend, e o jogo envia a telemetria de cada tentativa, recebe os parâmetros da próxima, aplica-os e grava o `difficulty_state` recebido; até a API, um provedor local devolve `a45-cLOW-s1`. Notas na §4.3, §11.2, §11.4, §13 e no Bloco 9; a regra não muda. Na mesma decisão, a exportação e a exclusão dos dados saíram do jogo: a telemetria fica em arquivo local, pronta para o backend (§11.4). Também “pra simplificar”, o dispositivo-alvo passa a ser só o PC (Windows, mouse e teclado): §2.2, §7.4, §10.3, §13 e Anexo A Bloco 0; saem os builds WebGL e Android, o toque e os três toques no canto. |
| v1.6-experimental | 03/12/2026 | Consolida a direção experimental do menu, da Vila, da população, das experiências de construção e da interface de desafio. Incorpora as decisões do desenvolvedor sobre treino do Castelo, perímetro, grade, limpeza, ciclo visual e estabilidade durante a resposta. Registra implementação preliminar, conflitos, pendências e impacto no ABD. |
| v1.6.1 | 16/12/2026 | Atualiza a §11.4 com o comportamento de telemetria aprovado pelo orientador após validação manual da integração da Vila: a sessão de telemetria inicia ao selecionar **Novo jogo**, evitando a criação de sessões vazias ao abrir o menu ou retornar a ele após reiniciar. |
| v1.7-experimental | 20/12/2026 | Consolidação integral C6/C6.1 do redesign experimental concluído e auditado em C5 (`7c7b61bb`): Vila autoral e Editor da Vila, HUD minimalista e cursores dourados, oficina medieval e fila FIFO contínua, tutorial não verbal com balão de pensamento e primeira casa como recompensa narrativa (superando o treino de 3 trials do Castelo da v1.6), aldeões modulares `48×64` (Protótipo Facial A) e residentes da Vila `1,75×`, Grande Livro de Projetos (`GLP-01`), Configurações e interfaces secundárias (`UI-S01`/`UI-S01.1`), fauna autoral de 6 espécies com vista em 4 direções (`AN-01`/`C2–C4.1`), banco de estímulos Shepard–Metzler `e4-bank-1.0.0` (266 identidades / 5.264 configurações pareadas), proposta futura de revisão do protocolo de tentativa (término na primeira resposta + abstenção `"Não sei"`), integração das fundamentações científicas verificadas das quatro investigações (C6.1, com 15 novas referências primárias verificadas por DOI), proveniência/dependências legadas e governança explícita de conflitos pendentes para revisão do orientador. |

### Vigência desta revisão

A **v1.5** (com o adendo formal **v1.6.1** sobre o início da telemetria em *Novo jogo* e a decisão de 08/12/2026 sobre `LG-Gab-14`) constitui a **base formalmente aprovada**. A §13B preserva integralmente o histórico das decisões do orientador (`LG-Gab-01` a `LG-Gab-22`). Para evitar ambiguidade entre especificação formal, protótipo técnico e hipóteses de pesquisa, esta revisão adota oito categorias explícitas de governança:

1. **Requisito formalmente aprovado:** decisão consolidada pelo orientador (base v1.5, v1.6.1, `LG-Gab-01`–`22`, revisão de 08/12/2026).
2. **Decisão experimental de design aprovada pelo desenvolvedor (Gabriel):** escolha artística, de interface ou de fluxo validada manualmente por Gabriel na branch experimental (`feature/authorial-animal-redesign`), **sem equivaler a aprovação científica, pedagógica ou institucional**.
3. **Implementado e tecnicamente verificado:** funcionalidade presente no código/ativos atuais e confirmada pelas verificações automatizadas e auditoria independente C5 (`7c7b61bb`), sem implicar validação empírica com crianças.
4. **Proposta aprovada pelo desenvolvedor para prototipagem futura:** direção especificada para experimentação futura, **não implementada** no build atual (ex.: término na primeira resposta com `"Não sei"` no treino, personalização livre da Vila, novas experiências de construções).
5. **Funcionalidade planejada, ainda não implementada:** requisito previsto no SGDD/ABD ainda ausente da implementação atual (ex.: salvamento por código de criança, painel do mediador, backend adaptativo via API, produção de clipes de áudio e DUA completo).
6. **Hipótese científica pendente de validação empírica:** expectativa sobre compreensão, motivação, dificuldade, viés ou efeito cognitivo que exige estudo empírico com participantes humanos e caracterização física da plataforma.
7. **Proposta histórica superada:** direção experimental anterior substituída por decisão posterior, mantida para rastreabilidade (ex.: treino de 3 trials do Castelo da v1.6, taxa de moedas para limpeza de vegetação natural, catálogo multi-família de estímulos).
8. **Conflito aberto pendente de aprovação do orientador:** divergência entre a implementação experimental atual (ou proposta futura) e decisões formais anteriores (`LG-Gab` / v1.5), reunida na §13.

### Nota sobre o PPI utilizado

O PPI disponível foi realizado com seis crianças com TEA, entre 5 e 10 anos, além de profissionais clínicos e cuidador, e buscou orientar decisões de design relacionadas a um jogo terapêutico baseado em captura de movimento.

Como o jogo descrito neste SGDD utiliza outro paradigma e outra forma de interação, os achados não são tratados como validação direta desta proposta. Foram incorporadas apenas evidências consideradas transferíveis ao desenho de experiências digitais para o público em questão, principalmente aquelas relacionadas a onboarding, variabilidade sensorial, tolerância à frustração, quantidade de estímulos simultâneos, necessidade de configurabilidade e heterogeneidade entre usuários.

O próprio relatório reconhece que o PPI informa decisões de design, mas não valida paradigmas cognitivos, e que suas decisões devem permanecer como hipóteses a serem testadas em ciclos posteriores.

## 2. CONCEITO DO JOGO

### 2.1. Premissa

O jogo será desenvolvido para o público infantil e terá como cenário uma pequena vila ou reino em processo de crescimento. O jogador assume uma posição de responsabilidade nesse espaço e participa de seu desenvolvimento ao analisar peças e materiais apresentados pelos habitantes para diferentes construções.

Cada habitante traz uma peça que acredita pertencer a determinado projeto. Consultando o **Grande Livro de Projetos**, o jogador observa a estrutura necessária e decide se a peça apresentada corresponde ao mesmo objeto visto em outra orientação ou se possui uma estrutura diferente.

As decisões fazem parte do cotidiano do reino e contribuem para seu crescimento, permitindo o surgimento de novas construções, habitantes, atividades e regiões exploráveis. A intenção é que a criança perceba sua experiência principalmente como a construção e o cuidado de um mundo próprio, enquanto a tarefa cognitiva permanece incorporada à própria jogabilidade.

**Direção experimental consolidada (v1.7-experimental).** O jogo apresenta-se como uma experiência infantil de construção de um pequeno reino medieval, não punitiva, acessível e centrada em tarefas cognitivas significativas de Mental Rotation. Mantém-se separação rigorosa entre: **(a)** progressão ludo-narrativa (construção do reino, primeira casa, população simbólica), **(b)** treino cognitivo (sessões regulares com estímulos da partição `TRAIN`), **(c)** avaliação científica controlada (partição reservada `HELDOUT_ASSESSMENT`, protocolo futuro independente de recompensas) e **(d)** interações recreativas complementares (exploração da Vila, Observatório e experiências futuras por obra). O jogo não depende exclusivamente de leitura. Benefícios de motivação, engajamento e aprendizagem permanecem **hipóteses** (§13A) até verificação empírica. A plataforma-alvo permanece exclusivamente **PC Windows com mouse e teclado** (v1.5; sem suporte móvel exigido ou implementado).

---

### 2.2. Gênero e Plataforma

**Gênero:** serious game científico/avaliativo com elementos de construção de mundo, exploração, inspeção e puzzle visuoespacial.

**Plataforma:** Unity, com build para PC (Windows, mouse e teclado) (decidido pelo orientador em 26/11/2026; na v1.5, “pra simplificar”, os builds WebGL e Android saíram).

**Modo de jogo:** single player.

**Contexto de uso:** ainda não definido entre contexto escolar, supervisionado ou outros contextos possíveis. O jogo serve aos dois: cada criança tem o seu reino, escolhido pelo código dela no menu, e usa o mesmo código na escola e em casa (LG-Gab-04). Como o reino fica só no aparelho, escola e casa são reinos separados até a conexão com o servidor (decidido pelo orientador em 26/11/2026).

**Tecnologia de interação:** interação digital simples, baseada principalmente em seleção de respostas. Clique nos botões, com o mouse, ou o teclado.

---

### 2.3. Público-Alvo

O jogo será desenvolvido para estudantes dos anos iniciais do Ensino Fundamental, incluindo crianças com diferentes perfis de desenvolvimento e com atenção especial à inclusão de crianças com Transtorno do Espectro Autista.

A proposta não pressupõe a criação de um jogo separado ou de um “modo TEA”. A intenção é que diferentes crianças compartilhem o mesmo núcleo de gameplay, enquanto recursos de acessibilidade e a demanda cognitiva possam ser ajustados conforme necessidades funcionais e desempenho observado.

A escolha do paradigma também não parte da suposição de que crianças autistas possuam uma vantagem geral em Mental Rotation. Meta-análise sobre habilidades visuoespaciais encontrou pequenas vantagens médias em tarefas como *Block Design* e *Figure Disembedding*, mas não identificou diferença clara entre grupos especificamente em Mental Rotation.

Há, por outro lado, estudos de eye-tracking que identificaram, em um subgrupo de crianças autistas muito pequenas, maior atenção relativa a estímulos geométricos dinâmicos quando apresentados ao lado de estímulos sociais. O achado é relevante como contexto para pesquisas sobre atenção visual no TEA, mas não pode ser generalizado para todas as crianças autistas e não implica melhor habilidade de rotação mental.

---

## 3. OBJETIVO TERAPÊUTICO E EDUCACIONAL

### 3.1. Objetivo Terapêutico Principal

O jogo **não possui objetivo terapêutico definido nesta etapa**.

Seu objetivo principal é científico e avaliativo: desenvolver uma implementação gamificada e adaptável do paradigma de Mental Rotation capaz de provocar e registrar decisões baseadas em transformação visuoespacial dentro de uma experiência adequada ao público infantil.

No paradigma clássico de Shepard e Metzler, o participante deve reconhecer se duas representações correspondem à mesma estrutura tridimensional observada em diferentes orientações. O estudo original encontrou aumento do tempo necessário para reconhecer objetos equivalentes conforme aumentava a diferença angular entre suas orientações.

A proposta deste jogo não consiste em reproduzir diretamente o teste clássico, mas em incorporar sua operação cognitiva central a uma mecânica que possua significado dentro de um contexto lúdico.

---

### 3.2. Objetivos Secundários

O jogo pretende:

* preservar Mental Rotation como operação necessária para solucionar a mecânica principal;
* permitir coleta futura de indicadores comportamentais relacionados ao desempenho na tarefa, sem atribuir significado clínico automaticamente a esses dados;
* reduzir dependência de alfabetização, linguagem verbal, percepção cromática e habilidade motora fina;
* permitir adaptação da demanda cognitiva conforme o comportamento observado;
* preservar uma experiência positiva mesmo quando a criança apresenta dificuldades;
* sustentar motivação por meio da construção e transformação persistente do reino;
* oferecer escolhas lúdicas que permitam autonomia sem modificar necessariamente o núcleo científico;
* permitir que crianças com diferentes perfis utilizem o mesmo universo de jogo.

A gamificação será tratada como parte relevante da própria implementação, e não como camada metodologicamente neutra. Em um estudo com 100 crianças de 6 a 9 anos, uma versão gamificada de uma tarefa de Mental Rotation produziu desempenho diferente da versão básica, reforçando a necessidade de validar a implementação resultante como instrumento próprio.

---

### 3.3. Fora do Escopo

Nesta etapa, o jogo:

* não diagnostica TEA;
* não constitui instrumento clínico validado;
* não substitui avaliação neuropsicológica;
* não pretende medir capacidade intelectual;
* não pressupõe uma habilidade visuoespacial característica de todas as pessoas autistas;
* não possui eficácia terapêutica estabelecida;
* não pretende ensinar formalmente geometria;
* não atribui significado clínico isolado a acertos, erros ou tempos de resposta;
* não considera diagnóstico suficiente para determinar automaticamente o nível de dificuldade de um jogador.

---

## 3A. GUIDING PRINCIPLES

Os Guiding Principles abaixo utilizam apenas evidências que podem ser rastreadas ao PPI já realizado. Como esse PPI foi desenvolvido para outro jogo, sua aplicação ao presente projeto permanece como hipótese a ser verificada em ciclos específicos deste protótipo.

| GP                                                | Evidência sintetizada do PPI                                                                                                                                                    | Objetivo de design                                                                                             | Funcionalidades previstas                                                                     |
| ------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------- |
| **GP-01 — Instrução concreta e multimodal**       | Participantes com diferentes níveis de suporte apresentaram necessidades distintas de instrução; para alguns, demonstrações visuais e concretas foram consideradas importantes. | Fazer com que a regra possa ser compreendida sem depender de leitura extensa ou explicação verbal abstrata.    | Tutorial visual, demonstração animada, símbolos, áudio complementar e texto simples.          |
| **GP-02 — Configurabilidade sensorial**           | Houve respostas distintas ao áudio, com recomendação convergente de controle de volume e possibilidade de desativá-lo.                                                          | Permitir que características sensoriais não essenciais sejam ajustadas.                                        | Controle de áudio, possibilidade de reduzir efeitos e animações não essenciais.               |
| **GP-03 — Progressão com baixa punição**          | Participantes demonstraram respostas distintas ao aumento da dificuldade, incluindo irritabilidade e frustração com desempenho ou pontuação.                                    | Evitar que dificuldade cognitiva produza perda significativa de progresso ou sensação persistente de fracasso. | Feedback positivo, ausência de perda de progresso e regressão de dificuldade sem penalização. |
| **GP-04 — Adaptação à heterogeneidade funcional** | O PPI encontrou diferenças relevantes entre participantes e concluiu que um design uniforme não seria adequado para todos os perfis.                                            | Permitir que a experiência responda ao usuário, em vez de presumir um perfil único associado ao diagnóstico.   | Ajustes de acessibilidade e adaptação de dificuldade com base na interação e no desempenho.   |
| **GP-05 — Controle da carga visual**              | O PPI recomendou evitar excesso de elementos simultâneos, pois elementos decorativos adicionais poderiam competir pela atenção.                                                 | Manter o momento experimental visualmente legível sem empobrecer o restante do mundo.                          | Redução de movimento e estímulos não essenciais durante a comparação das peças.               |
| **GP-06 — Possibilidade de interrupção**          | O PPI mostrou que sinais de desconforto e necessidade de interrupção variam entre indivíduos.                                                                                   | Não obrigar a criança a permanecer em uma atividade quando deseja interrompê-la.                               | Pausa e saída acessíveis, sem penalização por interrupção voluntária.                         |

### Princípios de Design específicos deste jogo

Como nem todas as decisões do projeto têm origem no PPI, são registrados separadamente os seguintes **Design Principles (DP)**:

| DP        | Princípio                                                                                                                                           |
| --------- | --------------------------------------------------------------------------------------------------------------------------------------------------- |
| **DP-01** | A rotação mental deve ser necessária para responder; o jogador não poderá rotacionar livremente o objeto durante o trial.                           |
| **DP-02** | A cor poderá compor a estética, mas não deverá determinar a resposta experimental.                                                                  |
| **DP-03** | Personagens podem sustentar a narrativa, mas comportamento social, expressão ou personalidade não poderão fornecer pistas sobre a resposta correta. |
| **DP-04** | Desempenho científico e progresso lúdico não serão equivalentes: maior dificuldade na tarefa não deve impedir a criança de desenvolver o reino.     |
| **DP-05** | Construções devem modificar a experiência e desbloquear atividades, não funcionar apenas como indicadores abstratos de progresso.                   |
| **DP-06** | A adaptação deverá responder ao desempenho e às necessidades funcionais, não ao diagnóstico de forma isolada.                                       |

**Aplicação à direção experimental.** A entrada no reino e nas atividades complementares deve respeitar instrução concreta e multimodal (GP-01), configurabilidade sensorial e controle da carga visual (GP-02 e GP-05), progressão sem perda por erro ou demora (GP-03 e DP-04) e autonomia para pausar ou parar (GP-06). Nenhum desafio adicional de decoração, exploração, planejamento ou interação com personagens deve ser condição para obter uma medida científica válida. Personagens, cenários e recompensas não podem indicar a resposta correta (DP-01 a DP-03).

---

## 4. MECÂNICAS CORE — MDA: MECHANICS

### 4.1. Mecânica Principal — Inspeção de Peças

**Descrição:**

A mecânica principal será composta por sucessivas **tentativas experimentais (trials)** contextualizadas pela construção do reino. Um habitante chega trazendo uma peça que acredita pertencer à construção atualmente selecionada. O jogador consulta o **Grande Livro de Projetos**, no qual uma única peça necessária é destacada, e deve decidir se a peça apresentada corresponde à mesma estrutura observada em outra orientação ou se possui uma estrutura diferente.

Embora uma construção possa exigir diversas peças, cada tentativa terá **uma referência ativa e um único candidato**. O jogador não deverá procurar entre várias referências possíveis durante a tentativa, pois isso acrescentaria busca visual e seleção entre alternativas ao núcleo de Mental Rotation.

O fluxo da mecânica principal será:

**habitante chega**  
→ **apresenta o contexto da construção**  
→ **uma peça necessária é destacada no projeto**  
→ **referência e candidato aparecem simultaneamente**  
→ **jogador realiza a comparação visuoespacial**  
→ **seleciona “serve” ou “não serve”**  
→ **o sistema registra a primeira resposta e o tempo de resposta**  
→ **ocorre a consequência narrativa**  
→ **streak, pontos e progresso da construção são atualizados**

Uma peça incompatível não significa necessariamente que o personagem tentou enganar o jogador. Ela pode ter sido confundida durante o transporte, fabricada de forma incorreta, destinada a outra construção ou simplesmente possuir estrutura semelhante à peça procurada.

**Justificativa científica:**

A apresentação simultânea de uma referência e um candidato preserva uma estrutura de comparação compatível com tarefas de Mental Rotation. A referência permanecerá em orientação padronizada, enquanto o candidato poderá ser apresentado em diferentes disparidades angulares. Os estímulos mantêm a **rotação do conjunto original**: o candidato gira **45°, 90°, 135°, 180° ou 225°** em profundidade, em torno do eixo **x, y ou z** do estímulo, e é visto pela mesma câmera elevada da referência; 225° é 135° no sentido contrário (LG-Gab-01, conforme a implementação do aluno). A v1.3 pedia também 0° e os dois sentidos em 45° e 90°, que o conjunto original não tem; acrescentá-los muda a sequência fixa de cada obra e é pendência (§13). Para análise, serão registrados o ângulo do estímulo, o eixo, o sentido e a magnitude absoluta da disparidade angular (0° a 180°).

A distribuição das tentativas deverá buscar equilíbrio entre **MATCH** e **NON_MATCH**, inicialmente com aproximadamente 50% de cada condição, evitando que a frequência das respostas se torne uma pista para o jogador. Cada obra tem uma **sequência fixa de 10 peças**, com 5 `MATCH` e 5 `NON_MATCH` e cada ângulo uma vez em cada condição, apresentadas sempre na mesma ordem (conforme a implementação do aluno).

Os estímulos terão aparência lúdica e coerente com o universo visual do reino, mas deverão ser produzidos ou adaptados especificamente para a tarefa. Detalhes decorativos assimétricos que revelem diretamente a orientação — como símbolos, cores ou marcas exclusivas em uma face — não deverão ser utilizados. Ao mesmo tempo, a própria estrutura não poderá ser excessivamente simétrica a ponto de tornar diferentes orientações indistinguíveis.

Os candidatos `NON_MATCH` deverão permanecer estruturalmente próximos da referência. Sempre que adequado, poderão ser utilizadas versões espelhadas ou alterações estruturais controladas, reduzindo a possibilidade de solucionar a tarefa apenas pela identificação de uma característica local evidente. No conjunto original, todo `NON_MATCH` é a versão espelhada da peça (conforme a implementação do aluno).

**Metadados mínimos do estímulo:**

- identificador da referência;
- identificador do candidato;
- condição `MATCH` ou `NON_MATCH`;
- orientação de referência;
- orientação do candidato;
- disparidade angular;
- sentido da rotação;
- `complexity_score`;
- medida de similaridade do distrator.

**Guiding Principle:** decisão de design específica — DP-01; interface relacionada também a GP-01 e GP-05.

**Hipótese de design:**

Inserir a comparação espacial em uma tarefa funcional do reino pode fazer com que Mental Rotation seja percebido como parte da própria jogabilidade, reduzindo a sensação de repetição de um teste convencional sem retirar o controle sobre os parâmetros experimentais.

**Origem PPI:** não derivada do PPI. Mecânica fundamentada no paradigma científico e no processo de design deste jogo.

#### Redesign experimental do banco de estímulos (E1–E6 — implementado e tecnicamente verificado; validação psicométrica pendente)

**Fundamentação científica verificada (distinguindo evidência direta, indireta e decisão de projeto):**
- **Simplificação estrutural sem abandono do paradigma:** os agregados cúbicos clássicos de Shepard e Metzler (1971) constituíram uma escolha metodológica de controle, não uma obrigatoriedade do construto. **Evidência empírica direta** em crianças mostra dificuldades documentadas com figuras complexas nos primeiros anos escolares (Jansen et al., 2013) e desempenho favorável em agregados cúbicos reduzidos (Lütke; Lange-Küttner, 2021, *N* = 80, 4–11 anos, no *Colored Mental Rotation Test* com quatro cubos). Por outro lado, objetos semanticamente familiares podem induzir estratégias alternativas, e a literatura sobre rotação mental no TEA apresenta resultados heterogêneos que **não** sustentam uma preferência universal por estímulos abstratos ou familiares (Larson; Bochynska; Vulchanova, 2024; Muth; Hönekopp; Falter, 2014). Adotou-se, como **decisão específica de projeto**, preservar peças geométricas abstratas de baixa carga semântica e estética coesa com a oficina (separando familiaridade visual de reconhecimento funcional). Como no paradigma 3D monocromático o único tetracubo quiral possui simetria rotacional própria $C_2$ (`sym = 2`), o banco em produção adota `N ∈ [5, 8]` cubos com `proper_symmetry_order == 1` — escolha técnica de controle geométrico que não presume equivalência direta com os estímulos coloridos de 4 cubos de Lütke e Lange-Küttner (2021).
- **Priorização de uma única família geométrica parametrizável (supera proposta multi-família):** após prototipagem comparativa de cinco famílias quirais em E1–E2 (`Assets/Experimental/StimulusRedesign/`, mantidas isoladas apenas para referência histórica), consolidou-se **uma única família** de policubos ortogonais acíclicos inspirados em Shepard–Metzler. Distinguem-se **diversidade interna** (centenas de configurações na mesma primitiva), **diversidade entre famílias** (princípios geométricos distintos) e **diversidade estética** (acabamentos). A adoção de múltiplas famílias em produção foi descartada nesta etapa porque: **(a)** tarefas distintas de rotação mental infantil podem apresentar propriedades psicométricas diferentes, dificultando invariância de medida (Frick; Pichelmann, 2023 — **evidência empírica direta**); **(b)** misturar categorias de estímulos versus apresentá-las em blocos homogêneos altera tempo de resposta e estabilidade das medidas (Hirschfeld; Thielsch; Zernikow, 2013 — **evidência indireta em adultos**); **(c)** adicionar a variável família fragmenta os ensaios disponíveis por célula experimental e multiplica a complexidade de calibração adaptativa (**achado metodológico/computacional**); **(d)** a generalização espacial e o engajamento podem ser apoiados sem múltiplas famílias — evitando memorização de itens repetidos (Heil et al., 1998 — **evidência indireta**) por meio de amplo repertório inédito, treino com transferência documentada para estímulos novos (Wiedenbauer; Jansen-Osmann, 2008 — **evidência direta em crianças**; Wright et al., 2008 e Moreau, 2013 — **evidência indireta**) e gamificação externa ao núcleo cognitivo (Zakrzewski; Merrill; Yang, 2025 — **evidência direta em crianças**). Uma segunda família geométrica permanece reservada apenas como **hipótese futura de avaliação de transferência**.
- **Propriedades estruturais, visuais e triagem verificadas (`e4-bank-1.0.0`, [StimulusBank-TechnicalReference.md](StimulusBank-TechnicalReference.md)):** árvores ortogonais acíclicas (`N ∈ [5, 8]`, grau máximo `<= 3`, extensão 3D obrigatória), verificação discreta exata nas 24 rotações próprias do grupo cúbico $O$ (`proper_symmetry_order == 1`, quiralidade estrita), correspondência exata malha↔grade (`532` malhas `Ref`/`Mir` + `266` prefabs), material fosco azul-ardósia uniforme com fronteiras visíveis (`Mat_E3_SlateBlueRefined.mat`, `ShepardMetzlerRefined.shader`) e câmera ortográfica padronizada (`Euler(26°, -34°, 0°)`, `framingFill = 0,90`). Cada configuração separa `nominalAngleDeg` (`45°–225°` em `X, Y, Z`) e `effectiveDisparityDeg` (`225° → 135°` em $SO(3)$), exigindo aprovação simétrica de referência, `MATCH` e `NON_MATCH` (`0` cubos ocultos, `3/3` eixos de face visíveis, `mirrorSilhouetteIoU <= 0,86`).
- **Contagens verificadas em C5 (`ShepardMetzlerStimulusBank.asset`) e separação treino vs. avaliação:** **266** identidades geométricas únicas versionadas (`212 TRAIN` + `54 HELDOUT_ASSESSMENT`, **0** sobreposição de `stimulus_id` ou `mirror_pair_id`); cinco níveis **provisórios** de complexidade estrutural (`L1: 25`, `L2: 53`, `L3: 74`, `L4: 69`, `L5: 45`), fundamentados na evidência de que atributos geométricos contribuem para a dificuldade do item (Rajeb et al., 2025) e em precedentes de bancos cognitivamente estruturados para avaliação adaptativa computadorizada (Luo; Yang, 2024), mas **não calibrados empiricamente**; **5.264** configurações aceitas em pares casados (`2.632 MATCH` + `2.632 NON_MATCH`; `4.166 TRAIN` / `1.098 HELDOUT_ASSESSMENT`). A progressão jogável atual usa **50** estímulos únicos de `TRAIN` nas 5 construções (e **9** `L1` de `TRAIN` no tutorial), com guarda rígida bloqueando `HELDOUT_ASSESSMENT` e as `532` amostras rejeitadas.
- **Limites de evidência:** a partição `HELDOUT_ASSESSMENT` prepara, mas **não** implementa um modo formal de avaliação científica controlada. Distinguem-se quatro níveis independentes: (1) corretude geométrica exata, (2) triagem perceptual computacional, (3) aprovação visual de Gabriel e (4) validação psicométrica empírica (**pendente**).

#### Proposta futura de revisão do protocolo de tentativa — término na primeira resposta e abstenção `"Não sei"` (**NÃO implementada**; proposta aprovada pelo desenvolvedor para prototipagem futura)

O protocolo **atualmente implementado** mantém a regra da v1.4 (`LG-Gab-02`/`LG-Gab-03`): após erro a mesma peça retorna até ser respondida corretamente, e todas as tentativas brutas ficam na telemetria JSON 1.0. Como **proposta para prototipagem futura** (pendente de aprovação do orientador e validação empírica controlada), propõe-se **encerrar cada tentativa na primeira resposta aceita**, apresentando um novo estímulo em seguida independentemente do resultado:

- **Fundamento matemático e metodológico contra repetição imediata e substituição pós-erro:** em modelagem matemática de um respondente puramente aleatório buscando 10 acertos (**achado matemático**, não dado empírico infantil), repetir o mesmo estímulo permitindo inverter a resposta gera em média **15 respostas (5 erros)**; substituir apenas o candidato ou o par completo eleva para **20 respostas (10 erros)** — aumento de ~33% sem eliminar o progresso por chute. Encerrar a medição na primeira resposta evita essa ambiguidade e segue precedentes metodológicos de separação entre medição experimental da primeira escolha e eventual feedback corretivo pedagógico (Shepard; Metzler, 1971; Frick; Hansen; Newcombe, 2013 — **evidência indireta** em tarefa 2D pré-escolar).

| Resposta proposta (modo treino) | Avança construção? | Concede pontos? | Efeito na streak | Classificação |
| --- | --- | --- | --- | --- |
| **`CORRECT`** (acerto) | Sim (em `MATCH`, ou conforme regra a confirmar) | Sim | Aumenta (`+1`) | Classificação correta |
| **`INCORRECT`** (erro) | Não | Não | Zera (sem remover recompensas acumuladas) | Classificação incorreta |
| **`ABSTAIN` / `"Não sei"`** | Não | Não | **Preserva** a streak atual (hipótese a validar) | Abstenção (não tratada como erro de classificação) |

- **Limites dos incentivos econômicos e distorção de métricas (**achados matemáticos/computacionais**):** simulações de maximização de recompensa esperada indicam que preservar a streak com multiplicadores modestos (`1×`, `2×`, `5×`) **não** basta para tornar a abstenção economicamente superior ao chute no cenário-base, exigindo patamares ilustrativos extremos (`17×` em sequências elevadas — **não recomendados** pelo risco de desestimular tentativas legítimas). Além disso, abstenções podem inflar artificialmente a acurácia condicional:

| Perfil ilustrativo (20 estímulos) | Acertos / Erros / Abstenções | Acurácia condicional (classificadas) | Rendimento de acertos (total) | Cobertura (classificadas) |
| --- | --- | ---: | ---: | ---: |
| **Jogador A (sem abstenções)** | `14 / 6 / 0` | `70%` | `70%` | `100%` |
| **Jogador B (com abstenções)** | `9 / 1 / 10` | `90%` | `45%` | `50%` |

- **Evidência empírica de cautela sobre abstenção e metacognição:** a literatura **não** demonstra benefício universal do mecanismo *opt-out*. Em tarefa perceptual com *N* = 189, crianças de 4–6 anos tiveram dificuldade em calibrar a abstenção à própria incerteza interna sem pistas perceptivas explícitas (Wan; Sloutsky, 2026 — **evidência indireta**); em adultos, aumentar o custo do erro elevou abstenções sem melhorar a acurácia global e impôs custo metacognitivo adicional (Al Dowaji et al., 2025 — **evidência indireta**); em rotação mental infantil (6º ano), a calibração de confiança foi menos precisa justamente nos itens mais difíceis (Fernández-Méndez; Maldonado-Recio; Contreras, 2024 — **evidência direta no domínio**). Não foi localizado estudo empírico direto comparando essas estratégias em crianças autistas em rotação mental 3D binária.
- **Diretrizes e salvaguardas para prototipagem futura:** (1) manter `"Não sei"` inicialmente **exclusivo do modo de treino** e preservar a **avaliação científica controlada estritamente binária**, independente de recompensas, pontuação e streaks; (2) separar rigorosamente **streak de gameplay** de **sequência experimental de acertos consecutivos** e reportar sempre acurácia condicional, cobertura, rendimento de acertos e taxa/padrão de abstenção; (3) registrar `ABSTAIN` explicitamente sob versionamento futuro da telemetria sem alterar silenciosamente o JSON 1.0; (4) **não** inflar multiplicadores de streak para forçar abstenção e **não** reduzir automaticamente a dificuldade após abstenções; (5) implementar como **opção experimental configurável** para comparação empírica controlada entre (i) binário com término na 1ª resposta, (ii) abstenção sem preservação de streak e (iii) abstenção com preservação de streak, condicionada à aprovação do orientador.

---

### 4.2. Sistema de Feedback, Streak e Pontuação

Quando a criança classifica corretamente uma peça, ela funciona de acordo com o projeto e pode ser incorporada ao processo de construção. O feedback deverá enfatizar a consequência dentro do mundo, evitando mensagens punitivas ou avaliações pessoais como “errado”, repreensão dos personagens ou perda de progresso.

Quando a classificação estiver incorreta, a peça simplesmente não funcionará para aquela finalidade. A criança não perde construções, moedas já obtidas ou pontos conquistados anteriormente.

Os quatro resultados e a consequência de cada um (LG-Gab-02, 03, 08 e 09; a contagem e o que vem depois do erro, conforme a implementação do aluno):

| Peça | Resposta | O que acontece | Conta para a construção |
| --- | --- | --- | --- |
| `MATCH` | serve | a peça encaixa no projeto (ícone de encaixe) | sim |
| `NON_MATCH` | não serve | recusa correta: a peça não é desta obra, e a obra segue para a peça seguinte da sequência | não |
| `MATCH` | não serve | erro: o habitante mostra a mesma peça de novo (ícone de volta) | não |
| `NON_MATCH` | serve | erro: a peça não encaixa; a fala dá uma de quatro explicações em ordem fixa (confusão, fabricação, transporte, semelhança), e a mesma peça volta | não |

Uma construção fecha com **5 peças**, e só o `MATCH` aceito soma; como a sequência da obra tem 5 `MATCH` e só avança com a resposta certa, a obra fecha no 10º estímulo. O erro não soma nem tira, e depois dele **a mesma peça volta**, até ser respondida certo; a tentativa registra a primeira resposta, o tempo dela e quantas vezes a peça foi apresentada (conforme a implementação do aluno). As falas têm até 8 palavras. No acerto, uma placa no alto mostra a streak (chama), os pontos (estrela) e o bônus, quando houver; no erro não aparece nada, nem “+0” nem a streak zerada. O saldo de moedas fica na Vila.

### 4.2.1. Streak

A **streak** representa exclusivamente acertos consecutivos:

- acerto: `streak + 1`;
- erro: `streak = 0`.

O tempo de resposta não reduz nem encerra a streak. Dessa forma, uma resposta correta, ainda que lenta, continua sendo tratada como correta.

### 4.2.2. Pontuação

Cada resposta correta concederá inicialmente **100 pontos-base**, aos quais será aplicado um multiplicador provisório de streak:

| Streak atual | Multiplicador inicial |
| ---: | ---: |
| 1–2 | ×1,00 |
| 3–4 | ×1,25 |
| 5–7 | ×1,50 |
| 8 ou mais | ×2,00 |

Os valores são parâmetros iniciais de balanceamento e deverão permanecer configuráveis.

### 4.2.3. Bônus de Agilidade

O jogo deverá incentivar a criança a responder assim que tiver encontrado a solução, mas sem utilizar cronômetro visível, contagem regressiva, barra de tempo, mensagens de urgência ou punição por demora.

Uma resposta correta poderá receber um **Bônus de Agilidade**, inicialmente limitado a **0–20 pontos adicionais**. O bônus:

- somente poderá ser concedido para respostas corretas;
- não interfere na streak;
- não reduz pontuação quando não obtido;
- não será apresentado como punição;
- não deverá utilizar um único limite absoluto de tempo para todas as tentativas;
- deverá considerar a dificuldade da tentativa e, futuramente, o padrão individual de resposta.

Os limiares temporais do bônus **não serão definidos antes do piloto**, e até lá o bônus fica **desligado**, com uma chave no painel do mediador; a regra provisória usa a mediana do RT dos acertos no mesmo ângulo (LG-Gab-10). A mecânica poderá ser implementada de forma parametrizável, mas a associação entre tempo e recompensa precisará ser calibrada empiricamente para reduzir o risco de incentivar uma estratégia excessivamente rápida em detrimento da acurácia.

### 4.2.4. Pontos e moedas

Os pontos representam o desempenho obtido durante o dia de jogo. Ao anoitecer, a pontuação acumulada será convertida em moedas. O dia fecha depois de **10 tentativas válidas** (o número exato é pendência do piloto) ou no fim da sessão; a tela de anoitecer mostra os pontos virando moedas e o saldo, e a sobra que não completa uma moeda não vira moeda (LG-Gab-11).

A relação inicial de implementação será:

**100 pontos = 1 moeda**

Esse valor permanecerá configurável durante o balanceamento.

As moedas serão utilizadas para **decoração e personalização da vila**, incluindo árvores, bancos, lagos, estradas, vegetação e outros elementos de cenário. Os preços iniciais vão de 1 a 5 moedas por item, e tirar um enfeite devolve o preço inteiro (LG-Gab-19). As construções funcionais principais não serão compradas com moedas; seu progresso ocorrerá por meio da gameplay de seleção de peças.

**Justificativa científica e de acessibilidade:**

O PPI registrou frustração relacionada ao aumento da dificuldade e à percepção de pontuação baixa em alguns participantes, recomendando enquadramento mais positivo do desempenho.

**Guiding Principle:** GP-03; DP-04.

**Hipótese de design:**

Recompensar acertos consecutivos e permitir um bônus secundário por respostas corretas ágeis pode sustentar o ritmo de jogo sem transformar tempo em uma condição de sucesso, desde que a influência da recompensa sobre a estratégia de resposta seja posteriormente avaliada.

**Origem PPI:** GP-03 deriva do PPI; streak, multiplicadores, Bônus de Agilidade e conversão de pontos são decisões específicas do presente jogo.

> **Ponto de validação:** feedback e recompensas podem modificar a estratégia utilizada na tarefa. O efeito da streak, do Bônus de Agilidade e da consequência narrativa deverá ser avaliado em piloto e em etapas posteriores de validação.

**Limpeza gratuita e personalização decorativa livre (decisão experimental / proposta futura — supera cobrança histórica).** A proposta mais recente de personalização decorativa gratuita (remoção gratuita de vegetação natural preexistente e posicionamento livre de itens decorativos na Vila futura) **supera** a proposta histórica de cobrar taxa para remoção de vegetação. Como a base aprovada de `LG-Gab-11` e `LG-Gab-19` prevê conversão de pontos em moedas (100 pontos = 1 moeda) e loja/reembolso de decoração (1 a 5 moedas), a conciliação entre a economia monetária aprovada (incluindo o conceito futuro do Mercado) e a personalização decorativa gratuita permanece como **conflito aberto para revisão do orientador** (§13).

**Ciclo visual vs. fechamento econômico.** O ciclo visual em quatro períodos implementado no gameplay dura **600 s** (10 minutos) e no menu principal dura **40 s** (`GalleryLightingCycle.cs`, §7.3). O fechamento econômico histórico de 10 tentativas válidas (`LG-Gab-11`) não está acoplado ao ciclo visual contínuo: transições de luz por si só não geram moedas nem encerram sessões. A conciliação definitiva entre o ciclo visual contínuo e o ritmo econômico/de sessão permanece aberta (§13).

---

### 4.3. Sistema de Progressão

A progressão será dividida em três dimensões independentes.

#### Progressão lúdica

O jogador desenvolve o reino, desbloqueia construções, encontra personagens e acessa novas experiências. Essa progressão deverá depender principalmente da participação no jogo, e não de desempenho cognitivo elevado.

As construções principais serão desenvolvidas pela mecânica de seleção de peças. As moedas obtidas a partir dos pontos serão utilizadas para personalização e decoração, evitando que baixo desempenho impeça a progressão estrutural do reino.

**População simbólica implementada (restaurada para crescimento por obra concluída no PR #604, 21/12/2026).** O HUD da Vila exibe um indicador numérico simbólico de população (`VillagePopulationPresenter.cs`), derivado estritamente de `GameSession.Population` (`TotalCompletedConstructions`): **`+1` habitante por obra concluída pelo jogador**, contando a Primeira Casa introdutória (`0` antes de concluir qualquer obra → `1` após a Primeira Casa → `2` a `6` ao completar Observatório, Ponte, Ferraria, Moinho e Museu; retorna a `0` ao reiniciar). A regra é **completamente independente** de pontuação acumulada (`ScoringConfig.asset`: base `100`, multiplicadores `×1,00 / ×1,25 / ×1,50 / ×2,00` para streaks `1–2 / 3–4 / 5–7 / 8+`, sem influência da velocidade de resposta), acurácia, streak ou telemetria, e não altera os aldeões ambientais renderizados na Vila (`VillagePrototype.cs` mantém os residentes ambientais da fase inicial com abrigo noturno gradual e ampliação de rotas sobre a Ponte quando concluída, sem crescimento por pontos e sem spawn dinâmico individual por obra concluída). A população atua exclusivamente como indicador ludo-narrativo de progressão, nunca como medida direta de capacidade cognitiva, critério de dificuldade ou validade científica. Expansão residencial adicional e eventual crescimento de aldeões individuais na cena permanecem futuros (§13, `G-09`).

#### Adaptação da demanda cognitiva

A adaptação utilizará inicialmente **acurácia** e **tempo de resposta** como indicadores principais. O sistema poderá manipular:

- magnitude da rotação;
- complexidade estrutural;
- similaridade do distrator.

A lógica inicial será:

**desempenho consistentemente confortável** → aumentar gradualmente a demanda;  
**desempenho compatível com desafio adequado** → manter parâmetros;  
**erros recorrentes combinados a tempos de resposta elevados** → reduzir gradualmente a demanda.

A adaptação ocorrerá de forma invisível para a criança. Não serão exibidos rótulos como “fácil”, “médio”, “difícil”, “nível 1” ou “regressão”.

Os limiares quantitativos e a janela de desempenho utilizada pelo algoritmo ainda dependem de piloto e deverão permanecer configuráveis.

**Ponto de partida e ordem (LG-Gab-06, provisório até o piloto):** a criança começa no estado fácil (ângulo de até 45°, complexidade baixa, menor similaridade do distrator), registrado como `a45-cLOW-s1`. Os três eixos têm os degraus ângulo 45 → 90 → 135 → 180°, complexidade `LOW` → `MID` → `HIGH` e similaridade 1 → 2 → 3. Janela de 8 tentativas válidas (`COMPLETED`); o histórico guarda o RT das últimas 40 tentativas válidas. **Sobe um degrau** com acurácia ≥ 85% na janela e RT mediano da janela ≤ a mediana do histórico; o eixo que sobe vem **em rodízio** — ângulo, complexidade, similaridade e de novo o ângulo —, a partir do eixo que subiu por último (o primeiro aumento é o do ângulo), pulando o eixo que já está no topo. **Desce um degrau** com acurácia ≤ 50% e RT mediano ≥ 1,25× a mediana do histórico, desfazendo o último aumento (o estado inicial não desce). Senão, mantém. Depois de subir ou descer, a janela recomeça vazia. O estado de adaptação (degraus, pilha dos aumentos, janela e histórico) é do reino da criança. Regra do protótipo validado, decidida pelo orientador em 26/11/2026. Como cada obra apresenta a sua sequência fixa de 10 (§4.1, conforme a implementação do aluno), até a pendência “Adaptação e sequência fixa” (§13) ser decidida o jogo registra o estado de adaptação recebido (`difficulty_state`), sem escolher a peça seguinte por ele.

**Execução da regra (v1.5, padrão CIATEC, decidido pelo orientador em 26/11/2026):** a regra desta seção é executada pelo **backend, via API**, e não pelo jogo. O jogo envia ao backend o registro de cada tentativa (acurácia, tempo de resposta, status e os metadados do estímulo, §11.4) e recebe os parâmetros da próxima tentativa (ângulo, complexidade, similaridade do distrator e o `difficulty_state`); aplica-os e grava o `difficulty_state` recebido. Enquanto a API não existe, um provedor local devolve sempre o estado inicial `a45-cLOW-s1`. A regra acima continua sendo a especificação: é o que o backend executa.

#### Adaptação de acessibilidade

Características que não fazem parte do construto, como volume, intensidade de animações, quantidade de estímulos ambientais e apoio multimodal, poderão ser ajustadas sem que isso seja tratado como avanço ou regressão cognitiva.

**Guiding Principles:** GP-02, GP-03, GP-04; DP-04 e DP-06.

**Hipótese de design:**

Separar progressão lúdica, dificuldade cognitiva e acessibilidade deverá permitir que o jogo responda às necessidades individuais sem transformar diferenças funcionais em uma hierarquia explícita de capacidade.

---

### 4.4. Onboarding Progressivo

O onboarding não será concentrado em um tutorial longo ou obrigatório. Na primeira entrada, o jogo apresentará uma animação curta demonstrando apenas o princípio necessário para iniciar a mecânica principal.

A sequência inicial deverá:

1. apresentar uma estrutura;
2. mostrar essa estrutura girando;
3. demonstrar visualmente que ela continua sendo a mesma peça apesar da mudança de orientação;
4. apresentar uma estrutura realmente diferente;
5. conduzir a criança por uma tentativa assistida.

Nos passos 1 a 4 a criança gira a peça à mão; no passo 5, não (é uma tentativa de treino, `TRAINING`, que não pontua nem entra na adaptação). As peças do tutorial são fixas. O botão **pular** fica à mostra desde o primeiro passo; o menu oferece **rever tutorial** quando há reino salvo, e um reino novo da mesma criança herda o tutorial já visto, que é guardado por código de criança (LG-Gab-13, G3).

A rotação explícita é apropriada durante o treinamento porque o objetivo, nesse momento, é ensinar a regra. Durante as tentativas válidas, porém, o jogador não poderá rotacionar livremente a referência ou o candidato, pois isso externalizaria parte da transformação que se pretende observar.

Depois que a criança puder jogar, novas funcionalidades serão ensinadas por **microtutoriais contextuais**, apresentados apenas quando forem desbloqueadas. A Vila, decoração, interiores de construções e outras funcionalidades não precisarão ser explicadas na primeira sessão.

O onboarding deverá combinar demonstração visual, símbolos, áudio complementar e texto simples, sem tornar a leitura obrigatória.

**Guiding Principle:** GP-01; DP-01.

**Hipótese de design:**

Ensinar somente a informação necessária no momento em que ela passa a ser utilizada poderá reduzir carga inicial e permitir que a criança comece a jogar rapidamente, mantendo os conteúdos secundários distribuídos ao longo da progressão.

**Onboarding visual implementado (v1.7-experimental — supera a proposta histórica do Castelo em v1.6; validação empírica pendente).** A proposta intermediária da v1.6 (construção do Castelo como extensão do tutorial em exatamente três trials `TRAINING`) foi **superada** pela decisão experimental final da **Primeira Casa como recompensa narrativa do tutorial** (`TrialUIRedesign-TechnicalRecord.md`, `ExperimentalFirstHouseProgression.md`), mantendo rastreabilidade tanto do requisito histórico `LG-Gab-12` (Observatório primeiro) quanto da proposta v1.6 do Castelo. O fluxo implementado e tecnicamente verificado ao selecionar **Novo jogo** é:

```text
Novo jogo
 → Narrativa visual (4 cartas ilustradas + Etapa 5 contínua in-engine na oficina)
 → Demonstrações passivas (6 casos alternados MATCH/NON_MATCH em TRAIN N1)
 → Prática guiada (2 casos: compatível e incompatível, com spotlight e balão de pensamento)
 → Prática independente (1 caso sem dicas corretivas)
 → Construção da Primeira Casa (Casa do Castelo, recompensa narrativa sem trials medidos)
 → Acesso livre à Vila jogável
 → Seleção e progressão regular das construções funcionais
```

- **Narrativa inicial controlada pela criança (`NarrativeIntroView.cs`):** 4 cartas ilustradas predominantemente não verbais (Carta 1: casa medieval em construção; Carta 2: aldeões trazendo peças geométricas; Carta 3: referência e candidato rotacionado em peça L de 4 cubos; Carta 4: criança imaginando rotação rígida da peça no balão de pensamento enquanto as peças físicas na mesa permanecem paradas), sem avanço automático e com suporte a mouse e teclado (`Enter`/`Espaço`/setas), seguidas pela **Etapa 5 in-engine** na própria oficina real (entrada dos aldeões pela porta em fila única, aproximação do primeiro aldeão ao balcão e revelação estacionária dos painéis `MODELO` e `PEÇA`).
- **Demonstrações passivas (`TutorialController.cs`, Tela 1):** 6 casos `TRAIN` alternando `MATCH` e `NON_MATCH` com rotação visual demonstrativa (as demonstrações 5 e 6 foram refinadas no PR #604 para peças lineares abertas sem ramificações e rotação `<= 90°`: `SM_C06_A3F0F3_MATCH_Y_090_R0` e `SM_C08_99EE0C_NON_MATCH_X_090_R1`). A seta de avanço normal só desbloqueia após exposição mínima intacta (com foco da janela) a **1 caso `MATCH` completo + 1 caso `NON_MATCH` completo**; paralelamente, conforme solicitação obrigatória do orientador no PR #604 (`LG-Gab-13`), o botão **`"PULAR"`** está disponível desde o 1º cartão narrativo e em todas as etapas subsequentes (mouse e teclado, acima do spotlight), produzindo de forma idempotente o mesmo estado de conclusão normal (Primeira Casa construída, `0` trials medidos, `0` pontos e `0` registros de telemetria).
- **Prática guiada e independente (`TutorialController.cs`, Tela 2):** 2 exercícios guiados (compatível e incompatível) usando componente reutilizável de spotlight (`TutorialSpotlightOverlay`) e balão de pensamento mostrando cópia imaginada, rotação rígida mental e comparação explícita dentro do balão (mantendo os painéis físicos 100% imóveis), com restauração da orientação original da peça antes da resposta guiada; em seguida, 1 caso de prática independente sem spotlight nem dicas corretivas (com interação explícita da criança, acessibilidade por teclado e foco inicial neutro).
- **Isolamento científico e validação pendente:** todo o onboarding gera `0` trials na telemetria, `0` pontos e `0` incrementos de streak; a Vila permanece inacessível durante o tutorial. A compreensão efetiva pela criança e a eficácia pedagógica desta sequência permanecem **hipóteses pendentes de validação empírica** (§13A). A opção *Rever tutorial* por código de criança (`LG-Gab-13`) e os microtutoriais contextuais futuros na Vila permanecem planejados, ainda não implementados.

---

## 5. DINÂMICAS — MDA: DYNAMICS

### 5.1. Arco de uma Sessão Típica e Loop Principal

Uma sessão deverá alternar momentos de narrativa, comparação visuoespacial, progressão e exploração. A duração total ainda não está definida e deverá ser determinada em protótipo e piloto. A sessão fecha sozinha em **10 tentativas válidas**, valor provisório que o mediador ajusta no painel (5, 10, 20, 30 ou sem limite); o número definitivo é do protocolo.

O loop principal será:

**NPC chega**  
→ **apresenta o contexto da construção**  
→ **Grande Livro de Projetos destaca uma única peça necessária**  
→ **referência e candidato são preparados**  
→ **tentativa de Mental Rotation**  
→ **registro da resposta**  
→ **consequência narrativa**  
→ **atualização de streak e pontos**  
→ **atualização do progresso da construção**  
→ **próximo NPC ou retorno à Vila**

Cada tentativa válida será composta pelos seguintes estados:

```text
TRIAL_SETUP
    ↓
TRIAL_ACTIVE
    ↓
RESPONSE_RECEIVED
    ↓
FEEDBACK
    ↓
TRIAL_END
```

**TRIAL_SETUP:** o sistema prepara a peça seguinte da sequência da obra, com referência, candidato, condição `MATCH/NON_MATCH`, ângulo, eixo e sentido da rotação (conforme a implementação do aluno), e registra a complexidade e a similaridade do distrator. Nenhum tempo de resposta é registrado nessa etapa.

**TRIAL_ACTIVE:** referência, candidato e controles de resposta aparecem integralmente. O cronômetro interno começa somente quando os dois estímulos estiverem completamente disponíveis e os controles de resposta estiverem habilitados. Não deverá existir animação de entrada dos estímulos após o início da medição.

**RESPONSE_RECEIVED:** a primeira resposta válida encerra a medição do tempo de resposta. Respostas posteriores não modificam o dado registrado.

**FEEDBACK:** o jogo apresenta a consequência narrativa da escolha e atualiza os elementos de recompensa.

**TRIAL_END:** os dados são armazenados e o fluxo segue para o próximo estado de gameplay.

A criança deverá poder pausar ou encerrar a sessão voluntariamente sem perda de progresso.

**Ritmo do ciclo (LG-Gab-07):** cada tela segue sozinha e um clique adianta: habitante 4 s, Livro 2,5 s, retorno 2,2 s, progresso 1,4 s; com a narração ligada, a tela dura no mínimo a fala.

**Pausa e saída (LG-Gab-05):** o mesmo botão, com o mesmo ícone, no mesmo canto, em todas as telas, inclusive no desafio, **menos no menu e nas configurações**, onde não há o que pausar. A pausa tem RETOMAR, CONFIGURAÇÕES e SALVAR E SAIR, que grava o reino e volta ao menu. **No desafio, a pausa é o botão VILA**, que leva à Vila com a obra parada; lá, RETOMAR volta à mesma peça (conforme a implementação do aluno).

**Ausência de resposta (LG-Gab-21):** aos 45 s sem resposta aparece uma pergunta neutra, com ícone nos dois botões e sem número (continuar ou parar); aos 75 s a tentativa fica `ABANDONED`. Continuar traz o próximo habitante com peça nova; parar fecha a sessão e mostra a Vila, sem tom de falha. O tempo em pausa não conta.

**Fila contínua de aldeões na oficina (implementado e tecnicamente verificado).** Em `TrialVillagerQueueView.cs` e `CharacterPortrait.cs`, a oficina apresenta uma fila única contínua de aldeões que entram pela porta e avançam até o balcão, mantendo **identidade visual FIFO persistente** em um pool reutilizável limitado (`1` aldeão ativo + `3` slots de espera = `16` materiais em pool fixo). O aldeão frontal aparece em cor plena e os em espera com escurecimento progressivo de profundidade. A fila é estritamente independente de `modelId`, condição `MATCH`/`NON_MATCH`, gabarito e quantidade restante de estímulos (nunca antecipa quantas peças faltam nem fornece pista de resposta). Sob a política **atualmente implementada** de repetição após erro, respostas incorretas, pausas voluntárias e interrupções técnicas **não** avançam a fila nem substituem a identidade do aldeão ativo; a promoção ocorre apenas após resposta correta. Caso a proposta futura de término na primeira resposta (§4.1) seja adotada em etapa posterior, a transição da fila deverá ser revisada em conjunto.

**Pausa, saída voluntária e interrupção no fluxo implementado.** Gabriel decidiu contra a inclusão de um botão dedicado de pausa e de uma tela separada de pausa na oficina de desafio (`TrialView` não contém botão de pausa nem de Configurações). Essa decisão **não** remove os mecanismos vigentes de segurança e interrupção: após a construção da Primeira Casa desbloquear a Vila (`GameSession.VillageUnlocked`), o jogador dispõe do botão contextual de retorno à Vila (`VILA`/castelo) que pausa o ensaio e preserva o progresso e o `trial_id`; durante o ensaio ativo permanecem operantes as interrupções automáticas por perda de foco, quadro >100 ms, redimensionamento de janela e timeout de 75 s (`TrialController.cs`), bem como a retomada pela Vila ou pelo Grande Livro e o retorno ao menu com confirmação a partir das Configurações da Vila. A conciliação entre ausência de botão dedicado de pausa, `LG-Gab-05` e `LG-Gab-21` (incluindo a pergunta neutra aos 45 s ainda não implementada em UI) segue registrada na §13.

---

### 5.2. Progressão Longitudinal e Construções

O reino deverá persistir entre sessões, permitindo que a criança reconheça construções desenvolvidas anteriormente e observe o impacto acumulado de sua participação.

A primeira versão considera dez construções funcionais principais:

1. Ponte;
2. Fazenda;
3. Moinho;
4. Observatório;
5. Museu;
6. Parque de Diversões;
7. Casas;
8. Laboratório;
9. Ferraria;
10. Mercado.

Quando mais de um projeto estiver disponível, o jogador poderá escolher qual deseja desenvolver. A primeira construção é o **Observatório**, e antes dela nenhuma outra começa (LG-Gab-12, conforme a implementação do aluno). Algumas construções terão dependências:

```text
PONTE
 ├── FAZENDA ───┐
 └── MOINHO ────┴── MERCADO

FERRARIA
 └── PARQUE DE DIVERSÕES

OBSERVATÓRIO, MUSEU, LABORATÓRIO, CASAS
 └── sem dependência
```

Observatório e Museu não têm pré-requisito, como nos dados do jogo (conforme a implementação do aluno); com isso o Laboratório deixou de ser requisito de outra construção, e a função dele é pendência (§13).

As dependências deverão ser representadas como dados configuráveis, e não como regras individuais espalhadas pela implementação.

As funções iniciais previstas são:

- **Ponte:** desbloqueia nova região e possibilita Fazenda e Moinho;
- **Fazenda:** modifica a paisagem e participa da cadeia necessária ao Mercado;
- **Moinho:** construção funcional e requisito do Mercado;
- **Mercado:** amplia a atividade do centro da vila;
- **Laboratório:** função no grafo pendente (§13);
- **Ferraria:** requisito do Parque de Diversões;
- **Observatório:** permite experiências relacionadas à observação astronômica; em determinados dias poderão aparecer Lua, planetas, cometas ou outros corpos celestes, acompanhados de nome e breve descrição;
- **Museu:** permitirá experiências expositivas, inicialmente com possibilidade de conteúdo relacionado a dinossauros;
- **Parque de Diversões:** reserva espaço para experiências lúdicas ou minigames futuros;
- **Casas:** contribuem para crescimento visual e populacional da vila.

A adaptação cognitiva ocorrerá paralelamente a essa progressão, sem ser representada como uma sequência explícita de capacidade ou inteligência.

**Vila e interiores na v1 (LG-Gab-16 e 22; conteúdo provisório, o de cada interior é do pesquisador):** a Vila é maior que a tela e se desloca por setas e arraste, dentro dos limites do mapa (43,75 × 27,08 unidades da cena, conforme a implementação do aluno); a outra margem do rio fica sob neblina até a Ponte. Observatório: 3 de 9 corpos celestes por dia de jogo, com nome e descrição curta; Museu: 5 dinossauros e 2 fósseis; Parque: 2 brinquedos que a criança liga e desliga. Cada construção concluída traz um habitante novo à Vila, até 5; os habitantes têm aparência neutra e constante. O habitante que traz cada peça é sorteado pelo modelo da peça, e a mesma peça traz sempre o mesmo habitante (conforme a implementação do aluno). Com todas as construções prontas, a Vila oferece REINICIAR, que começa um reino novo do mesmo código (conforme a implementação do aluno).

#### Estado consolidado — Primeira Casa, obras jogáveis, Vila autoral e Grande Livro (v1.7-experimental)

**Primeira Casa como recompensa do tutorial (implementado e tecnicamente verificado; supera a proposta v1.6 do Castelo e diverge de `LG-Gab-12`).** Ao concluir o tutorial visual (§4.4), a **Primeira Casa** (`Casa do Castelo`, posicionamento `g4-House` em `VillageAuthoring.unity`) é construída automaticamente como recompensa narrativa (`GameSession.TryCompleteInitialTutorialHouse()`, idempotente), sem acrescentar trials medidos, pontos ou streak. A transição para a Vila executa foco calmo de câmera sobre o lote, revelação animada da casa, breve sinal visual positivo (selo verde, sem texto/partículas excessivas/diálogo obrigatório) e retorno à visão geral da Vila com controles liberados. Essa estrutura é mantida separada tanto da futura expansão residencial quanto das obras funcionais medidas. O requisito anterior `LG-Gab-12` (Observatório obrigatório como primeira obra) e a proposta intermediária v1.6 (Castelo em 3 trials de treino) ficam preservados no histórico para decisão do orientador (§13).

**Construções funcionais jogáveis vs. lotes artísticos em cena (verificado em `Kingdom.asset` e `VillageAuthoring.unity`).** O jogo registra atualmente **5 construções funcionais jogáveis** em `Kingdom.asset`, cada uma com `10` estímulos (`5 MATCH` / `5 NON_MATCH`), `requiredPieces = 5` e `BuildingStimulusProfile` provisório no banco `e4-bank-1.0.0`:

| Construção | Status no código (`Kingdom.asset`) | Pré-requisito atual implementado | Faixa provisória (`e4-bank-1.0.0`) | Interação própria implementada |
| --- | --- | --- | --- | --- |
| **Observatório** (`Observatorio`) | **Jogável** (10 trials medidos) | Nenhum (após Primeira Casa) | `L1–L2` | Sim (`ObservatoryView` — abre ao clicar na obra pronta ou pelo Grande Livro) |
| **Museu** (`Museu`) | **Jogável** (10 trials medidos) | Nenhum (após Primeira Casa) | `L2–L3` | Não (proposta futura) |
| **Ferraria** (`Ferraria`) | **Jogável** (10 trials medidos) | Nenhum (após Primeira Casa) | `L3–L3` | Não (proposta futura) |
| **Ponte** (`Ponte`) | **Jogável** (10 trials medidos) | Nenhum (após Primeira Casa) | `L3–L4` | Libera acesso visual/travessia à margem externa e desbloqueia Moinho |
| **Moinho** (`Moinho`) | **Jogável** (10 trials medidos) | **Ponte** (`prerequisite = Ponte`) | `L4–L5` | Não (proposta futura) |
| **Fazenda**, **Laboratório**, **Mercado**, **Parque de Diversões** | **Somente lotes artísticos** em `VillageAuthoring.unity` (**não jogáveis** em `Kingdom.asset`) | Não cadastrados no gameplay medido atual | — | Não (propostas futuras) |

**Grafo futuro proposto (NÃO implementado nem aprovado formalmente):** mantém-se registrada para futura avaliação a cadeia proposta **`Ponte → Moinho → Fazenda → Mercado`** (com `Mercado` mantendo dependência de Fazenda e Moinho, e `Ferraria → Parque de Diversões` conforme grafo histórico aprovado), preservando-se todas as regras de dependência aprovadas enquanto não houver autorização formal.

**Organização implementada da Vila autoral vs. propostas futuras de personalização.** A cena `Assets/Scenes/VillageAuthoring.unity` (carregada aditivamente por `Village.unity` a partir de `Kingdom.unity`) implementa os estados **Inicial** e **Concluída** sobre uma grade isométrica lógica de **`28 × 28`** células para o perímetro interno (`Town`, `x ∈ [-14..13]`, `y ∈ [-12..15]`), integrando Castelo central com escada elevada de 4 degraus, rio e Ponte, lotes funcionais reservados com âncoras compartilhadas (`InitialArt`/`CompletedArt`), áreas residenciais e decorativas, vegetação interna moderada e externa abundante, vias conectadas, ordenação de profundidade por contato no solo (`GroundOrder`), revelação centrada na âncora do lote e validação espacial (`0` erros e `4` avisos de acesso indireto alcançável via gramado interno em `Jardim` ×2, `House` e `Rustica`). O **Editor da Vila** (`VillageAuthoringWindow`, edição por fase, pintura de vias, snapping e Undo/Redo) está **implementado como ferramenta de desenvolvimento**, ao passo que a **edição/personalização da Vila pelo jogador** permanece **não implementada** (proposta futura: sistema híbrido de caminhos com vias estruturais protegidas e caminhos decorativos livres, colocação gratuita de decoração/vegetação, remoção gratuita de vegetação natural, expansão residencial e eventual evolução visual de cerca de madeira para muralhas de pedra — sem inventar limiares populacionais, fórmulas de muralha ou economia final).

**Grande Livro de Projetos (`GLP-01` — implementado e tecnicamente verificado).** Implementado em `GreatBookView.cs` e `GreatBookProjectState.cs` como um manuscrito medieval ilustrado de duas páginas sobreposto à Vila (página esquerda: catálogo visual em grade `2×3` com paginação condicional para >6 obras; página direita: ilustração dominante da obra selecionada e ação contextual). Opera exclusivamente como projeção somente leitura de `GameSession` e `KingdomDefinition` (sem máquina de estados paralela nem impacto na telemetria). Comunica visualmente quatro estados — **Disponível** (silhueta preta + iniciar via diálogo de confirmação existente), **Bloqueado** (silhueta preta + cadeado + faixa visual de pré-requisito no estado real), **Em andamento** (desenho em tinta sépia com lavagem progressiva uniforme de aquarela + 5 orbes de progresso + retomar ensaio pausado) e **Concluído** (ilustração colorida completa + selo discreto; entrada no Observatório preservada quando pronto, e Primeira Casa exibida como concluída sem trials medidos). Todas as seis ilustrações arquitetônicas são originais em estilo manuscrito medieval, fiéis às obras da Vila sem copiar seus sprites; em particular, o **Museu** apresenta relevo pétreo de esqueleto de dinossauro em perfil lateral no frontão com cabeça voltada para a esquerda (`C2–C4.1`). Suporta navegação completa por mouse e teclado (`AccessibleButton` / `UIKeyboardNavigator`, `Esc` para fechar).

#### Proposta futura — experiências específicas das construções (NÃO implementadas, exceto tela atual do Observatório)

Mantêm-se registradas como propostas de design para etapas futuras experiências visuais, exploratórias, não punitivas, sem dependência obrigatória de leitura e estritamente separadas dos trials medidos de Mental Rotation (interiores de casas em prioridade secundária):

| Construção | Proposta futura de experiência | Situação atual |
| --- | --- | --- |
| **Observatório** | Observação e descoberta de corpos celestes (planetas, estrelas, astros) com explicações curtas e narração opcionais. | Tela básica implementada (`ObservatoryView`); expansão de conteúdo pendente (`LG-Gab-16`). |
| **Museu** | Exploração de dinossauros, fósseis e artefatos com inspeção visual e animações (texto/narração opcionais). | Planejada (não implementada). |
| **Laboratório** | Mistura livre de líquidos coloridos ficcionais, reações visuais (bolhas, fumaça, brilho) e experimentação sem combinação obrigatória nem punição. | Planejada (não implementada; papel no grafo pendente). |
| **Fazenda** | Plantio, rega, acompanhamento de crescimento e colheita exploratória. | Planejada (não implementada). |
| **Ferraria** | Experimentação com materiais, fornalha, bigorna e descoberta de ferramentas. | Planejada (não implementada). |
| **Moinho** | Acionamento de mecanismos, engrenagens e processamento visual de grãos. | Planejada (não implementada). |
| **Mercado** | Produtos, mercadores e descoberta/aquisição de itens decorativos — **requer conciliação** com a proposta mais recente de personalização decorativa gratuita (§4.2.4 e §13). | Planejada (não implementada). |
| **Parque de Diversões** | Atrações recreativas interativas e observação de habitantes usando brinquedos. | Planejada (não implementada). |
| **Ponte** | Acesso e exploração de novas regiões além do rio. | Travessia/desbloqueio do Moinho implementados; expansão exploratória planejada. |
| **Casas** | Personalização opcional de interiores (prioridade secundária; evitar narrativas longas dependentes de leitura). | Planejada (não implementada). |

---

### 5.3. Calibração da Demanda Cognitiva

Como não há objetivo terapêutico definido, esta subseção descreve a calibração da **demanda cognitiva**.

As variáveis iniciais de dificuldade serão:

- magnitude da rotação;
- complexidade estrutural;
- similaridade do distrator.

A complexidade estrutural será representada internamente por um parâmetro contínuo:

**`complexity_score = 0.0 a 10.0`**

Para facilitar comunicação e organização dos estímulos:

| Intervalo | Classificação operacional |
| --- | --- |
| 0,0–3,9 | baixa complexidade |
| 4,0–6,9 | média complexidade |
| 7,0–10,0 | alta complexidade |

Essa escala é um instrumento interno de autoria e **não uma medida psicométrica validada**. O cálculo definitivo deverá considerar propriedades mensuráveis do estímulo, como quantidade de componentes, ramificações, mudanças de direção e complexidade perceptiva da silhueta. Os pesos ainda serão definidos após a produção dos primeiros estímulos e testes piloto.

A similaridade do distrator permanecerá como dimensão distinta da complexidade. Assim, uma estrutura simples poderá ter um distrator altamente semelhante, enquanto uma estrutura complexa poderá ter um distrator relativamente distinto.

Quando o sistema identificar dificuldade persistente, combinando erros recorrentes e tempos de resposta elevados em relação ao histórico do próprio jogador, poderá reduzir gradualmente a complexidade, utilizar rotações menos exigentes ou diminuir a similaridade do distrator. Quando o desempenho se mostrar consistentemente confortável, essas dimensões poderão ser aumentadas de maneira gradual.

Os limiares matemáticos, a janela de tentativas considerada e a ordem exata em que as variáveis serão modificadas ainda dependem de piloto.

---

## 6. EXPERIÊNCIA PRETENDIDA — PLAYER EXPERIENCE

### MDA: AESTHETICS

O framework MDA diferencia as regras e sistemas implementados das dinâmicas que emergem durante a interação e da experiência percebida pelo jogador.

Para este jogo, as dimensões mais relevantes são:

**Fantasy:** assumir responsabilidade sobre um reino em construção e acompanhar sua transformação.

**Discovery:** encontrar novos espaços, construções, atividades e habitantes ao longo das sessões.

**Expression:** influenciar o desenvolvimento do reino por meio de escolhas de construção e, futuramente, personalização.

**Challenge:** solucionar comparações visuoespaciais que permaneçam adequadas ao nível atual do jogador, sem pressão temporal explícita.

**Narrative:** reencontrar habitantes, acompanhar pequenas histórias e compreender por que determinada construção é necessária.

**Sensation:** observar um mundo progressivamente mais vivo, com mudanças ambientais, animações e uso das estruturas construídas.

A experiência pretendida é que a criança perceba que está ajudando o reino dela a crescer, e não estar realizando uma bateria de testes.

Na direção experimental, descoberta inclui tanto regiões ligadas pela Ponte quanto interações próprias de cada obra. Expressão inclui casas e personalização. Crescimento visível e população simbólica são formas candidatas de comunicar evolução. O efeito sobre interesse e compreensão deve ser observado com crianças em PPI e testes de usabilidade, conforme §13A.

---

## 7. ELEMENTAL TETRAD

### 7.1. Mechanics — Regras e Sistemas

O loop principal é composto por apresentação de uma peça, consulta ao projeto, comparação mental, decisão e consequência no reino.

Mecânicas complementares incluem:

* construção progressiva;
* recursos e moedas;
* streak de acertos;
* exploração;
* escolha entre possíveis construções;
* desbloqueio de novas atividades;
* adaptação gradual de dificuldade.

Na revisão experimental, fundação, ocupação da grade, circulação, personalização e população são sistemas lúdicos propostos em torno do loop descrito. Interiores e exploração são opcionais. As regras de sequência, resposta, repetição após erro e adaptação continuam sendo as da base científica (§§4.1 a 4.3 e 11).

**Restrições da população e do paradigma:**

* leitura não pode ser requisito para compreender a mecânica;
* cor não pode revelar a resposta experimental;
* interação motora deverá ser simples;
* não haverá cronômetro visível pressionando a criança;
* a peça não poderá ser livremente rotacionada durante o trial;
* a resposta não poderá depender da interpretação social de um personagem.

---

### 7.2. Story — Narrativa e Contexto

O jogador participa do desenvolvimento de uma pequena comunidade. Habitantes chegam com materiais e peças encontradas, fabricadas ou transportadas para as obras do reino.

Uma peça incorreta não significa necessariamente que o personagem está mentindo. A narrativa poderá explicar incompatibilidades por confusão, erro de fabricação, transporte ou semelhança entre estruturas.

Isso permite que personagens mantenham identidade e personalidade sem criar uma mecânica baseada em suspeita social.

**Restrições da população:**

A narrativa não deverá depender de leitura extensa, compreensão de ironia ou interpretação correta de expressões sociais para que a tarefa principal seja executada.

A construção do Castelo durante o treino dá um marco concreto à fundação. A relação Moinho–Fazenda contextualiza a preparação de grãos para os animais. Esses vínculos ajudam a comunicar as funções do mundo por ações e elementos visuais. A criança pode compreender e realizar a tarefa central sem precisar interpretar essas relações narrativas.

---

### 7.3. Aesthetics — Visual, Som e Sensação

A direção visual utilizará **pixel art** como linguagem predominante. O jogo combinará duas composições principais.

Na **Vila**, o mundo será representado em perspectiva pseudo-isométrica ou 2.5D construída com assets bidimensionais, permitindo visualizar o conjunto do reino de forma semelhante a jogos de construção com câmera elevada. Não será necessário implementar um ambiente tridimensional navegável. A criança poderá deslocar a área visualizada para observar regiões específicas da vila.

Nas **interações com NPCs**, a apresentação será frontal e bidimensional, com composição de interface inspirada em jogos de inspeção: o personagem apresenta o contexto e, no momento da comparação, referência e candidato passam a ocupar o foco principal da tela.

Durante `TRIAL_ACTIVE`, elementos decorativos animados deverão ter sua saliência reduzida, evitando competição visual com os estímulos experimentais.

*Grow Island* pode ser utilizado apenas como **referência visual exploratória** para simplicidade de leitura do cenário e progressão de um espaço que se transforma, sem que isso seja tratado como evidência de adequação ao público infantil.

A cor poderá contribuir amplamente para a estética, mas não poderá identificar a resposta correta. Diferenças cromáticas entre referência e candidato podem alterar a dificuldade da discriminação, portanto a estrutura geométrica deverá permanecer como informação relevante.

O áudio deverá enriquecer ambientação e feedback, mas poderá ser reduzido ou desativado. Na v1: duas músicas, sete efeitos, nenhum som durante a comparação, e narração das falas por voz sintética provisória (LG-Gab-20).

**Restrições da população:**

- contraste visual adequado;
- controle de volume;
- ausência de informação indispensável exclusivamente sonora;
- redução de estímulos simultâneos durante a tarefa;
- efeitos ambientais configuráveis quando possível;
- detalhes decorativos não podem funcionar como pistas para a orientação dos estímulos.

#### Consolidação experimental — identidade visual, personagens, ambiente, tempo e fauna (v1.7-experimental)

**Identidade visual autoral e inventário de assets (implementado e tecnicamente verificado; não 100% autoral).** A direção estética estabelecida adota pixel art de fantasia medieval minimalista, legível e coerente entre menu, Vila, oficina, Grande Livro e interfaces secundárias, utilizando arquivos gráficos reais inspecionáveis (PNGs importados como sprites reutilizáveis com filtro `Point` e prefabs modulares, sem desenhos geométricos genéricos em runtime como arte final). As grandes categorias produzidas em arte autoral incluem: construções medievais com silhuetas e proporções coerentes (Castelo, Observatório, Museu, Ferraria, Ponte, Moinho, lotes de Fazenda/Laboratório/Mercado/Parque e casas), cercas e muralhas modulares, vias pavimentadas e rurais, terreno e margens, vegetação, mobiliário urbano, iluminação contextual (tochas, postes, janelas, braseiros) e elementos de interface (molduras de madeira/pergaminho, cursores dourados, relógio sol/lua, Grande Livro, ícones minimalistas de Configurações). **Ressalva obrigatória de governança (auditoria C5):** o projeto **não** possui 100% de assets autorais — persistem dependências legadas de terceiros referenciadas em cenas/prefabs (21 sprites de fauna legada em `VillageAuthoring.unity` e 343 sprites legados Mana Seed em `PortraitLibrary.asset`/`CharacterPortrait.prefab`, além de pendências documentadas em [ThirdPartyAssets.md](ThirdPartyAssets.md)).

**Representação de personagens — oficina vs. Vila (implementado e tecnicamente verificado; validação de viés pendente).** Distinguem-se dois sistemas intencionalmente separados:
1. **Aldeões frontais modulares da oficina e tutorial (`48×64 px`, `VillagerCatalog.asset`, `VillagerLayerRenderer.cs`):** arquitetura modular por camadas (Corpo, Rosto, Vestimenta, Cabelo) com shader de remapeamento de paleta (`VillagerPaletteSwap.shader`), **Protótipo Facial A** (olhos e nariz discretos, **sem boca, sem sobrancelhas e sem animação facial expressiva**), 6 tons de pele, 3 variantes faciais, 5 cores de olhos, 9 estilos de cabelo (8 penteados + calvo), 7 cores de cabelo, 5 vestimentas medievais × 4 quadros de caminhada e 6 paletas de roupas (**153.900** combinações visualmente distintas). O gerador `VillagerAppearanceGenerator` opera com `System.Random` isolado e sacolas embaralhadas cegas à condição experimental (sem qualquer vínculo com `modelId`, `MATCH`/`NON_MATCH`, rotação ou complexidade). A auditoria quantitativa sintética realizada em C2–C4 (`ExperimentalC2C4Consolidation.md`, 500 sessões × 50 trials = **25.000** ocorrências) registrou **8.346** apresentações de tons claros, **8.307** intermediários e **8.347** escuros (~1/3 por grupo), atendendo ao objetivo de distribuição equilibrada entre grupos claros, intermediários e escuros; contudo, essa verificação estrutural e estatística **não** equivale a demonstração empírica de ausência de viés com crianças.
2. **Aldeões minimalistas da Vila (`10×18 px @ 96 PPU`, escala aprovada `1,75×`):** preservam o estilo minimalista coerente com a escala arquitetônica da Vila, expandido em AN-01 para **36 variantes reutilizáveis** (6 tons de pele × 6 cores de camisa com contraste no colarinho) distribuídas por quadrado latino independente da seleção científica, aplicadas consistentemente no menu principal e na Vila jogável.

**Tempo ambiental, iluminação contextual e congelamento científico (`GalleryLightingCycle.cs`, `TrialEnvironmentController.cs`).** O sistema sincroniza Vila e janela da oficina em **quatro períodos contínuos** — **Amanhecer** (tons rosados suaves, luzes artificiais desligando gradualmente), **Tarde** (iluminação diurna natural), **Entardecer** (tons alaranjados/dourados quentes) e **Noite** (ambiente azulado legível, janelas quentes, tochas flamejantes, postes e projeções de luz no solo ancoradas exclusivamente a emissores reais visíveis, sem luzes órfãs). Os ciclos implementados e verificados são de **40 s** no menu principal e **600 s** no gameplay. O relógio ambiental é estritamente independente do RT científico (`Time.realtimeSinceStartupAsDouble`): durante comparações ativas (`TRIAL_ACTIVE`), estabilização pré-revelação (`0,15 s`), feedback, tutoriais e perda de foco, tanto o relógio ambiental quanto animações decorativas (nuvens, estrelas cadentes, aldeões) **congelam sem acumular nem compensar tempo** (*zero catch-up*) ao retomar nas transições permitidas entre aldeões ou na Vila. O ciclo visual contínuo não se confunde com o fechamento econômico histórico de 10 trials (`LG-Gab-11`; conflito registrado em §13).

**Circulação orgânica de habitantes e fauna autoral (`AN-01` / `C2–C4.1`).** Ao anoitecer, residentes da Vila recolhem-se gradualmente (sem *despawn* arbitrário) caminhando pela rede de vias e acessos até abrigos concluídos (`VillagePatrolNavigation`), preservando identidade e percurso diurno enquanto abrigados (incluindo subida e descida ordenada pela escada de 4 degraus do Castelo com oclusão adequada) e reemergindo gradualmente ao amanhecer. A fauna ativa utiliza **seis espécies autorais** em pixel art (`VillageAnimalEcosystem`, perfis `Species_*.asset`), todas com representação direcional em **4 direções** (vistas Sul/Norte + espelhamento horizontal), comportamento orgânico por espécie (caminhar, repousar, pastar/bicar, nadar, voar/pousar), evasão de terreno/obstáculos, RNG ambiental isolado, modulação noturna e pausa sob `ReducedMotion`:
- **Permitidas no interior da Vila (`Town`):** apenas **Galinha** (pátio interno e quinta externa) e **Passarinho** (jardins internos/externos, voo com pequena sombra oval projetada no solo exclusivamente durante o voo).
- **Restritas ao exterior da Vila (`!Town`):** **Ovelha** (pasto oeste), **Vaca** (campina rural sul), **Pato** (exclusivamente água — rio e lago) e **Cervo da Mata** (mata leste). Nenhuma espécie terrestre/aquática possui sombra individual no solo.

**Cenário da oficina de desafio (`TrialView`, `Trial.prefab`).** Composição frontal medieval com parede de madeira/reboco, arco de porta à esquerda, janela sincronizada com o céu/Sol/Lua/nuvens/estrelas (e estrelas cadentes ocasionais à noite quando `ReducedMotion` está desligado), balcão de madeira em primeiro plano com oclusão natural da cintura dos aldeões, painéis estacionários `MODELO` e `PEÇA` à direita (com molduras neutras de pergaminho), botões de resposta somente por ícone — **`X` vermelho à esquerda** (`NAO_SERVE`) e **check verde à direita** (`SERVE`) — preservando as dimensões de acessibilidade (`LG-Gab-14`), indicadores visuais circulares de progresso de peças da obra e retorno visual não textual (check verde no acerto; seta circular âmbar neutra na repetição após erro), sem rotação manual do estímulo e com navegação completa por mouse e teclado (foco inicial neutro).

---

### 7.4. Technology — Plataforma, Implementação e Assets

**Plataforma:** Unity (decidido pelo orientador em 26/11/2026).

**Builds:** Windows (v1.5; WebGL e Android saíram, “pra simplificar”).

**Dispositivo-alvo:** PC com Windows 10/11, tela de 1366×768 a 1920×1080, mouse e teclado (decidido pelo orientador em 26/11/2026, v1.5).

**Modo:** single player.

**Interação:** seleção discreta por interface, com mouse e teclado.

A especificação lógica deverá permanecer independente da engine sempre que possível. Definição das tentativas, parâmetros dos estímulos, streak, pontuação, dependências de construções, telemetria, configurações e progressão deverão ser representados como dados e regras configuráveis.

A tecnologia escolhida deverá permitir registrar de forma consistente as condições apresentadas em cada tentativa e caracterizar adequadamente a precisão temporal caso o tempo de resposta seja utilizado em análise científica.

A produção experimental usará arquivos de arte inspecionáveis para construções, interface e decoração. Desenhos genéricos gerados em runtime servem somente como provisórios. Código pode montar Tilemaps, posicionar arte, animar sprites e configurar prefabs. Preservar arquivos originais e registrar autoria, origem e licença ou condições de uso da arte externa ou gerada. O conjunto científico segue um fluxo de produção e validação separado (§11.1 e Anexo A, Bloco 12).

---

## 8. MAPEAMENTO LM-GM

O modelo LM-GM propõe mapear objetivos de aprendizagem ou avaliação às mecânicas que efetivamente os operacionalizam, evitando que o conteúdo científico fique separado da experiência de jogo.

| Objetivo científico / educacional     | Mecânica de jogo                                     | Como operacionaliza                                                                         | Princípio     |
| ------------------------------------- | ---------------------------------------------------- | ------------------------------------------------------------------------------------------- | ------------- |
| Evocar transformação visuoespacial    | Comparação entre projeto e peça                      | O jogador precisa decidir se duas representações correspondem à mesma estrutura sob rotação | DP-01         |
| Evitar dependência de leitura         | Tutorial demonstrativo e interface pictográfica      | A regra pode ser aprendida observando exemplos e ações                                      | GP-01         |
| Reduzir interferência sensorial       | Configurações de áudio e foco visual durante o trial | Estímulos não essenciais podem ser reduzidos sem alterar a regra                            | GP-02 / GP-05 |
| Manter engajamento diante do erro     | Progressão sem perda acumulada                       | Erros encerram a streak, mas não destroem o progresso do reino                              | GP-03 / DP-04 |
| Ajustar demanda ao indivíduo          | Progressão adaptativa                                | Dificuldade pode diminuir diante de erros persistentes e respostas demoradas                | GP-04 / DP-06 |
| Sustentar motivação longitudinal      | Construção persistente                               | Trials contribuem para mudanças permanentes no mundo                                        | DP-05         |
| Favorecer autonomia                   | Escolha de construções e exploração                  | O jogador influencia o desenvolvimento do próprio reino                                     | DP-05         |
| Evitar demanda social não relacionada | Separação entre interação com NPC e comparação       | Personagem contextualiza a tarefa, mas não fornece a resposta                               | DP-03         |
| Incentivar ritmo sem pressão explícita | Bônus de Agilidade secundário | Respostas corretas ágeis podem receber bônus pequeno sem alterar a streak ou impor cronômetro | GP-03 / DP-04 |
| Transformar desempenho em personalização | Conversão de pontos em moedas | Pontos do dia são convertidos em recurso usado apenas para decoração | DP-04 / DP-05 |

**Correspondência experimental.** Casas, decoração, população simbólica, exploração e experiências próprias das obras são possibilidades lúdicas ligadas a expressão, curiosidade e autonomia (§§4.3, 5.2 e 6). O mapa de operacionalização de Mental Rotation continua sendo a comparação entre projeto e peça. Progresso urbano, atividades opcionais e quantidade de habitantes não produzem um resultado científico nem substituem precisão, tempo e validade da resposta.

---

## 9. PERSONAS E REQUISITOS DERIVADOS

As personas abaixo são perfis funcionais sintetizados a partir do PPI disponível. Como o PPI investigou outro jogo, elas são consideradas **personas contextuais provisórias** e deverão ser revisadas após testes específicos deste protótipo.

### 9.1. Persona 1 — Criança com maior autonomia digital

**Identificação funcional:** criança com TEA com boa autonomia em dispositivos digitais e capacidade de compreender regras simples após pouca ou nenhuma demonstração.

**Ciclo PPI de origem:** PPI TEA v1.0 — Fase 1.

**Contexto de uso:** no PPI original, participantes S1 utilizaram tecnologia com maior autonomia e compreenderam rapidamente a mecânica apresentada.

**Requisitos derivados:**

* não obrigar tutorial longo quando a criança já demonstra compreensão;
* oferecer acesso rápido ao gameplay;
* permitir aumento gradual de desafio sem retirar possibilidade de ajuste;
* manter personalização sensorial disponível mesmo para usuários autônomos.

**Guiding Principles relacionados:** GP-01, GP-02, GP-04.

**Impacto nas decisões:** Seções 4, 5, 10 e 11.

**Status de validação:** válida como perfil contextual do PPI; ainda não validada no jogo de Mental Rotation.

---

### 9.2. Persona 2 — Criança que se beneficia de instrução concreta e maior controle de frustração

**Identificação funcional:** criança com necessidade maior de demonstração visual e que pode apresentar frustração diante de dificuldade ou pontuação percebida como baixa.

**Ciclo PPI de origem:** PPI TEA v1.0 — Fase 1.

**Contexto de uso:** o PPI registrou recomendação de instrução visual mais concreta para o participante S2 e elevada competitividade/frustração com pontuação em uma sessão.
**Requisitos derivados:**

* tutorial demonstrativo disponível;
* feedback positivo e compreensível;
* evitar perda significativa de progresso após erro;
* possibilidade de diminuir a demanda quando a dificuldade estiver persistentemente elevada.

**Guiding Principles relacionados:** GP-01, GP-03, GP-04.

**Impacto nas decisões:** Seções 4, 5, 10 e 11.

**Status de validação:** válida como perfil contextual; requer avaliação específica neste jogo.

---

### 9.3. Persona 3 — Criança com necessidade elevada de suporte e redução de estímulos

**Identificação funcional:** criança que pode necessitar de maior mediação para compreender uma atividade nova e apresentar maior sensibilidade à complexidade da interação ou do ambiente.

**Ciclo PPI de origem:** PPI TEA v1.0 — Fase 1.

**Contexto de uso:** participantes S3 do PPI original necessitaram de mediação intensa. É importante ressaltar que parte dessa dificuldade estava diretamente associada à abstração da captura de movimento e, portanto, não pode ser automaticamente transferida para uma tarefa baseada em seleção simples.

**Requisitos derivados transferíveis:**

* fornecer demonstração clara antes da atividade;
* reduzir estímulos simultâneos durante o núcleo da tarefa;
* permitir interrupção e pausa sem penalização;
* manter configurações sensoriais acessíveis.

**Guiding Principles relacionados:** GP-01, GP-02, GP-05, GP-06.

**Impacto nas decisões:** Seções 4, 10 e 11.

**Status de validação:** válida apenas como perfil de referência contextual; a adequação deste jogo a participantes com necessidade elevada de suporte ainda precisa ser investigada.

---

## 10. INTERFACE E ACESSIBILIDADE

### 10.1. Princípios de Interface

A interface deverá procurar remover barreiras que não fazem parte do construto de Mental Rotation.

A compreensão da tarefa não deverá depender exclusivamente de leitura, áudio, cor ou precisão motora. Durante os trials, a interface deverá favorecer a percepção das estruturas que realmente precisam ser comparadas, enquanto elementos narrativos e ambientais assumem menor saliência.

Essa abordagem se aproxima dos princípios de UDL, que recomendam múltiplos meios de representação, e do design centrado no ser humano descrito pela ISO 9241-210:2019.

---

### 10.2. Requisitos de Acessibilidade por Domínio

**Visual:**

* contraste suficiente entre peças e fundo;
* objetos grandes o bastante para inspeção confortável;
* referência e candidato claramente identificáveis;
* ausência de cor como única informação necessária;
* redução de movimento e elementos competitivos durante a comparação;
* evitar detalhes locais que permitam solucionar a tarefa sem transformação mental.

Mental Rotation permanece, contudo, uma tarefa essencialmente visuoespacial. A versão atual não deverá ser apresentada como plenamente acessível a pessoas cegas; uma versão tátil ou baseada em outra modalidade exigiria investigação própria.

**Auditivo:**

* áudio não será indispensável;
* instruções importantes terão equivalente visual;
* volume poderá ser ajustado ou silenciado;
* efeitos sonoros funcionarão como complemento.

**Motor:**

* interação baseada em controles simples;
* áreas de seleção suficientemente grandes: SERVE e NÃO SERVE com ícone e rótulo e pelo menos 2,3 cm no notebook de 11,6"; cada peça ocupa cerca de 37% da altura da tela (LG-Gab-14) — a área de desenho da peça, com a escala do modelo fixa entre as vistas, de modo que a peça visível fica com cerca de 21% da altura na mediana (decidido pelo orientador em 08/12/2026);
* ausência de necessidade de movimentos rápidos;
* ausência de arraste preciso, desenho ou manipulação motora fina como requisito para a decisão principal.

**Linguístico:**

* português simples;
* textos curtos;
* instruções apoiadas por demonstração;
* mecânica principal executável por criança ainda não plenamente alfabetizada.

**Social e cognitivo:**

Habitantes serão importantes para a identidade do mundo, mas nenhuma resposta dependerá de expressão facial, contato visual, emoção, direção do olhar, tom de voz ou percepção de mentira.

Meta-análise de estudos de eye-tracking encontrou diferenças médias na distribuição da atenção para estímulos sociais em participantes autistas, especialmente em cenas de maior conteúdo social, embora revisões também ressaltem que essas diferenças são dependentes do contexto e não universais.

Assim, a decisão não é remover pessoas do jogo, mas impedir que processamento social seja necessário para solucionar Mental Rotation.

**Cultural:**

Ainda não há evidência específica do PPI suficiente para definir requisitos culturais deste universo narrativo. Representação visual, linguagem, personagens e referências culturais deverão ser avaliados em ciclos posteriores.

**Aplicação implementada e recursos futuros de DUA (v1.7-experimental).** Estão implementados e tecnicamente verificados: navegação por mouse e teclado com foco visível de alto contraste e restauração de foco (`UIKeyboardNavigator`, `AccessibleButton`), cursores dourados consistentes (`MenuView`, `VillageCursorController`), preferência persistente de **Movimento reduzido** (`GamePreferences.ReducedMotion`, pausando apenas animações decorativas sem alterar estímulos nem demonstrações de rotação mental), controles independentes de volume/mudo de Música e Efeitos (`GameAudioRouter`), modo `Tela cheia`/`Janela` e confirmações seguras com foco inicial em cancelar (`ActionConfirmationDialog`). **Recursos futuros de Desenho Universal para a Aprendizagem (NÃO implementados — DUA pleno ainda não alcançado):** explicações textuais contextuais opcionais, narração em áudio opcional, controles de ajuda acionados voluntariamente, microtutoriais contextuais com spotlight seletivo nas mecânicas futuras da Vila, produção e integração de clipes musicais e efeitos sonoros (`AudioSource` prontos, sem arquivos `.wav`/`.ogg` ainda produzidos), além das opções planejadas de alto contraste e ampliação até 1,5× (`LG-Gab-17`). Qualquer assistência futura opcional jamais poderá revelar soluções durante trials medidos ou comprometer silenciosamente a validade experimental. A interface de desafio conserva os critérios de dimensão e apresentação de `LG-Gab-14` (decisão de 08/12/2026).

---

### 10.3. Telas, Estados e Fluxo de Navegação

O fluxo inicial será:

```text
MENU (código da criança)
 ├── CONTINUAR          (só com reino salvo)
 ├── JOGAR / NOVO REINO (o novo reino pede confirmação)
 ├── REVER TUTORIAL     (só com reino salvo)
 ├── CONFIGURAÇÕES     (com o volume)
 └── SAIR               (fecha o jogo)
        ↓
CARREGAMENTO
        ↓
APRESENTAÇÃO DA VILA
        ↓
TUTORIAL VISUAL INICIAL
        ↓
CORE GAMEPLAY
```

Após a conclusão da primeira construção, será desbloqueado o acesso regular à **Vila**.

O menu começa pela escolha do **código da criança**: cada código tem o seu reino (LG-Gab-04). Com o código escolhido, o menu mostra CONTINUAR (só com reino salvo), JOGAR ou NOVO REINO (este pede confirmação, porque apaga o reino atual; o tutorial já visto continua visto), REVER TUTORIAL (só com reino salvo) e CONFIGURAÇÕES; sem código, só CONFIGURAÇÕES. O adulto abre o **painel do mediador** por Ctrl+Shift+M ou pelo botão discreto **“adulto”** do menu (os três toques no canto saíram na v1.5, com o PC como único dispositivo); nele vê a sessão, encerra-a por desconforto, protocolo ou outro motivo, com o motivo gravado, liga o Bônus de Agilidade e ajusta o limite de tentativas da sessão (LG-Gab-15). O painel do pesquisador, que era uma aba desse mesmo painel, saiu na v1.5 com a exportação (§11.4). No Windows, o menu tem SAIR, que fecha o jogo. SALVAR E SAIR da pausa grava o reino e volta ao menu (decidido pelo orientador em 26/11/2026). O fechamento pelo navegador ou pelo sistema se referia aos builds WebGL e Android, retirados do escopo na v1.5. As **configurações** são do aparelho e valem para todo reino: música 0,6, efeitos 0,8, voz 1, menos animação, menos ambiente, alto contraste, ampliação das peças até 1,5× e leitura das telas por voz (LG-Gab-17).

Os estados principais previstos são:

```text
MENU
CONFIGURATIONS
LOAD_GAME
INTRO
TUTORIAL
NPC_DIALOG
PROJECT_VIEW
TRIAL_SETUP
TRIAL_ACTIVE
RESPONSE_RECEIVED
FEEDBACK
CONSTRUCTION_PROGRESS
VILLAGE_VIEW
BUILDING_INTERIOR
DECORATION_MODE
PAUSE
```

O fluxo principal da mecânica será:

```text
NPC_DIALOG
    ↓
PROJECT_VIEW
    ↓
TRIAL_SETUP
    ↓
TRIAL_ACTIVE
    ↓
RESPONSE_RECEIVED
    ↓
FEEDBACK
    ↓
CONSTRUCTION_PROGRESS
    ↓
NPC_DIALOG ou VILLAGE_VIEW
```

Na Vila:

```text
VILLAGE_VIEW
 ├── observar áreas
 ├── acessar decoração
 ├── selecionar construção
 └── entrar em construções disponíveis
          ↓
     BUILDING_INTERIOR
```

Os tutoriais posteriores deverão funcionar preferencialmente como camadas contextuais sobre os estados existentes, em vez de interromper o jogo com sequências obrigatórias extensas.

Wireframes e organização espacial definitiva das telas ainda serão produzidos em etapa posterior.

#### Interfaces implementadas na consolidação experimental (v1.7-experimental)

**Menu principal (`MenuView.cs`, `Menu.prefab`).** Exibe a Vila concluída como fundo animado ao vivo em câmera fixa (rio à esquerda, reino à direita, ciclo ambiental contínuo de **40 s** com fumaça suave sem cintilação, chamas de tochas, iluminação noturna coerente e abrigo gradual de aldeões à noite), sem interação direta com o cenário nem geração de sessão de telemetria. Apresenta o título medieval, cursores dourados (seta/mão), link institucional do **CIATec** no canto inferior esquerdo e navegação completa por mouse e teclado (`Setas ↑/↓`, `Enter`/`Espaço`, recuperação de foco e bloqueio de tecla mantida pressionada), pulando automaticamente ações desabilitadas:

| Opção (ordem vertical) | Estado atual implementado |
| --- | --- |
| **Novo jogo** | Funcional — inicia relógio de gameplay, abre sessão de telemetria (`trials = []`) e inicia o onboarding visual (§4.4). |
| **Continuar** | Desabilitado intencionalmente (persistência de reino por código de criança planejada, ainda não implementada). |
| **Configurações** | Funcional — abre o modal unificado `SettingsView` (sem linha "Voltar ao menu", preservando a composição original do menu sem engrenagem redundante). |
| **Créditos** | Desabilitado intencionalmente (planejado). |
| **Sair** | Funcional — abre confirmação unificada `ActionConfirmationDialog` ("Sair do jogo?", cancelar à esquerda) antes de encerrar no Windows. |

*(Permanecem planejados e ainda não implementados no menu: seleção de código da criança `LG-Gab-04`, botão "Rever tutorial" `LG-Gab-13` e painel do mediador `LG-Gab-15`.)*

**HUD minimalista da Vila (`VillageHUD.cs`, `VillageConstructionDialog.cs`, `VillageWorld.cs`).** Mantém a Vila como foco visual absoluto, eliminando placares redundantes, contadores de dias, contadores de obras ou poluição textual:
- **Topo esquerdo:** engrenagem minimalista de **Configurações** (abre `SettingsView` com opção contextual "Voltar ao menu").
- **Topo centro:** **relógio visual sol/lua** (`VillageDayNightClock`) sincronizado em tempo real com `GalleryLightingCycle`.
- **Topo direito:** **indicador simbólico de população** (ilustração autoral de dois aldeões + número centralizado, `+1` habitante por obra concluída contando a Primeira Casa, independente de pontos, §4.3).
- **Canto inferior esquerdo:** botão do **Grande Livro de Projetos** (`GreatBookView`, §5.2).
- **Lateral direita (vertical):** botões de **zoom `+`**, **zoom `-`** e **centralizar câmera** (além de arraste por mouse, roda do mouse, `WASD` e teclas direcionais sem conflito com navegação de UI).
- **Canto inferior direito:** botão contextual de **retornar ao ensaio** (visível exclusivamente quando existe um ensaio pausado).
- **Marcadores e diálogos de construção:** lotes não concluídos exibem marcador compacto de silhueta (sem rótulos de texto no mundo); ao clicar, `VillageConstructionDialog` mostra a obra disponível (com check verde / `X` vermelho) ou bloqueada (com pré-requisitos visuais em silhueta/tinta conforme o estado real). Após concluída, a obra remove completamente o marcador para não obstruir construções adjacentes; o **Observatório** concluído mantém área de clique cobrindo toda a estrutura para entrada em `ObservatoryView`.

**Configurações e interfaces secundárias (`UI-S01` / `UI-S01.1` — `SettingsView`, `ActionConfirmationDialog`, `KingdomCompletionBanner`).**
- **Configurações unificadas:** modal central em pergaminho medieval acessível pelo Menu e pela engrenagem da Vila; controles independentes de **Música** e **Efeitos sonoros** em 5 níveis com ícones autorais minimalistas **sem moldura circular** e ícones dedicados de mudo (sem sobrepor cruz duplicada); seletor bidirecional com setas horizontais **`Tela cheia` ↔ `Janela`** (sem caixa de marcação); alternador de **Movimento reduzido**; linha contextual **Voltar ao menu** (somente durante sessão ativa, exigindo confirmação); botão `X` vermelho de fechamento (`Esc` restaura o foco de origem). Preferências persistidas via `PlayerPrefs` (`GamePreferences.cs`).
- **Confirmação unificada (`ActionConfirmationDialog`):** utilizada para **Sair do jogo**, **Voltar ao menu** (encerra telemetria e limpa sessão) e **Reiniciar o reino**; coloca sempre `X` vermelho (cancelar) à esquerda, check verde (confirmar) à direita e foco inicial seguro em cancelar.
- **Conclusão de obra e Reino Completo:** revelação calma de construção com sinal positivo breve (respeitando `ReducedMotion`); ao concluir as 5 obras funcionais (`FinalVillage`), câmera panorâmica + banner discreto `"Reino Completo!"` (`KingdomCompletionBanner`) sem pontuações numéricas, notas, rankings, tempos ou reinício forçado (permitindo exploração livre e botão **Reiniciar** com confirmação).
- **Oficina de desafio (`TrialView`):** descrita em §5.1 e §7.3; sem botão de pausa nem de Configurações (decisão de Gabriel), mantendo retorno à Vila (`VILA`) após a Primeira Casa e todas as proteções de interrupção/foco.

---

## 11. PARÂMETROS DE FASE E PROGRESSÃO

### 11.1. Variáveis de Gameplay e Experimentais

| Variável | Tipo / valores iniciais | Função |
| --- | --- | --- |
| **`match_condition`** | `MATCH` / `NON_MATCH` | Define se referência e candidato correspondem à mesma estrutura |
| **`rotation_angle`** | 45°, 90°, 135°, 180° (o 225° do conjunto original entra como 135° no sentido contrário; o 0° é pendência, §13) | Magnitude angular inicial |
| **`rotation_direction`** | CW / CCW | Sentido da rotação para ângulos aplicáveis |
| **`complexity_score`** | 0,0–10,0 | Complexidade estrutural operacional |
| **`distractor_similarity`** | parametrizável | Similaridade entre referência e candidato `NON_MATCH` |
| **`reaction_time_ms`** | inteiro ≥ 0 | Tempo entre ativação completa do trial e primeira resposta válida |
| **`accuracy`** | booleano | Indica acerto ou erro |
| **`streak`** | inteiro ≥ 0 | Quantidade de acertos consecutivos |
| **`base_points`** | 100 inicialmente | Pontos-base por acerto |
| **`streak_multiplier`** | 1,00–2,00 inicialmente | Multiplicador definido pela streak |
| **`agility_bonus`** | 0–20 inicialmente | Bônus secundário para resposta correta ágil |
| **`day_points`** | inteiro ≥ 0 | Pontuação acumulada no dia |
| **`coins`** | inteiro ≥ 0 | Recurso utilizado para decoração |
| **`trial_status`** | `COMPLETED`, `PAUSED`, `INTERRUPTED`, `ABANDONED` | Define validade da tentativa |
| **`trial_type`** | `TRAINING` / `VALID` | Distingue treino de tentativa utilizada para análise |
| **Duração da sessão** | a definir | Depende de protótipo e piloto |
| **Quantidade de tentativas** | a definir | Depende de protocolo e tolerabilidade |
| **Tentativas por dia de jogo** | 10 tentativas válidas (provisório; LG-Gab-11) | Afeta economia e ritmo do ciclo dia/noite |

Todos os valores de gameplay deverão permanecer configuráveis durante prototipagem e balanceamento.

**Catálogo experimental integrado (`e4-bank-1.0.0`, E1–E6).** O banco de 266 identidades Shepard–Metzler simplificadas (`5.264` configurações aceitas em pares casados, §4.1) substituiu os 50 modelos antigos em produção preservando eixos (`X, Y, Z`), ângulos nominais (`45°–225°`), paridade `MATCH/NON_MATCH` (25/25), ordem de apresentação, critérios de resposta, medição de RT (`Time.realtimeSinceStartupAsDouble`), limites de interrupção (`45 s / 75 s`) e contrato JSON 1.0. A qualidade estética e a verificação geométrica/computacional não substituem a validação psicométrica empírica pendente (§13A).

### 11.2. Critérios de Progressão, Regressão e Interrupção

| Evento | Critério conceitual atual |
| --- | --- |
| **Aumento da demanda** | Desempenho consistentemente confortável, combinando boa acurácia e tempos de resposta compatíveis com o próprio histórico. Limiar ainda a definir. |
| **Manutenção** | Desempenho compatível com desafio adequado, sem evidência suficiente para modificar a demanda. |
| **Redução da demanda** | Erros recorrentes combinados a tempos de resposta elevados poderão reduzir complexidade, magnitude da rotação e/ou similaridade do distrator. |
| **Interrupção voluntária** | A criança poderá pausar ou encerrar a sessão sem perda de progresso. |
| **Interrupção técnica** | Perda de foco do aplicativo ou evento que comprometa a medição invalida o RT da tentativa. |
| **Ausência prolongada de resposta** | Após limite ainda a ser calibrado, o jogo poderá perguntar de forma neutra se a criança deseja continuar. |
| **Interrupção por desconforto** | Em uso supervisionado, sinais relevantes de desconforto ou desengajamento justificam encerramento da atividade. Critérios formais dependem do protocolo posterior. |
| **Interrupção do protocolo** | A definir no protocolo de validação. |

Não haverá contagem regressiva visível. O tempo de resposta será registrado internamente.

Aumento, manutenção e redução da demanda são decididos pelo backend, via API (v1.5, §4.3); o jogo aplica os parâmetros recebidos.

### 11.2.1. Validade da tentativa

Cada tentativa terá um dos seguintes estados:

- **`COMPLETED`** — resposta obtida normalmente; RT pode ser utilizado;
- **`PAUSED`** — jogador abriu voluntariamente a pausa durante a tentativa;
- **`INTERRUPTED`** — aplicativo perdeu foco, ocorreu interferência técnica ou o mediador encerrou a sessão pelo painel durante a tentativa;
- **`ABANDONED`** — ausência prolongada de resposta seguida de encerramento da tentativa.

Tentativas `PAUSED`, `INTERRUPTED` e `ABANDONED` não deverão ter seu tempo interpretado como tempo cognitivo de Mental Rotation.

A tentativa `PAUSED` que recebe resposta depois da pausa conta para o jogo, não para a ciência: o acerto soma streak, pontos (sem Bônus de Agilidade) e peça na obra, e o erro zera a streak; ela **não** entra na adaptação, nem na contagem do dia, nem no limite da sessão. Regra do protótipo validado, decidida pelo orientador em 26/11/2026.

A janela, a iluminação, a fila e a chegada planejadas não podem fornecer pistas sobre gabarito ou comprometer início de medição, tempo ativo, aceitação da resposta, pausa, retomada e interrupção. A correlação já documentada entre a aparência do habitante e o modelo, que pode predizer a condição, continua uma pendência (§13 e [Pendências P04, P05 e seção E](Pendencias.md)). População, recompensas, exploração e decoração não alteram o critério científico de validade nem passam a comandar a adaptação.

### 11.3. Faixas de Fase por Perfil

Não serão estabelecidas faixas de dificuldade fixas com base apenas em diagnóstico ou nível de suporte.

A futura calibração deverá utilizar o desempenho observado e necessidades funcionais. Informações de PPI poderão orientar configurações iniciais de acessibilidade, mas não deverão ser tratadas como equivalentes à capacidade cognitiva individual.

### 11.4. Telemetria mínima por tentativa

Cada tentativa deverá registrar, no mínimo:

```text
session_id
trial_id
trial_type
stimulus_reference_id
stimulus_candidate_id
match_condition
rotation_angle
rotation_direction
complexity_score
distractor_similarity
difficulty_state
response
accuracy
reaction_time_ms
trial_status
streak_before
streak_after
base_points
streak_multiplier
agility_bonus
points_earned
timestamp_start
timestamp_end
```

O `difficulty_state` grava o estado da adaptação recebido do backend (§4.3; o provedor local, até a API) no formato `a<ângulo máximo>-c<LOW|MID|HIGH>-s<1|2|3>`, como `a45-cLOW-s1`, o estado inicial (decidido pelo orientador em 26/11/2026, como no protótipo validado).

Configurações relevantes de acessibilidade, plataforma, dispositivo e versão do jogo deverão estar associadas à sessão quando puderem influenciar a interpretação dos dados.

**Histórico de LG-Gab-18, anterior à v1.5 (26/11/2026).** A decisão original previa um arquivo local por sessão, exportação pelo painel do pesquisador e uso do código escolhido no menu como código de participante da telemetria. A exclusão dos dados de um código apagaria as sessões gravadas, preservando o reino. O envio a servidor era de outro momento.

**Nota da v1.5 (decidido pelo orientador em 26/11/2026):** a exportação pelo painel do pesquisador e a exclusão dos dados de um código saíram do jogo: os dados vão pela telemetria para o backend, e ética, consentimento e dados são tratados fora do jogo (CEP e backend). O jogo grava a telemetria em arquivo local, pronta para o envio ao backend.

**Contrato em uso nesta revisão.** O formato implementado é o [JSON local](TrialTelemetry.md) (promovido para `schema_version = "2.0"` em novas sessões integradas ao banco `e4-bank-1.0.0`, preservando arquivos históricos `1.0` intocados), com IDs locais, condições, metadados, estados, pausas, tempo ativo e **todas as respostas aceitas no registro bruto**, incluindo erros e repetições. A referência à primeira resposta válida descreve seleção para análise, sem descartar tentativas do registro. A lista de campos acima é a especificação científica, com itens ainda a conciliar com a coleta em uso. A base de adaptação por backend da v1.5 não autoriza envio pelo experimento nesta etapa, que mantém a persistência local. Menu, treinamento e atividades complementares ficam fora de `trials`.

**Início da sessão de telemetria (aprovado pelo orientador — v1.6.1) e contrato final `schema_version = "2.0"` (revisão PR #604 — 21–23/12/2026).** A sessão de telemetria local (`session_<id>.json`, gravação atômica) inicia quando o jogador seleciona **Novo jogo** no menu principal, evitando sessões vazias. A partir da integração do banco `e4-bank-1.0.0`, novas sessões gravam o contrato final aprovado **`schema_version = "2.0"`** porque `model_id` mudou de significado semântico (passando dos 50 `TrialModel` legados `0..49` para o índice base `0..265` de `ShepardMetzlerStimulusBank.identities`). Por decisão final do orientador (23/12/2026), os seis campos aditivos experimentais de E5 (`stimulus_catalog_version`, `stimulus_id`, `presentation_config_id`, `reference_orientation_preset`, `effective_disparity_degrees`, `provisional_complexity_level`) foram **removidos** do JSON de sessão; todas as informações subjacentes permanecem disponíveis no catálogo interno `e4-bank-1.0.0`, no qual `(model_id, condition, rotation_axis, rotation_angle_degrees)` identifica cada apresentação de forma inequívoca (`50/50` em produção e `5.264/5.264` no banco). **Regra obrigatória:** qualquer alteração na ordem das peças do banco ou no mapeamento `model_id → stimulus_id` exige obrigatoriamente um novo `schema_version`. Arquivos históricos `1.0` e arquivos experimentais pré-lançamento `2.0` (que ainda continham as seis chaves) permanecem intocados e nunca são migrados silenciosamente. O menu, a narrativa inicial, o tutorial (concluído ou pulado), a construção da Primeira Casa e as interações na Vila/Grande Livro/Configurações permanecem fora de `trials`. Integração com API e seleção adaptativa seguem **adiadas para 2027**. Na proposta futura (adiada) de protocolo com abstenção (§4.1), qualquer inclusão de `ABSTAIN` exigirá novo versionamento explícito.

---

## 12. REQUISITOS TÉCNICOS CONSOLIDADOS

| Domínio | Requisito | Prioridade | Origem |
| --- | --- | --- | --- |
| Científico | Apresentar exatamente uma referência ativa e um candidato por tentativa | Crítica | Paradigma / DP-01 |
| Científico | Balancear condições `MATCH` e `NON_MATCH` no conjunto de tentativas | Crítica | Paradigma / decisão metodológica |
| Científico | Registrar RT somente após estímulos e controles estarem completamente disponíveis | Crítica | Integridade científica |
| Científico | Registrar apenas a primeira resposta válida | Crítica | Integridade científica |
| Científico | Invalidar RT de tentativas pausadas, interrompidas ou abandonadas | Crítica | Integridade científica |
| Científico | Impedir rotação manual dos estímulos durante tentativa válida | Crítica | DP-01 |
| Científico | Manter tentativas de treinamento separadas das tentativas válidas | Crítica | Integridade científica |
| Científico | Registrar parâmetros efetivamente apresentados em cada tentativa | Crítica | Integridade científica |
| Funcional | Implementar Grande Livro de Projetos como referência narrativa e funcional | Alta | Decisão de design |
| Funcional | Permitir construção e persistência do reino | Alta | DP-05 |
| Funcional | Representar dependências entre construções por dados configuráveis | Alta | Decisão de design |
| Funcional | Construções devem desbloquear experiências ou mudanças perceptíveis do mundo | Alta | DP-05 |
| Feedback | Implementar streak baseada somente em acertos consecutivos | Alta | GP-03 / decisão de design |
| Feedback | Erro reinicia streak sem retirar progresso acumulado | Alta | GP-03 / DP-04 |
| Feedback | Implementar multiplicadores de streak configuráveis | Média | Decisão de design |
| Feedback | Implementar Bônus de Agilidade independente da streak | Média | Decisão de design / hipótese |
| Economia | Converter pontos do dia em moedas com taxa configurável | Média | Decisão de design |
| Economia | Utilizar moedas somente para decoração na primeira versão | Média | DP-04 / DP-05 |
| Acessibilidade | Onboarding não pode depender exclusivamente de leitura | Alta | GP-01 |
| Acessibilidade | Informações essenciais não podem depender exclusivamente de áudio | Alta | GP-02 |
| Acessibilidade | Cor não pode determinar a resposta correta | Crítica | DP-02 / WCAG |
| Acessibilidade | Permitir controle de áudio | Alta | GP-02 |
| Acessibilidade | Reduzir estímulos visuais simultâneos durante a tarefa | Alta | GP-05 |
| Acessibilidade | Não utilizar cronômetro visível ou pressão temporal explícita | Alta | GP-03 / decisão metodológica |
| Motor | Resposta deve exigir interação simples e de baixa precisão | Alta | Decisão de acessibilidade |
| Social | NPC não pode fornecer pistas sobre a resposta pela aparência ou comportamento | Crítica | DP-03 |
| Progressão | Adaptação de dificuldade não pode ser determinada apenas por diagnóstico | Crítica | GP-04 / DP-06 |
| Progressão | Adaptação deverá considerar inicialmente acurácia e RT | Alta | Decisão de design |
| Progressão | Ângulo, complexidade e similaridade do distrator devem ser parametrizáveis | Alta | DP-06 |
| Autonomia | Jogador deve poder pausar ou interromper sem perda de progresso | Alta | GP-06 |
| Interface | Implementar Vila pseudo-isométrica com elementos 2D | Alta | Direção visual |
| Interface | Implementar interação principal de NPC em composição 2D frontal | Alta | Direção visual |
| Assets | Registrar origem, autor e licença de todo asset externo | Alta | Governança técnica |
| Tecnológico | Manter regras centrais independentes da engine sempre que possível | Alta | Decisão atual |
| Tecnológico | Caracterizar precisão temporal da plataforma antes de uso científico do RT | Crítica | Integridade científica |

**Aplicação à consolidação v1.7-experimental.** Os requisitos consolidados acima seguem vigentes como referência formal. Os avanços técnicos de C1–C5 (Vila autoral, HUD minimalista, oficina e fila FIFO, tutorial não verbal + Primeira Casa, aldeões modulares/Vila `1,75×`, Grande Livro, Configurações/UI secundária, fauna AN-01 e banco de estímulos `e4-bank-1.0.0`) estão **implementados e tecnicamente verificados** na branch experimental, mas as divergências listadas na §13 exigem aprovação do orientador e validação empírica antes de substituírem requisitos formais da base v1.5.

---

## 13. LACUNAS E DECISÕES PENDENTES

| Lacuna / Decisão pendente | Impacto | Ação necessária | Responsável |
| --- | --- | --- | --- |
| **Posição formal no Triple Diamond** | Campo obrigatório do GLIDE ainda incerto | Confirmar classificação com coordenação do framework | Pesquisador responsável / coordenação |
| **PPI específico do jogo de Mental Rotation** | PPI atual informa população, mas foi conduzido em outro jogo | Realizar ciclo específico com o protótipo | Equipe de pesquisa |
| **Plataforma final** | Afeta interface, desempenho, precisão temporal e estratégia de distribuição | Decidida: Unity, com build para PC (Windows, mouse e teclado) (decidido pelo orientador em 26/11/2026; WebGL e Android saíram na v1.5) | — |
| **Contexto de uso** | Afeta autonomia, supervisão e protocolo | Definir se uso prioritário será escolar, supervisionado, domiciliar ou híbrido. Já decidido: um reino por código de criança, que serve à escola e à casa (LG-Gab-04) | Coordenação científica |
| **Forma final dos estímulos** | Pode comprometer validade caso permita atalhos perceptivos | Produzir e testar conjunto infantil de estímulos; os estímulos do conjunto original mantêm a rotação em x, y e z (LG-Gab-01, conforme a implementação do aluno) | Pesquisador responsável / equipe científica |
| **Cálculo definitivo do `complexity_score`** | Afeta organização dos estímulos e adaptação | Definir métricas e pesos após primeiros protótipos | Equipe científica |
| **Escala de similaridade dos distratores** | Afeta diretamente a dificuldade | Definir método operacional de classificação | Equipe científica |
| **Algoritmo de adaptação** | Limiares e janela de desempenho ainda não definidos | Calibrar com dados de piloto; provisório na §4.3 (LG-Gab-06), executado pelo backend via API (v1.5) | Equipe científica / dados |
| **Critério do Bônus de Agilidade** | Recompensa temporal pode alterar estratégia de resposta | Definir limiares após observar distribuição de RT e acurácia; até lá, desligado (LG-Gab-10) | Equipe científica |
| **Limite para tentativa abandonada** | Necessário para diferenciar RT cognitivo de ausência/interrupção | Estimar a partir de piloto; provisório: pergunta aos 45 s, abandono aos 75 s (LG-Gab-21) | Equipe científica |
| **Duração das sessões** | Pode afetar fadiga, engajamento e quantidade de dados | Avaliar em piloto com crianças | Equipe científica |
| **Quantidade de tentativas por sessão** | Afeta confiabilidade e tolerabilidade | Definir no protocolo; provisório: 10, ajustável no painel do mediador (§5.1) | Equipe científica |
| **Tela de assentimento da criança** | A regra é comum aos jogos da IC e não foi decidida; o protótipo validado não tem a tela | Decidir se existe, quando aparece e o que grava | Orientador (pendência) |
| **Quantidade de tentativas por dia de jogo** | Afeta ciclo dia/noite e economia | Valor provisório 10 (LG-Gab-11); confirmar no piloto | Game design |
| **Valores definitivos de pontos, multiplicadores e moedas** | Afetam engajamento e economia | Simular e rebalancear após definição do ritmo de jogo | Game design |
| **Efeito do feedback narrativo** | Pode produzir aprendizagem ou alterar estratégia entre tentativas | Avaliar em piloto | Equipe científica |
| **Efeito da streak e do Bônus de Agilidade na frustração** | Pode aumentar engajamento ou competitividade | Avaliar em PPI/teste de protótipo | Equipe de pesquisa |
| **Validade da gamificação** | Gamificação pode modificar desempenho em Mental Rotation | Comparar com tarefa de referência em etapa posterior | Equipe científica |
| **Minigames das construções** | Escopo secundário ainda indefinido | Definir somente após estabilização do core | Game design |
| **Assets específicos** | Direção visual definida, mas pacotes ainda não escolhidos | Levantar opções gratuitas e documentar licenças | Desenvolvimento / design |
| **Acessibilidade para deficiência visual severa** | Paradigma possui dependência visuoespacial intrínseca | Delimitar escopo e estudar alternativas, se aplicável | Coordenação científica |
| **Precisão temporal da plataforma** | Necessária para interpretação científica do RT | Caracterizar no PC (Windows) | Equipe de desenvolvimento |
| **Adaptação e sequência fixa** | A adaptação (§4.3) escolhe a peça por ângulo, complexidade e similaridade, mas cada obra tem uma sequência fixa de 10 (§4.1, conforme a implementação do aluno) | Decidir se a adaptação escolhe a peça (e então as obras tiram peças de um conjunto comum, com peças e malhas geradas por código) ou só registra o estado; até lá, o jogo só registra o estado recebido do backend (v1.5) | Orientador (pendência) |
| **0° e o outro sentido de 45° e 90°** | O conjunto original não tem 0° nem 45° e 90° no sentido contrário (§4.1) | Decidir se entram, e como, sem quebrar a sequência fixa de cada obra | Orientador / equipe científica (pendência) |
| **Habitante e gabarito** | O habitante sai do modelo da peça, e cada modelo do conjunto original aparece numa condição só: o mesmo habitante volta sempre com a mesma resposta, o que pode virar pista (§10.2, §12) | Decidir se o sorteio muda ou se o risco fica registrado para o piloto | Orientador (pendência) |
| **Função do Laboratório** | Com Observatório e Museu sem pré-requisito, o Laboratório não libera nada (§5.2) | Dar ao Laboratório um papel no grafo ou deixá-lo sem dependentes | Orientador (pendência) |

### Conflitos e decisões experimentais — Rastreabilidade da revisão do orientador no PR #604 (21/12/2026)

> **Prioridades definidas pelo orientador (21/12/2026):** (1) **fechar o Core primeiro** (salvamento persistente por código da criança `US-03.2`, fim de sessão/mediador `US-04.3`, recursos sonoros `T-08.2.1` e build jogada do começo ao fim `US-04.4`); (2) somente após o Core fechado, avançar para as demais obras; (3) **adiar** regras e dados novos (decoração, protocolo `"Não sei"`, novos níveis de dificuldade e campos adicionais na telemetria); (4) **API e dificuldade adaptativa adiadas para 2027**, preservando por ora as peças e a dificuldade fixas por obra.

| ID / Tema | Base formal (`v1.5` / `LG-Gab`) vs. Estado atual pós-ajustes PR #604 | Status de aprovação do orientador (21/12/2026) |
| --- | --- | --- |
| **G-01 — Primeira Casa após tutorial vs. Observatório primeiro (`LG-Gab-12`)** | Primeira Casa (`g4-House`, 0 trials) construída ao concluir ou pular o tutorial, liberando Observatório, Museu, Ferraria e Ponte em qualquer ordem. | **Aprovada explicitamente** pelo orientador no PR #604. |
| **G-02 — Tutorial visual sem giro manual + botão "Pular" desde o início (`LG-Gab-13`)** | Tutorial sem rotação manual (4 cartas + Etapa 5 + 6 demos passivas com 5ª/6ª simplificadas para peças abertas `<= 90°` + 2 guiados + 1 prática), agora com **botão `"PULAR"` restaurado desde o início**. | **Parcialmente aprovada / corrigida:** demonstrações sem rotação manual aprovadas; `"Pular"` desde o início restaurado conforme solicitação obrigatória; `"Rever tutorial"` e marca persistente no save seguem futuros (`#550`). Validação pedagógica infantil segue pendente (`#603`). |
| **G-03 — Pausa pelo botão `VILA` vs. tela de pausa e pergunta de 45 s (`LG-Gab-05`, `LG-Gab-21`)** | Pausa da tentativa pelo botão `VILA` preservada; pergunta pictográfica aos 45 s (`#508`) segue pendente. | **Parcialmente aprovada:** pausa pelo botão `VILA` explicitamente aprovada; pergunta neutra aos 45 s (`US-05.2` / `#508`) e eventual `PauseMenu` fora do desafio permanecem em aberto. |
| **G-04 — Controles somente por ícone na oficina (`LG-Gab-14`)** | Botões `X` vermelho (esquerda) e check verde (direita) sem rótulo textual, mantendo dimensões `>= 380×150` e área `37%`. | **Aprovada explicitamente** pelo orientador no PR #604. |
| **G-05 — Retorno por check (`✓`) sem placa de pontos vs. falas opcionais (`LG-Gab-08`, `LG-Gab-09`)** | Retorno visual por `✓` substituindo a placa numérica na oficina; falas/áudio opcionais DUA não implementados. | **Parcialmente aprovada:** substituição da placa pelo `✓` explicitamente aprovada; camada opcional DUA (texto/áudio) e `feedback_shown` (`#458`) seguem em aberto. |
| **G-06 — Banco `e4-bank-1.0.0`, contrato final `schema_version = "2.0"` (sem os 6 campos E5) e API** | Banco `e4-bank-1.0.0` integrado; contrato final **`schema_version = "2.0"`** sem os 6 campos aditivos de E5 (removidos por decisão do orientador em 23/12/2026; metadados preservados no catálogo interno com rastreabilidade inequívoca 1:1); regra registrada de que qualquer mudança na ordem do banco ou no mapeamento `model_id` exige novo `schema_version`. | **Decisão de design e telemetria resolvida / validação psicométrica pendente:** banco de peças e contrato final `schema_version = "2.0"` aprovados; API e adaptação adiadas para **2027**. A aprovação de design/contrato **não** equivale à validação empírica/psicométrica de `L1–L5` (`#601`), que segue obrigatória. |
| **G-07 — Proposta futura de protocolo (1ª resposta + `"Não sei"` / `ABSTAIN`) vs. `LG-Gab-02`/`03`** | Mantida a política atual no Core; proposta documentada em §4.1 e rastreada em `#594–#597` / `#602`. | **Adiada** (segurar regras e dados novos até depois do Core/API 2027; documentação e backlog preservados). |
| **G-08 — Decoração gratuita vs. economia monetária (`LG-Gab-11`, `LG-Gab-19`)** | Decoração pelo jogador e economia de moedas não implementadas (`EP-06`). | **Adiada** (segurar decoração e novas regras; documentação e backlog preservados). |
| **G-09 — População por obra concluída e aldeões independentes de estímulos (`LG-Gab-22`, `LA-13`)** | Aldeões da oficina desacoplados de `modelId`; **população restaurada para crescimento estrito por obra concluída** (`+1` por obra, contando a Primeira Casa, independente de pontos/acurácia). | **Parcialmente aprovada / corrigida:** desacoplamento dos aldeões explicitamente aprovado; crescimento de população revertido de pontos para obras concluídas conforme solicitação obrigatória; expansão residencial/revelação da Ponte seguem futuras. |
| **G-10 — Novas obras pós-Core, Laboratório (`LA-14`), Grande Livro e assets legados (`ThirdPartyAssets.md`)** | 5 obras jogáveis + Primeira Casa + 4 lotes artísticos; Grande Livro implementado; assets legados rastreados em `#598`. | **Em aberto / pós-Core:** novas obras liberadas somente após fechamento do Core; papel do Laboratório (`LA-14`), grafo final e licenciamento de assets legados (`#598`) seguem pendentes. |

### Impacto consolidado no ABD (para reconciliação formal em C7)

A análise abaixo sintetiza o impacto nos identificadores existentes do [ABD](ABD-1-Gabriel.md) (`v15-experimental`, seção 11.6) sem alterar IDs, estimativas nem o `ABD-1-Gabriel-issues.csv` nesta etapa (a reconciliação completa de backlog e GitHub pertence a **C7**):

| Stories / Tasks existentes | Situação consolidada após C1–C5 | Ação prevista em C7 |
| --- | --- | --- |
| **US-01.1** (`Game.Core`, testes) | Atendida e ampliada (`32/32` EditMode, `50/50` PlayMode do projeto + validadores). | Sincronizar status e referências de testes/arquivos. |
| **US-02.1 a US-02.4** (tentativa, RT, telemetria, feedback/streak) | Core implementado e verificado (banco `e4-bank-1.0.0`, contrato final JSON `schema_version = "2.0"` sem os 6 campos aditivos de E5 e feedback não textual por `✓`); pergunta neutra de 45 s (UI) e protocolo futuro `"Não sei"` permanecem fora/adiados. | Distinguir implementado no Core vs. conflito `LG-Gab-08`/`09`/`21` e eventual épico/story futura do protocolo. |
| **US-03.1 a US-03.4** (oficina/fila, código/save, progresso, Vila) | Oficina, fila FIFO modular (`48×64`), progresso de 5 obras, Primeira Casa e Vila autoral (`VillageAuthoring.unity`, HUD, câmera WASD/setas) implementados; **código de criança e save persistente (`US-03.2`) continuam pendentes**. | Reconciliar tasks atendidas vs. `US-03.2` ainda aberta e conflito `LG-Gab-12`. |
| **US-04.1 a US-04.4** (pausa/config, PC/teclado, mediador, marco Core) | Configurações (`UI-S01`/`UI-S01.1`), confirmação unificada, acessibilidade por teclado (menu/vila/oficina/livro/modais) e build Windows x64 implementados; **painel do mediador (`US-04.3`) e tela de pausa dedicada permanecem ausentes/em conflito**. | Reconciliar `US-04.1`/`04.2` e registrar decisões sobre `US-04.3` e pausa. |
| **US-05.1 e US-05.2** (Grande Livro, comparação calma) | Grande Livro (`GLP-01`), congelamento ambiental sem *catch-up* e aldeões desacoplados (`LA-13` mitigado) implementados; explicações textuais e pergunta aos 45 s seguem pendentes. | Atualizar status das tasks cobertas e pendências remanescentes. |
| **US-06.1 e US-06.2** (moedas, decoração, personalização) | Editor de desenvolvimento implementado (`VillageAuthoringWindow`); **edição/decoração pelo jogador e economia de moedas não implementadas** (conflito com decoração gratuita). | Reavaliar escopo após decisão do orientador sobre economia vs. decoração gratuita. |
| **US-07.1 a US-07.3** (10 obras, Vila viva, interiores) | 5 obras jogáveis + 4 lotes artísticos, fauna AN-01 (6 espécies), residentes `1,75×` (36 variantes), abrigo noturno e ciclo 40 s/600 s implementados; cadastro das demais 5 obras e interiores de Museu/Parque/outras obras pendentes. | Atualizar tasks de Vila viva atendidas e manter obras/interiores futuros separados. |
| **US-08.1 e US-08.2** (tutorial, som e DUA) | Tutorial visual não verbal (4 cartas + Etapa 5 + 6 demos com 5ª/6ª `<= 90°` + 2 guiados + 1 prática + botão `"PULAR"` restaurado desde o início no PR #604), `GameAudioRouter` e `ReducedMotion` implementados; **clipes de áudio, narração, contraste/ampliação e "rever tutorial" permanecem pendentes**. | Reconciliar novo tutorial vs. `LG-Gab-13` e listar lacunas de áudio/DUA. |
| **US-09.1 a US-09.3** (estímulos, adaptação, pesquisa, Expansão) | Banco `e4-bank-1.0.0`, `IStimulusSelectionProvider`, `EmpiricalItemEstimate` e partição `HELDOUT_ASSESSMENT` implementados; **provedor remoto/API (`IDifficultyProvider`), visão derivada (`T-09.2.3`) e modo de avaliação controlada permanecem futuros**. | Alinhar `US-09.1` ao banco `e4-bank-1.0.0` e manter API/avaliação como etapa futura. |

---

## 13B. DECISÕES DO ORIENTADOR SOBRE AS LACUNAS (26/11/2026)

O orientador decidiu as 22 lacunas levantadas na revisão do SGDD v1.1 (numeradas LG-Gab-01 a LG-Gab-22) e validou o resultado jogando um protótipo web do jogo, em 26/11/2026. As seções citadas trazem a regra; esta tabela é o índice. Na v1.4, as linhas marcadas seguem o código do aluno, por decisão do orientador.

| Lacuna | Decisão | Seção |
| --- | --- | --- |
| LG-Gab-01 | Rotação em profundidade, em torno do eixo x, y ou z, como no conjunto original (v1.4, conforme a implementação do aluno) | §4.1 |
| LG-Gab-02 | 5 peças por construção; só o `MATCH` aceito conta, e a obra fecha no 10º estímulo; o erro não soma nem tira (v1.4, conforme a implementação do aluno) | §4.2 |
| LG-Gab-03 | Depois de um erro a mesma peça volta; registra-se a primeira resposta (v1.4, conforme a implementação do aluno) | §4.2 |
| LG-Gab-04 | Um reino por código de criança, escolhido no menu; o mesmo código serve à escola e à casa | §2.2, §10.3 |
| LG-Gab-05 | Pausa pelo mesmo botão e ícone em todas as telas, menos no menu e nas configurações; RETOMAR, CONFIGURAÇÕES, SALVAR E SAIR; no desafio, a pausa é o botão VILA, que leva à Vila (v1.4, conforme a implementação do aluno) | §5.1 |
| LG-Gab-06 | Começa no fácil (`a45-cLOW-s1`); sobe em rodízio ângulo → complexidade → similaridade; desce desfazendo o último aumento | §4.3 |
| LG-Gab-07 | Cada tela segue sozinha (4 / 2,5 / 2,2 / 1,4 s); um clique adianta | §5.1 |
| LG-Gab-08 | Os quatro resultados com consequência própria; quatro explicações em ordem fixa; falas de até 8 palavras | §4.2 |
| LG-Gab-09 | Placa só no acerto (streak, pontos, bônus); nada no erro; moedas na Vila | §4.2 |
| LG-Gab-10 | Bônus de Agilidade desligado até o piloto, com chave no painel do mediador | §4.2.3 |
| LG-Gab-11 | O dia fecha em 10 tentativas válidas ou no fim da sessão; o número é pendência do piloto | §4.2.4, §11.1 |
| LG-Gab-12 | A primeira construção é o Observatório; antes dela nenhuma outra (v1.4, conforme a implementação do aluno) | §5.2 |
| LG-Gab-13 | Tutorial de 5 passos, giro à mão nos passos 1–4, peças fixas, “pular” à mostra desde o começo, rever no menu | §4.4 |
| LG-Gab-14 | SERVE e NÃO SERVE com ícone e rótulo, ≥ 2,3 cm; peças com ~37% da altura | §10.2 |
| LG-Gab-15 | Painel do mediador (Ctrl+Shift+M ou botão “adulto” do menu; os três toques no canto saíram na v1.5), encerramento com motivo gravado | §10.3 |
| LG-Gab-16 | Vila com deslocamento, nos limites do mapa da cena (v1.4); Observatório, Museu e Parque com conteúdo provisório; o conteúdo é do pesquisador | §5.2 |
| LG-Gab-17 | Configurações do aparelho, com os padrões da §10.3 | §10.3 |
| LG-Gab-18 | Arquivo local por sessão, exportação pelo painel do pesquisador, criança identificada pelo código | §11.4 |
| LG-Gab-19 | Decoração de 1 a 5 moedas; tirar devolve o preço inteiro | §4.2.4 |
| LG-Gab-20 | Duas músicas, sete efeitos, silêncio na comparação, narração por voz sintética provisória | §7.3 |
| LG-Gab-21 | Pergunta neutra aos 45 s, abandono aos 75 s; “parar” fecha a sessão e mostra a Vila | §5.1 |
| LG-Gab-22 | Habitantes de aparência neutra e constante; um novo na Vila por construção concluída, até 5; o habitante de cada peça sai do modelo dela (v1.4, conforme a implementação do aluno) | §5.2 |

---

## 13A. HIPÓTESES PARA VALIDAÇÃO

Para preservar rastreabilidade, hipóteses derivadas do PPI utilizam **GP**, enquanto hipóteses específicas do jogo utilizam **DP** ou são identificadas como decisões de design a validar.

| H-ID | Hipótese | Princípio de origem | Será verificada no Doc 3 |
| --- | --- | --- | --- |
| **H-01** | O onboarding visual permitirá compreender a regra principal sem dependência de leitura extensa | GP-01 | Sim |
| **H-02** | Configurações de som e estímulos sensoriais permitirão acomodar preferências diferentes sem modificar o núcleo da tarefa | GP-02 | Sim |
| **H-03** | Um sistema no qual o erro encerra apenas a streak, sem perda acumulada, reduzirá impacto negativo da falha sobre a experiência | GP-03 | Sim |
| **H-04** | A adaptação baseada em desempenho observado será mais adequada à heterogeneidade dos usuários do que progressão fixa por diagnóstico | GP-04 | Sim |
| **H-05** | Reduzir elementos visuais não essenciais durante a comparação facilitará o foco no estímulo relevante | GP-05 | Sim |
| **H-06** | Permitir pausa e saída voluntárias favorecerá autonomia sem comprometer o retorno futuro ao jogo | GP-06 | Sim |
| **H-07** | Impedir rotação manual durante a tentativa favorecerá a necessidade de transformação mental da peça | DP-01 | Sim |
| **H-08** | Manter cor fora da lógica da resposta reduzirá pistas perceptivas alternativas e barreiras cromáticas | DP-02 | Sim |
| **H-09** | Retirar o personagem do foco durante a comparação reduzirá interferência social sem eliminar seu papel narrativo | DP-03 | Sim |
| **H-10** | Separar desempenho científico de progresso no reino permitirá que crianças com maior dificuldade continuem percebendo evolução significativa | DP-04 | Sim |
| **H-11** | Construções que desbloqueiam atividades e novas regiões sustentarão interesse longitudinal melhor do que recompensas exclusivamente numéricas | DP-05 | Sim |
| **H-12** | O mesmo núcleo de jogo poderá atender crianças com diferentes perfis quando dificuldade, acessibilidade e personalização forem tratadas como dimensões distintas | DP-06 | Sim |
| **H-13** | Apresentar uma única referência ativa e um candidato por tentativa reduzirá demandas de busca visual não necessárias ao paradigma | DP-01 | Sim |
| **H-14** | Um Bônus de Agilidade pequeno, concedido apenas após respostas corretas e sem cronômetro visível, poderá favorecer ritmo de interação sem gerar pressão excessiva | GP-03 / decisão de design | Sim |
| **H-15** | Separar interrupções e pausas do RT válido reduzirá contaminação da medida por eventos não cognitivos | Integridade científica | Sim |
| **H-16** | Microtutoriais apresentados no momento do desbloqueio reduzirão carga inicial sem prejudicar a aprendizagem das funcionalidades secundárias | GP-01 | Sim |
| **H-17** | A combinação de ângulo, complexidade estrutural e similaridade do distrator permitirá adaptar a demanda de forma mais gradual do que uma progressão linear única | DP-06 | Sim |

**Hipóteses específicas da direção experimental consolidada (v1.7-experimental).** Investigar em PPI e estudos de usabilidade se o tutorial não verbal (4 cartas + Etapa 5 + demonstrações passivas + balão de pensamento com comparação mental + prática guiada/independente), a recompensa narrativa da Primeira Casa, o Grande Livro de Projetos, a população simbólica e as descobertas futuras na Vila são compreendidos e motivadores para crianças em diferentes níveis de alfabetização. Concluir o tutorial e a Primeira Casa é um marco de progressão e **não** comprova compreensão da rotação mental. Resultados de usabilidade não demonstram, por si, ganho cognitivo ou efeito terapêutico.

**Requisitos pendentes de validação científica controlada.** Antes de conclusões empíricas ou calibração adaptativa em campo, permanecem obrigatórios: (1) caracterização física de precisão do RT e latência de apresentação/entrada no hardware-alvo Windows; (2) calibração psicométrica empírica (incluindo invariância de medida, DIF e modelagem de dificuldade de itens por atributos geométricos / TRI, cf. Rajeb et al., 2025; Luo; Yang, 2024) dos cinco níveis provisórios (`L1–L5`) de `e4-bank-1.0.0`; (3) verificação de legibilidade perceptual e ambiguidade residual com o público infantil alvo; (4) validação da compreensão do tutorial visual; (5) investigação de estratégias alternativas de solução em crianças (ex.: pareamento local vs. rotação mental holística) e avaliação futura de transferência com estímulos/família não treinados; (6) avaliação empírica de eventual viés ligado à aparência dos aldeões (incluindo Protótipo Facial A) e efeitos do congelamento/retomada ambiental sobre atenção e RT; (7) estudo empírico controlado comparando protocolo binário com término na 1ª resposta, abstenção `"Não sei"` sem preservação de streak e abstenção com preservação de streak (reportando acurácia condicional, cobertura, rendimento de acertos e padrões de incerteza); (8) validação separada dos modos de treino (`TRAIN`) e avaliação controlada (`HELDOUT_ASSESSMENT`); (9) validação da futura política adaptativa no backend; e (10) avaliação pedagógica e de usabilidade com participantes (PPI).

---

# REFERÊNCIAS TEÓRICAS DE APOIO

ARNAB, S.; LIM, T.; CARVALHO, M. B.; et al. **Mapping learning and game mechanics for serious games analysis.** *British Journal of Educational Technology*, v. 46, n. 2, p. 391–411, 2015. DOI: 10.1111/bjet.12113.

CAST. **CAST Universal Design for Learning Guidelines version 3.0.** Wakefield, MA: CAST, 2024.

CHITA-TEGMARK, M. **Social attention in ASD: A review and meta-analysis of eye-tracking studies.** *Research in Developmental Disabilities*, v. 48, p. 79–93, 2016. DOI: 10.1016/j.ridd.2015.10.011.

HUNICKE, R.; LEBLANC, M.; ZUBEK, R. **MDA: A Formal Approach to Game Design and Game Research.** AAAI Workshop on Challenges in Game AI, 2004.

IACHINI, T.; RUGGIERO, G.; BARTOLO, A.; RAPUANO, M.; RUOTOLO, F. **The Effect of Body-Related Stimuli on Mental Rotation in Children, Young and Elderly Adults.** *Scientific Reports*, 2019. DOI: 10.1038/s41598-018-37729-7.

ISO. **ISO 9241-210:2019 — Ergonomics of human-system interaction — Part 210: Human-centred design for interactive systems.** Geneva: International Organization for Standardization, 2019. Versão confirmada em 2025.

LÜTKE, N.; LANGE-KÜTTNER, C. **Keeping It in Three Dimensions: Measuring the Development of Mental Rotation in Children with the Rotated Colour Cube Test.** *International Journal of Developmental Science*, v. 9, n. 2, p. 95–114, 2015. DOI: 10.3233/DEV-14154.

MUTH, A.; HÖNEKOPP, J.; FALTER, C. M. **Visuo-spatial performance in autism: a meta-analysis.** *Journal of Autism and Developmental Disorders*, v. 44, n. 12, p. 3245–3263, 2014. DOI: 10.1007/s10803-014-2188-5.

PIERCE, K.; CONANT, D.; HAZIN, R.; STONER, R.; DESMOND, J. **Preference for geometric patterns early in life as a risk factor for autism.** *Archives of General Psychiatry*, v. 68, n. 1, p. 101–109, 2011. DOI: 10.1001/archgenpsychiatry.2010.113.

SHEPARD, R. N.; METZLER, J. **Mental Rotation of Three-Dimensional Objects.** *Science*, v. 171, n. 3972, p. 701–703, 1971. DOI: 10.1126/science.171.3972.701.

W3C. **Web Content Accessibility Guidelines — WCAG 2.2.** World Wide Web Consortium.

WEN, T. H.; CHENG, A.; ANDREASON, C.; et al. **Large scale validation of an early-age eye-tracking biomarker of an autism spectrum disorder subtype.** *Scientific Reports*, v. 12, 4253, 2022. DOI: 10.1038/s41598-022-08102-6.

ZAKRZEWSKI, S.; MERRILL, E.; YANG, Y. **Can gamification improve children's performance in mental rotation?** *Journal of Experimental Child Psychology*, v. 252, 106169, 2025. DOI: 10.1016/j.jecp.2024.106169.

KALTNER, S.; JANSEN, P. **Developmental Changes in Mental Rotation: A Dissociation Between Object-Based and Egocentric Transformations.** *Advances in Cognitive Psychology*, v. 12, n. 2, p. 67–78, 2016. DOI: 10.5709/acp-0187-y. Há errata publicada em 2017 (DOI: 10.5709/acp-0218-6).

HERTZOG, C.; VERNON, M. C.; RYPMA, B. **Age differences in mental rotation task performance: the influence of speed/accuracy tradeoffs.** *Journal of Gerontology*, v. 48, n. 3, p. P150–P156, 1993. DOI: 10.1093/geronj/48.3.P150.

LIESEFELD, H. R.; FU, X.; ZIMMER, H. D. **Fast and careless or careful and slow? Apparent holistic processing in mental rotation is explained by speed-accuracy trade-offs.** *Journal of Experimental Psychology: Learning, Memory, and Cognition*, v. 41, n. 4, p. 1140–1151, 2015. DOI: 10.1037/xlm0000081.

AL DOWAJI, R.; XU, J.; JIN, Y.; PORTE, A.; LAUWEREYNS, J. **The limits of metacognitive control during perceptual decision-making: opting out without improving accuracy.** *Frontiers in Psychology*, v. 16, 1551665, 2025. DOI: 10.3389/fpsyg.2025.1551665.

FERNÁNDEZ-MÉNDEZ, L. M.; MALDONADO-RECIO, M. T.; CONTRERAS, M. J. **Self-confidence Judgments in Mental Rotation Ability in Sixth Graders (Juicios de confianza sobre la capacidad de rotación mental en estudiantes de sexto curso).** *Acción Psicológica*, v. 21, n. 1–2, p. 5–18, 2024. DOI: 10.5944/ap.21.1-2.40238.

FRICK, A.; HANSEN, M. A.; NEWCOMBE, N. S. **Development of mental rotation in 3- to 5-year-old children.** *Cognitive Development*, v. 28, n. 4, p. 386–399, 2013. DOI: 10.1016/j.cogdev.2013.06.002.

FRICK, A.; PICHELMANN, S. **Measuring Spatial Abilities in Children: A Comparison of Mental-Rotation and Perspective-Taking Tasks.** *Journal of Intelligence*, v. 11, n. 8, 165, 2023. DOI: 10.3390/jintelligence11080165.

HEIL, M.; RÖSLER, F.; LINK, M.; BAJRIC, J. **What is improved if a mental rotation task is repeated—the efficiency of memory access, or the speed of a transformation routine?** *Psychological Research*, v. 61, n. 2, p. 99–106, 1998. DOI: 10.1007/s004260050016.

HIRSCHFELD, G.; THIELSCH, M. T.; ZERNIKOW, B. **Reliabilities of Mental Rotation Tasks: Limits to the Assessment of Individual Differences.** *BioMed Research International*, 340568, 2013. DOI: 10.1155/2013/340568.

JANSEN, P.; SCHMELTER, A.; QUAISER-POHL, C.; NEUBURGER, S.; HEIL, M. **Mental rotation performance in primary school age children: Are there gender differences in chronometric tests?** *Cognitive Development*, v. 28, n. 1, p. 51–62, 2013. DOI: 10.1016/j.cogdev.2012.08.005.

LARSON, C.; BOCHYNSKA, A.; VULCHANOVA, M. **Mental rotation and language in autism spectrum disorder.** *Autism Research*, v. 17, n. 4, p. 785–798, 2024. DOI: 10.1002/aur.3128.

LUO, H.; YANG, X. **Efficiency of computerized adaptive testing with a cognitively designed item bank.** *Frontiers in Psychology*, v. 15, 1353419, 2024. DOI: 10.3389/fpsyg.2024.1353419.

LÜTKE, N.; LANGE-KÜTTNER, C. **The magical number four in children's mental rotation of cube aggregates.** *Developmental Psychology*, v. 57, n. 2, p. 211–226, 2021. DOI: 10.1037/dev0001139.

MOREAU, D. **Differentiating two- from three-dimensional mental rotation training effects.** *The Quarterly Journal of Experimental Psychology*, v. 66, n. 7, p. 1399–1413, 2013. DOI: 10.1080/17470218.2012.744761.

RAJEB, M.; KRIST, A. T.; SHI, Q.; OYENIRAN, D. O.; WIND, S. A.; LAKIN, J. M. **Mental Rotation Performance: Contribution of Item Features to Difficulties and Functional Adaptation.** *Journal of Intelligence*, v. 13, n. 1, 2, 2025. DOI: 10.3390/jintelligence13010002.

WAN, Q.; SLOUTSKY, V. M. **Development of Uncertainty Sensitivity: Early Competence or Protracted Development?** *Developmental Science*, 2026. DOI: 10.1111/desc.70137.

WIEDENBAUER, G.; JANSEN-OSMANN, P. **Manual training of mental rotation in children.** *Learning and Instruction*, v. 18, n. 1, p. 30–41, 2008. DOI: 10.1016/j.learninstruc.2006.09.009.

WRIGHT, R.; THOMPSON, W. L.; GANIS, G.; NEWCOMBE, N. S.; KOSSLYN, S. M. **Training generalized spatial skills.** *Psychonomic Bulletin & Review*, v. 15, n. 4, p. 763–771, 2008. DOI: 10.3758/PBR.15.4.763.

### Síntese das quatro frentes de pesquisa aplicada ao redesign experimental e limites de fontes (C6.1)

Foram incorporadas ao SGDD as conclusões essenciais e as **15 referências primárias verificadas de forma independente (via PubMed, PMC, Frontiers, MDPI e bases editoriais)** extraídas das sínteses das quatro investigações conduzidas no ciclo experimental: (1) **redesign de estímulos de rotação mental** (viabilidade da simplificação estrutural com baixa carga semântica e heterogeneidade no TEA — Jansen et al., 2013; Lütke; Lange-Küttner, 2021; Larson et al., 2024); (2) **famílias geométricas heterogêneas e adaptativas** (decisão de priorizar família única diversificada em produção e reservar eventual segunda família para transferência — Frick; Pichelmann, 2023; Hirschfeld et al., 2013; Rajeb et al., 2025; Luo; Yang, 2024; Heil et al., 1998; Wright et al., 2008; Moreau, 2013; Wiedenbauer; Jansen-Osmann, 2008; Zakrzewski et al., 2025); (3) **tratamento de erros, chutes e substituição de estímulos** (modelagem matemática mostrando +33% de respostas sem eliminar chute na substituição, favorecendo término na primeira resposta com separação entre medição e correção pedagógica — Shepard; Metzler, 1971; Frick; Hansen; Newcombe, 2013); e (4) **abstenção incentivada e preservação de streak** (limites matemáticos dos multiplicadores, distorção potencial de acurácia condicional vs. rendimento/cobertura e cautela empírica sobre calibração metacognitiva — Wan; Sloutsky, 2026; Al Dowaji et al., 2025; Fernández-Méndez et al., 2024).

> **Nota de rigor e transparência documental (C6.1):** As sínteses fornecidas mencionavam relatórios integrais externos (com dezenas de referências secundárias não anexadas na íntegra); apenas as referências primárias verificadas independentemente acima foram incorporadas ao SGDD, excluindo afirmações ou entradas bibliográficas não verificáveis e discussões operacionais sobre modelos de IA. Evidências indiretas (estudos em adultos, pré-escolares ou tarefas perceptuais 2D), simulações matemáticas e hipóteses de design permanecem explicitamente separadas da validação empírica de *Meu Pequeno Reino*, ainda pendente.

---

# ANEXO A — PLANO INICIAL DE IMPLEMENTAÇÃO

Este anexo organiza o desenvolvimento em blocos dependentes. A estrutura não constitui ainda um backlog ágil formal, mas foi construída para permitir conversão posterior em Epics, Features, Tasks e critérios de aceite.

## Sequência da branch experimental (concluída tecnicamente em C1–C5)

1. Redesign da Vila autoral, Editor da Vila e polimento do menu principal (PRs #591 e #592, integrados em `develop`).
2. Redesign do HUD minimalista da Vila e diálogos de construção (PR #593, integrado em `develop`).
3. Redesign da oficina de desafio, fila FIFO, tutorial não verbal e navegação por teclado (`TrialUIRedesign-TechnicalRecord.md`).
4. Redesign modular dos aldeões da oficina (`48×64`, Protótipo Facial A) e recomposição espacial (`VillagerRedesign-TechnicalRecord.md`).
5. Redesign e integração em produção do banco de estímulos Shepard–Metzler `e4-bank-1.0.0` (`StimulusBank-TechnicalReference.md`).
6. Primeira Casa como recompensa narrativa do tutorial (`ExperimentalFirstHouseProgression.md`).
7. Grande Livro de Projetos (`ExperimentalGreatBookOfProjects.md`).
8. Configurações unificadas e interfaces secundárias (`ExperimentalSecondaryUIRedesign.md`).
9. Fauna autoral de 6 espécies com vista em 4 direções, residentes da Vila `1,75×` e refinamentos espaciais (`ExperimentalAuthorialAnimals.md`, `ExperimentalC2C4Consolidation.md`).
10. Sincronização com `develop` (C1) e auditoria técnica independente C5 (`7c7b61bb`). Revisão formal de SGDD/ABD em C6; reconciliação de backlog/GitHub reservada a C7.

População simbólica, decoração livre, experiências específicas e relógio completo permanecem propostas de desenvolvimento futuro. A próxima etapa de arte e estrutura da Vila não pressupõe a implementação desses sistemas. O experimento segue isolado de `develop` e das branches dos PRs #580, #581 e #582. Uma eventual integração será avaliada depois da revisão.

## Bloco 0 — Avaliação tecnológica

**Objetivo:** comparar a viabilidade de Unity e Flutter/Flame antes da implementação definitiva. **Concluído:** Unity, com build para PC (Windows, mouse e teclado) (decidido pelo orientador em 26/11/2026; WebGL e Android saíram na v1.5); os itens abaixo ficam como o que a escolha precisa atender.

**Avaliar:**

- suporte ao estilo pixel art e à Vila pseudo-isométrica;
- suporte mobile/tablet e desktop;
- precisão e consistência da medição temporal;
- persistência local;
- gerenciamento de assets;
- animações e interface 2D;
- facilidade de manutenção;
- integração futura com a infraestrutura do CIATec.

**Saída esperada:** decisão tecnológica ou protótipo comparativo suficiente para justificar a escolha.

---

## Bloco 1 — Protótipo científico isolado

**Objetivo:** implementar Mental Rotation sem reino, NPCs, economia ou arte definitiva.

**Implementar:**

- referência e candidato;
- respostas “Serve” e “Não serve”;
- condições `MATCH` e `NON_MATCH`;
- ângulos configuráveis;
- complexidade configurável;
- similaridade do distrator;
- medição de RT;
- registro da primeira resposta;
- estados de validade da tentativa;
- exportação ou inspeção da telemetria.

**Critério de conclusão:** uma sequência de tentativas pode ser executada e todos os parâmetros apresentados e respostas obtidas podem ser verificados posteriormente.

---

## Bloco 2 — Sistema de estímulos

**Objetivo:** separar o conteúdo científico da lógica do jogo.

Cada estímulo deverá ser carregado a partir de estrutura de dados contendo, no mínimo:

```text
stimulus_id
reference_asset
candidate_asset
match_condition
rotation_angle
rotation_direction
complexity_score
distractor_similarity
```

**Critério de conclusão:** novos estímulos podem ser adicionados sem alterar a lógica central de Mental Rotation.

---

## Bloco 3 — Máquina de estados

**Objetivo:** estabelecer o fluxo estrutural do jogo com interfaces provisórias.

**Estados iniciais:**

```text
MENU
CONFIGURATIONS
LOAD_GAME
INTRO
TUTORIAL
NPC_DIALOG
PROJECT_VIEW
TRIAL_SETUP
TRIAL_ACTIVE
RESPONSE_RECEIVED
FEEDBACK
CONSTRUCTION_PROGRESS
VILLAGE_VIEW
BUILDING_INTERIOR
DECORATION_MODE
PAUSE
```

**Critério de conclusão:** o fluxo principal pode ser percorrido integralmente utilizando placeholders.

---

## Bloco 4 — Loop NPC → Projeto → Tentativa

**Objetivo:** incorporar o protótipo científico à narrativa.

**Implementar:**

- NPC apresenta o contexto;
- Grande Livro de Projetos destaca uma peça;
- transição para a comparação;
- resposta;
- consequência narrativa;
- retorno ao fluxo de construção ou próximo NPC.

**Extensão experimental planejada.** Revisar a chegada ao balcão e prototipar a fila por obra. Validar a preparação com controles bloqueados, estabilidade durante `TRIAL_ACTIVE` e RT sincronizado com a renderização. Conferir que conclusão, erro, pausa e interrupção produzem o efeito previsto na fila (§§5.1 e 7.3).

**Critério de conclusão:** várias tentativas podem ser realizadas em sequência por meio do contexto narrativo, sem alterar os parâmetros científicos definidos.

---

## Bloco 5 — Feedback, streak, pontos e ritmo

**Implementar:**

- pontos-base;
- streak;
- multiplicadores;
- consequência de peça funcionar/não funcionar;
- Bônus de Agilidade parametrizável;
- reinício da streak após erro;
- ausência de perda acumulada.

**Critério de conclusão:** o sistema recompensa acertos consecutivos e permite bônus positivo por agilidade sem punir resposta correta lenta.

---

## Bloco 6 — Construções e dependências

**Implementar:**

- dez construções iniciais;
- progresso individual de construção;
- conclusão;
- grafo de dependências;
- desbloqueios;
- persistência.

Assets provisórios poderão ser utilizados.

**Extensão experimental condicionada.** Validar o Castelo como etapa de treino com três trials, pausa e parada acessíveis, acesso à Vila após conclusão e início de telemetria no primeiro `VALID`. Aprovar e então verificar o grafo configurável com a cadeia Ponte–Moinho–Fazenda–Mercado, preservando os dois pré-requisitos explícitos do Mercado (§5.2).

**Critério de conclusão:** concluir uma construção altera corretamente a disponibilidade das construções dependentes e o estado persiste entre sessões.

---

## Bloco 7 — Vila

**Implementar:**

- visão pseudo-isométrica em pixel art;
- deslocamento da área visualizada;
- construções concluídas;
- regiões e construções bloqueadas;
- seleção de construções;
- entrada em construções elegíveis.

**Etapa estrutural experimental.** Prototipar mapa pseudo-isométrico, cerca inicial de madeira, evolução visual até muralhas de pedra, lotes reservados e vias principais. Preservar preferencialmente o perímetro lógico. Conferir navegação da Ponte, acessos a lotes, circulação externa dos animais e áreas de casas e personalização (§5.2 e [plano experimental da Vila](visual-menu/plano-refatoracao-vila.md)).

**Critério de conclusão:** o jogador consegue visualizar de forma persistente os resultados produzidos pelo loop principal.

---

## Bloco 8 — Economia e decoração

**Implementar:**

- ciclo de fechamento do dia;
- conversão de pontos em moedas;
- saldo persistente;
- catálogo inicial de decoração;
- posicionamento de elementos permitidos;
- salvamento da personalização.

**Extensão experimental planejada.** Prever grade visível durante colocação, ocupações variáveis, catálogo de adereços, proteção das vias principais e limpeza gratuita da vegetação natural. Manter a compra e o reembolso de enfeites e conciliar o fechamento econômico com o ciclo visual proposto de dez minutos (§§4.2.4, 5.2 e 7.3).

**Critério de conclusão:** moedas obtidas na gameplay podem personalizar a Vila sem alterar a dificuldade ou progresso científico.

---

## Bloco 9 — Sistema adaptativo

**Entradas iniciais:**

```text
accuracy
reaction_time
historical_performance
```

**Parâmetros manipuláveis:**

```text
rotation_angle
complexity_score
distractor_similarity
```

Os limiares deverão ser configuráveis externamente à lógica central.

**Onde roda (v1.5):** no backend, via API (padrão CIATEC). As entradas chegam ao backend pela telemetria de cada tentativa; o jogo recebe os parâmetros manipuláveis e os aplica na tentativa seguinte (§4.3).

**Critério de conclusão:** o sistema consegue aumentar, manter ou reduzir a demanda das próximas tentativas sem comunicar explicitamente uma classificação de dificuldade ao jogador.

---

## Bloco 10 — Acessibilidade e configurações

**Implementar:**

- controle de música e efeitos;
- equivalentes visuais para informações sonoras essenciais;
- controles de tamanho adequado;
- pausa e saída;
- redução de estímulos não essenciais;
- suporte visual às instruções;
- demais parâmetros definidos após testes.

**Extensão experimental condicionada.** Verificar foco por teclado, sinais de colocação independentes de cor e leitura e controles de redução sensorial. Validar compreensão da regra e pausa, retomada e saída durante os três trials de treino antes de abrir a Vila, preservando tutorial e mediação (§§4.4, 5.1 e 10).

**Critério de conclusão:** a mecânica principal pode ser executada sem depender exclusivamente de leitura, áudio ou cor.

---

## Bloco 11 — Interiores e experiências secundárias

Este bloco deverá começar somente após estabilização do núcleo.

**Primeiros candidatos:**

- **Observatório:** eventos astronômicos, seleção de corpos celestes, nome e breve descrição;
- **Museu:** exposição inicial relacionada a dinossauros;
- **Parque de Diversões:** estrutura preparada para experiências lúdicas futuras.

**Extensão experimental planejada.** Avaliar conceitos por construção e escopo da US-07.3 após estabilizar o núcleo. Usar demonstração visual e preservar livre exploração, inclusive no Laboratório proposto, sem gerar tentativas válidas (§5.2).

**Critério de conclusão:** as construções oferecem experiências adicionais sem interferir na coleta principal de Mental Rotation.

---

## Bloco 12 — Assets e direção artística

Substituir progressivamente placeholders por:

- cenário pixel art;
- construções;
- NPCs;
- interface;
- animações;
- decorações;
- áudio.

Todo asset externo deverá ter origem e licença registradas.

**Etapa artística experimental.** Usar o Castelo como referência para a Vila, priorizar a nova arte do Moinho, modularizar muralhas e adereços, variar casas e documentar procedência dos arquivos. Fazer prévias das quatro iluminações antes do relógio completo. Depois do cenário da Vila, revisar o fundo do menu e avançar para o interior, o balcão e a instrumentação visual de foco do desafio (§§7.3 e 10.3).

Os estímulos científicos seguirão fluxo separado de produção e validação.

---

## Bloco 13 — Validação técnica

Antes do piloto com usuários, verificar:

- precisão e consistência do RT;
- registro da primeira resposta;
- tratamento de pausas e interrupções;
- distribuição `MATCH/NON_MATCH`;
- distribuição angular;
- parâmetros efetivamente apresentados;
- funcionamento da adaptação;
- persistência;
- telemetria;
- salvamento;
- comportamento em diferentes dispositivos.

**Critério de conclusão:** nenhuma condição técnica conhecida deve alterar silenciosamente ou tornar ambíguos os dados registrados.

---

## Bloco 14 — Protótipo com usuários e novo ciclo de PPI

Com o protótipo funcional, avaliar:

- compreensão da tarefa;
- tutorial inicial;
- microtutoriais;
- duração espontânea de uso;
- adequação dos estímulos;
- frustração;
- streak e Bônus de Agilidade;
- clareza das consequências narrativas;
- uso da Vila;
- acessibilidade;
- problemas e estratégias não antecipados.

Os resultados deverão alimentar a versão seguinte do SGDD e a parametrização do sistema.
