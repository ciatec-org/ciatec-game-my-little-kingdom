# Pacote A — correção de perspectiva

As referências ao acervo local identificam materiais arquivados junto ao protótipo.

A revisão alinha as bases da Casa-base, Museu, Laboratório, Ferraria, anexo do Observatório e celeiro da Fazenda aos eixos **U (+16, +8)** e **V (+16, −8)** na arte a 32 PPU. As fachadas foram repintadas em perspectiva, distinguindo o plano do chão das águas dos telhados. As pranchas foram reduzidas proporcionalmente por vizinho mais próximo e montadas nas telas originais.

[Padrão de projeção da Vila](../../padrao-projecao-vila.md) · [Pranchas e prompts](prompts.md) · Backup dos PNGs aprovados (acervo local) · SHA-256 dos originais (acervo local)

[Refino posterior da identidade visual do Museu, Laboratório e Observatório](../revisao-identidade/README.md)

## Medições

A inclinação é ΔY/ΔX em pixels do PNG, com Y crescente de cima para baixo. As arestas amostradas depois da revisão têm resíduo de **até 1 px nativo em Y** em relação à reta 2:1. Nas fundações com portas, degraus ou marcos, a medição acompanha a mesma cota fora das saliências. Os pares de pontos estão na saída da auditoria.

| Estrutura e trecho medido | Antes | Depois | Outro eixo após a revisão |
| --- | ---: | ---: | ---: |
| Casa-base, embasamento | +0,222 | +0,500 | −0,455 |
| Museu, embasamento frontal | +0,092 | +0,476 | −0,533 |
| Laboratório, travessa lateral | −0,114 | −0,500 | +0,533 no embasamento |
| Ferraria, base da fachada | +0,182 | +0,475 | −0,500 |
| Anexo do Observatório, base frontal | +0,133 | +0,444 | −0,600 no retorno curto |
| Celeiro da Fazenda, base frontal | +0,184 | +0,471 | −0,531 |

O retorno do anexo mede somente 10 px em X. Seu valor de −0,600 corresponde a 6 px em Y, a 1 px dos 5 px teóricos. A comparação nessa face curta deve ser lida em pixels.

## Arte e arquivos

Foram substituídos os seis pares de PNGs de base e luz em [Buildings](../../../../Assets/Art/Converted/ExperimentalVillage/Buildings/). As máscaras foram recortadas pelos vidros, lanternas e brasas das novas artes. O anexo foi composto junto à torre aprovada e conservou as lanternas desta. O Laboratório reaproveitou a armila dourada da arte anterior. Chama e fumaça da Ferraria foram conferidas nos mesmos pontos do prefab.

| Arquivo base | Tela | Largura opaca anterior → revisada |
| --- | --- | --- |
| `House/House_Base.png` | 68 × 64 | 64 → 56 px |
| `Museum/Museum_Base.png` | 114 × 110 | 110 → 90 px |
| `Laboratory/Laboratory_Base.png` | 87 × 98 | 83 → 68 px |
| `Forge/Forge_Base.png` | 106 × 99 | 102 → 97 px |
| `Observatory/Observatory_Base.png` | 91 × 120 | 87 → 82 px no conjunto |
| `Farm/Farm_Barn.png` | 99 × 74 | 95 → 74 px |

Os PNGs correspondentes com sufixo `_Light` têm a mesma tela, pivô e projeção da base. A densidade de 32 PPU, a escala na Unity e as ocupações indicativas da galeria permanecem. A largura visível varia com as novas fachadas e retornos, principalmente no Museu, Laboratório e celeiro. A Fazenda conserva seus cultivos, cercado e depósito. O Castelo, os prefabs, as cenas e os arquivos `.meta` permanecem byte a byte.

Para recuperar um par, use os PNGs de originais (acervo local) e copie-os para os mesmos caminhos sob `Assets/Art/Converted/ExperimentalVillage/Buildings`. Os pares do backup correspondem ao estado imediatamente anterior à revisão.

## Evidências e validação

- Antes e depois em escala nativa (acervo local) · Antes e depois na escala de jogo (acervo local)
- Máscaras no quadro noturno (acervo local) · Castelo e construções nos perímetros do Pacote B (acervo local)
- [Medições brutas e saída dos validadores](provas/validacao.txt)

As imagens foram renderizadas na Unity 6000.3.25f1. As comparações usam 32 e 96 px por unidade e contornos ocupacionais indicativos. A auditoria conferiu os quatro cantos projetados, os pivôs e a ordem dos 13 pares de base e luz do Pacote A. A reabertura da galeria passou no validador do Pacote B. `KingdomValidation.Run` passou 790 verificações. As posições nos perímetros são amostras estáticas. Limites definitivos, circulação e integração da Vila jogável continuam sujeitos ao mapa futuro.
