# Editor da Vila

Abra o projeto na Unity 6000.3.25f1. No menu **Meu Pequeno Reino → Editor da Vila → Abrir cena e ferramentas**, a janela abre [VillageAuthoring.unity](../../Assets/Scenes/VillageAuthoring.unity). Use a aba **Scene** para editar e salve a cena com **Ctrl+S** ou pelo botão **Salvar cena**.

## Fases e terreno

- Escolha **Inicial** ou **Concluída** para ver a fase. Escolha **Compartilhado**, **Só inicial** ou **Só concluída** no campo **Escopo da edição** antes de pintar ou colocar objetos. Uma via de fase sobre uma via compartilhada troca o material da célula na fase ativa. **Apagar via** em um escopo de fase remove o trecho visível dessa fase, inclusive se vier da camada compartilhada. Ative **Revelar via compartilhada** para remover a sobreposição e recuperar a via comum. No escopo **Compartilhado**, a borracha remove a via comum das duas fases.
- No campo **Tile Palette**, selecione um Tilemap de destino. Confira o **Active Tilemap** na janela nativa. As paletas **Vila - campo, agua e margens** e **Vila - solo reservado** referenciam os tiles do catálogo original. Para alterar uma margem, pinte os Tilemaps **Água**, **Grama e campo** e **Margens em ambas as orlas** conforme necessário. A paleta **Vila - pracas e detalhes** atende os Tilemaps **Praças** e **Decoração de chão**. As margens são autoradas manualmente.
- Selecione o solo sob um lote individual na fase inicial para corrigir seu desenho. Solo reservado e via de terra usam destinos e materiais distintos.

## Pintar uma via

1. Na janela **Editor da Vila**, escolha uma fase e o escopo. Selecione **Urbano**. Use **Rural · encaixe G4** para continuar o calçamento existente do outro lado da ponte, com o deslocamento de pivô original.
2. Escolha **Pedra** ou **Terra** e mantenha **Conexão → Automática**. Clique em **Pintar via** e desenhe com o botão esquerdo na **Scene**. **Pincel** acompanha o arrasto, **Linha** alinha aos eixos isométricos e **Retângulo** preenche uma área. Um retângulo de duas ou mais células de largura preenche as junções internas da superfície.
3. Para conferir, pinte uma reta, faça uma curva e acrescente ramais para formar um T e uma cruz. Use **Apagar via** em uma célula de ligação e observe os vizinhos se ajustarem. Use **Ctrl+Z** e **Ctrl+Y**.
4. Use um número em **Conexão** para fixar uma variante. Os bits 1, 2, 4 e 8 correspondem a +U, +V, −U e −V. As peças **Wide_0–3** do catálogo podem ser combinadas aos pares opostos para transições pontuais. **Esc** volta às ferramentas nativas. Use o mesmo Tilemap em cada trecho; a passagem entre os dois encaixes do G4 usa a ponte.

## Construções, lotes e infraestrutura

