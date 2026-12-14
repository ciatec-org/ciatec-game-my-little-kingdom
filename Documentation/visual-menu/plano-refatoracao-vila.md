# Plano experimental de evolução da Vila

A cena atual usa **Circular Fence** para o perímetro visual, **Paths** para as ruas e **Navigation Obstacles** para restringir rotas. Os terrenos e as construções foram distribuídos sobre esse mapa. A segunda iteração do protótipo do menu usa a cerca existente para manter os animais fora da área habitada e concentra os novos aldeões nas ruas já transitáveis. Este plano registra propostas do desenvolvedor para uma etapa futura. As decisões aprovadas pelo orientador continuam na base v1.5 do [SGDD](../SGDD-1-Gabriel.md).

| Frente | Próximo experimento |
| --- | --- |
| Muralhas | Usar cerca de madeira na vila inicial e evoluir para muralhas de pedra conforme o reino crescer. Preservar o perímetro lógico nas trocas visuais. O número de etapas e os limiares de população seguem em aberto. Projetar portões nos acessos da ponte e das ruas principais. Sincronizar desenho, obstáculos e áreas transitáveis. |
| Ruas e lotes | Usar a ponte e o castelo como referências para um eixo principal. Organizar ruas secundárias, quadras, entradas e lotes com alinhamento consistente. Reservar espaço para todas as construções previstas e para o maior número de casas que caiba sem bloquear caminhos, portões ou visadas. |
| Vegetação | Definir zonas de margem, bosque, pátio e rua. Agrupar poucas espécies coerentes por zona, mantendo entradas, esquinas e silhuetas relevantes livres. |
| Estruturas | Usar o castelo como referência de escala, iluminação e legibilidade. Priorizar uma revisão do moinho e separar as pás em um sprite próprio. Testar variações de casas por telhado, porta, planta e cor dentro da mesma linguagem. |
| Adereços urbanos | Preparar postes, bancos e outros elementos em camadas próprias. Posicionar os adereços junto de entradas, praças e pontos de descanso, com passagem livre para os aldeões. |
| Animais | Criar uma área habitada explícita e persistente, com margem junto à muralha. Reservar áreas de circulação externas por espécie. Validar pontos de origem, destinos e o trajeto inteiro, inclusive depois da suavização. |

## Aplicação à Vila jogável

Hoje, a cena fornece as posições iniciais e os pontos de origem dos animais. Ao resetar, **VillageAnimal** recoloca cada um na posição serializada. **VillageNavigation.AnimalCell** verifica água, ruas, obstáculos, proximidade de edifícios e distância da origem. Essas condições permitem que lotes vazios no interior da cerca recebam animais. As 60 instâncias da cena incluem 14 posições iniciais e 14 origens de ronda dentro do perímetro atual, considerando os valores dos prefabs e as sobrescritas da cena.

Para aplicar a regra à Vila jogável, serializar o perímetro ou uma máscara de área habitada em **Village.unity**. Preparar a exclusão de células ao carregar a Vila e passar a mesma máscara ao inicializar cada **VillageAnimal**. Revisar na cena as origens e posições iniciais que estiverem no interior ou sem rota externa, mantendo os GUIDs. Conferir novamente quando a Vila reiniciar e quando a topologia da muralha mudar. A cópia do menu já exercita a exclusão por célula e usa margem para preservar a circulação externa nas curvas.

Validar primeiro o desenho em uma cópia do cenário. Antes de qualquer integração, verificar a visada da câmera, o caminho da ponte, seleção de terrenos, portas, acesso às construções, pausa/retomada e a separação entre cenário do menu e progressão real.
