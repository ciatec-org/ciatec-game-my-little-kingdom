# C2–C4 — Consolidação experimental local

Checkpoint de partida C1: c4ea48459b639775fbaefc154eb6500c394042b5. Worktree experimental feature/authorial-animal-redesign. Registro de implementação para revisão visual; revisão científica e atualização SGDD/ABD reservadas a etapas próprias.

## Ambiente e circulação

- Os seis perfis AN-01 ganharam uma vista traseira nordeste, com espelhamento horizontal para noroeste. A orientação é calculada pelo vetor do segmento real de movimento, com tolerância para deslocamentos mínimos e retenção durante repouso. A vista aprovada da frente e os pesos/estados de comportamento continuam disponíveis.
- VillagePrototype.Patrol conserva cada aldeão, seu sprite e percurso diurno. Quando chega seu limiar individual noturno, VillagePatrolNavigation procura um abrigo concluído pela rede existente e pelos acessos dos lotes. Praças e chão livre no interior podem conectar vias descontinuadas, com exclusão de ocupações, água e obstáculos. O aldeão retorna ao caminho existente pelo mesmo acesso. A ocultação ocorre no fim da aproximação.
- A profundidade de atores móveis usa Y do apoio no solo, com compensação do pivô importado na posição visual dos sprites. O voo conserva a ordenação do apoio em vez do deslocamento fixo de 650 ordens. A cerca da fazenda usa ordem 4 e o celeiro, 5.
- Foram resolvidos 62 conflitos de vias pintadas com áreas sólidas usando a edição por fase do Tilemap. A geometria dos lotes, escalas, GUIDs e estados de apresentação originais foram preservados. A validação espacial aponta 0 erros e 11 avisos de autoria; entradas sem via direta e oclusões naturais de silhuetas ainda requerem revisão visual.
- Projeções de luz com âncora identificável acompanham a disponibilidade de seus emissores. Os clarões preexistentes dos portões e torres continuam ligados à composição de seus respectivos estágios. Não houve alteração experimental do relógio compartilhado com a oficina.
- VillageInteractionChecks passou a consultar os agentes AN-01 ativos, além do fallback legado quando aplicável.

## Arte, representação e acessibilidade

A proveniência, hashes e extração das folhas geradas estão em [ArtSources/C2-C4/SourceProvenance.md](ArtSources/C2-C4/SourceProvenance.md). O penteado short_swept recebeu reparo local no atlas, o Museu recebeu a escultura de dinossauro no frontão em três variantes registradas, e o catálogo de configurações ganhou oito símbolos distintos de áudio, tela e movimento. Os indicadores de mudo dedicados evitam a sobreposição de uma segunda cruz.

A distribuição decorativa foi verificada por 500 sessões sintéticas usando o seletor de produção do banco de 266 geometrias, as regras reais de progressão e seeds ornamentais independentes. Foram geradas 25.000 ocorrências. A classificação cromática pelas seis rampas existentes agrupou 8.346 claras, 8.307 intermediárias e 8.347 escuras, aproximadamente um terço por grupo. As associações descritivas com MATCH/NON_MATCH, complexidade, eixos, ângulos, configurações, identidade, posição e acertos sintéticos foram calculadas. Elas não equivalem a contrabalanceamento ou validade científica. A seleção decorativa não foi alterada.

O catálogo científico, os 266 modelos, a separação TRAIN/HELDOUT, o protocolo de tentativas, os tempos, a progressão e o contrato JSON 1.0 não foram submetidos a modificações desta etapa.

## Limites e evidência

KingdomValidation registra 927 verificações semânticas. A seleção gráfica C2–C4 de PlayMode registrou 30 testes aprovados, incluindo PR #593, fauna, circulação, personagens modulares, Grande Livro, ambiente da oficina e configurações. A suíte EditMode registrou 32 aprovados. As verificações por voluntários e validação pedago-científica continuam pendentes.

As evidências e relatórios de execução ficam no diretório externo D:/MPR-C2-C4-Evidence. O relatório local detalha resultados, avisos, caminhos de evidência e limitações. As duas temporizações anteriormente registradas em SecondaryUIRedesignPlayModeTests e a advertência ComputeBuffer no encerramento permanecem reservadas à investigação C5. Nenhum commit ou publicação é requerido para o aceite visual.
## C2–C4.1 — Correções de aprovação visual

A sombra em voo passou a ser uma exceção explícita para pássaros. A escada do castelo contém contatos de pé ordenados até a soleira, com percurso inverso na saída. As duas conexões de vias indicadas foram restabelecidas e a extensão indicada foi removida. A arte concluída de oito lotes foi alinhada à reserva e o centro da animação de construção permanece fixo na reserva durante o crescimento. A captura efetiva da Ferraria confirma desvio zero e restauração da escala/posição de autoria. O frontão do Museu recebeu o relevo esquelético orientado à esquerda e os ícones de áudio passaram a apresentar os símbolos sem moldura circular.

A revisão final obteve 27 testes PlayMode, 32 EditMode, 927 verificações KingdomValidation, 10 verificações de armazenamento JSON e 30 verificações gráficas de telemetria sintética. A cena registrou zero erros e quatro avisos de acessos indiretos alcançáveis (dois Jardim, House e Rustica), frente aos 11 anteriores. A build Windows x64 foi gerada e permaneceu responsiva no smoke de 15 s. Evidências em D:/MPR-C2-C4.1-Evidence/Relatorio-C2-C4.1.md e executável em D:/MPR-C2-C4.1-Build/MeuPequenoReino.exe. Aprovação visual e validação científica humana pendentes.