- Abra **Objetos e lotes**, escolha a categoria, confira a miniatura do prefab e clique em **Posicionar na Scene View**. A construção, fonte, árvore, cerca, muralha, portão, ponte ou outra peça é uma instância editável na hierarquia. As peças de infraestrutura orientadas por eixo têm prefabs correspondentes no catálogo.
- Escolha **Selecionar** para escolher uma peça pela arte ou **Mover** para arrastar uma peça diretamente. Pressione, arraste e solte com o botão esquerdo. A prévia acompanha o cursor em saltos de uma célula e conserva o ponto onde você pegou a peça. **Esc** durante o arrasto cancela a prévia. Ao soltar sobre uma célula válida, o Editor aplica a posição e mantém a seleção.
- Use **Shift + clique** ou a **Hierarchy** para selecionar um grupo. A janela mostra o escopo da peça e só movimenta seleções compatíveis com o escopo ativo. Os botões **−U**, **+U**, **−V** e **+V** deslocam uma célula e usam as mesmas verificações do arrasto. Cada movimento aceito ocupa um passo de Undo.
- Em **Colocar** e **Mover**, verde indica destino livre, âmbar indica entrada que precisa de ligação a uma via ou praça, e vermelho indica um conflito que bloqueia o destino. Use **Nativo** ou pressione **Esc** fora de um arrasto para voltar à seleção e às ferramentas da Unity. Esse modo também atende a **Tile Palette**.
- Uma construção compartilhada, como a casa inicial, começa com a mesma posição nas duas fases. Selecione-a e use **Separar posições por fase**. A ação conserva a posição atual em ambas. A partir daí, escolha a fase e o escopo daquela fase para editar a posição correspondente.
- Crie lotes obrigatórios no escopo **Compartilhado**. A reserva inicial e a construção concluída usam a mesma âncora. Mova a raiz **Lote · …** para deslocar a reserva e a construção juntas. Em pontes novas, confira as células do tabuleiro no componente **Village Placement**.
- Use **Categoria → Spawn** para colocar um ponto de patrulha de morador ou animal no escopo ativo. Moradores usam vias contínuas e travessias válidas. Animais usam terra livre fora do perímetro lógico. Confira a rota na validação e em Play Mode.
- Ative **Grade e ocupação** para ver a área lógica, as reservas e os acessos em ciano. A caixa rosa na seleção indica a extensão visual dos sprites no quadro atual. O círculo laranja da roda-gigante mostra o alcance estimado durante o giro. **Validar layout e patrulhas** aponta entradas bloqueadas, ocupação inválida e patrulhas sem rota. **Inspecionar oclusão da fase** aplica a auditoria de silhueta do G4 como aviso visual. Confira a roda-gigante ao longo de um giro em Play Mode.

## Visualizar e salvar

Em **Play**, use **F1** para a fase inicial e **F2** para a concluída. Use **WASD**, setas ou o botão do meio para mover a câmera, roda ou **+/−** para zoom, **Home** para a visão geral e **L** para o lago. **1–4** selecionam os períodos de luz e **0** volta ao ciclo. **F3** usa a vila concluída com câmera fixa. O botão **Ajustes de apresentação no Inspector** leva às propriedades **Presentation Center**, **Size**, **Light**, **Residents** e **Animals** da cena. Use **F1** ou **F2** para retornar à visualização interativa.

Salve no modo de edição. Para testar uma alteração de forma descartável, duplique a cena pela janela **Project**, experimente na cópia e mantenha a cena do editor salva. As rotinas **Executar verificações de autoria** e **Testar edição por fase** criam e descartam cópias automaticamente. A segunda exercita posições por fase, Undo/Redo, remoção de vias e persistência.

## Fonte de verdade e reutilização

A cena [VillageAuthoring.unity](../../Assets/Scenes/VillageAuthoring.unity) guarda o terreno e as vias em Tilemaps nativos, instâncias de prefab e os vínculos de fase. Um objeto de lote tem um identificador e uma única âncora. O [catálogo](../../Assets/VillageAuthoring/Catalogo.asset) guarda metadados dos prefabs. As duas fases compartilham a geografia e as células comuns de via. As variantes de junção das vias do G4 foram preservadas e as edições usam as máscaras do catálogo. As junções largas reaproveitam pixels dos mesmos materiais em sprites derivados. As imagens-fonte do catálogo permanecem preservadas.

O núcleo em [VillageAuthoringLayout.cs](../../Assets/Scripts/Gallery/VillageAuthoringLayout.cs) deriva ocupação e circulação do layout salvo. O Editor mantém os traçados manuais e o Play Mode calcula em memória substitutos para trajetos que perderam passagem. Se um ator ficar sem rota válida, a prévia retira o ator e registra o aviso. A prévia F3, o menu e a vila jogável usam essa mesma cena. Consulte [a integração da vila autoral](integracao-vila-autoral.md) para identificar as obras vinculadas aos lotes e conferir as diferenças de apresentação.

O comando **Experimental → G4 → Gerar vila** tem como saída exclusiva **ExperimentalVillageG3.unity**. O comando de migração é explícito e recusa uma nova execução sobre uma cena autoral existente. A composição de partida deriva do G4 de 28 × 28 e continua aberta à edição artística de Gabriel.

Decoração livre, vias livres, remoção de vegetação e desbloqueio residencial conforme a quantidade de obras concluídas são propostas experimentais futuras, com limiares em aberto. O editor de desenvolvimento pode usar todo o catálogo. O SGDD, o ABD, a sessão e a telemetria permanecem na arquitetura vigente.
