# Pacote A — refino da identidade visual

As referências ao acervo local identificam materiais arquivados junto ao protótipo.

O refino se concentra no frontão do Museu, na silhueta do Laboratório e na junção entre os volumes do Observatório. O Castelo, os demais sprites, os prefabs, os GUIDs e os arquivos do Pacote B foram preservados.

| Edifício | Refino | Base em 2:1 |
| --- | --- | --- |
| Museu | Baixo-relevo de dinossauro no frontão, com crânio, costelas e cauda visíveis no detalhe. A aplicação ficou restrita ao painel de pedra acima da porta. | Embasamento da correção anterior preservado pixel a pixel. Arestas amostradas em +0,476 e −0,533. |
| Laboratório | Telhado baixo e assimétrico, chaminé, armila, corpo de madeira em balanço, toldo, vidraças e bancada original com frascos e aparelhagem de cobre. O vaso e o conjunto de cobre foram reassentados acima da nova base. Foram recuperados 4.562 dos 5.554 pixels opacos da arte aprovada nas suas posições originais. | Novo embasamento com dois trechos amostrados em +0,500 e −0,500. O volume e os detalhes superiores recuperaram a silhueta aprovada. |
| Observatório | Volta do telhado baixo, da chaminé e da água-furtada aprovados. A faixa de alvenaria abaixo da varanda separa visualmente o anexo da torre. | Base do anexo e torre preservadas fora da faixa de intervenção. Arestas amostradas em +0,444 e −0,600, ambas com diferença de 1 px na altura. |

As inclinações são ΔY/ΔX com Y para baixo. Considerando as extensões medidas, o desvio máximo final é de 1 px em Y. O retorno do anexo tem somente 10 px de extensão em X, o que torna a inclinação mais sensível à rasterização. Os contornos das pranchas registram ocupações indicativas de 4 × 3, 3 × 2 e 3 × 2, respectivamente. [Padrão da Vila](../../padrao-projecao-vila.md) · [Pontos medidos](provas/validacao.txt)

## Arquivos e versões

Os PNGs alterados ficam em [Buildings](../../../../Assets/Art/Converted/ExperimentalVillage/Buildings/).

- `Museum/Museum_Base.png`
- `Laboratory/Laboratory_Base.png` e `Laboratory/Laboratory_Base_Light.png`
- `Observatory/Observatory_Base.png`

Somente o Laboratório precisou trocar a máscara, com recuperação dos 129 pixels de luz da arte aprovada. No Museu e no Observatório, as intervenções ficaram fora de todos os pixels iluminados das máscaras existentes.

Os PNGs originais aprovados (acervo local) e as versões geométricas anteriores (acervo local) estão arquivados em pares de base e luz. Os arquivos da versão anterior podem ser recuperados copiando o par correspondente para seu caminho original sob `Assets/Art/Converted/ExperimentalVillage/Buildings`. SHA-256 das versões anteriores (acervo local) · [Fonte artística do relevo e prompts](prompts.md)

## Pranchas renderizadas na Unity

- Original, correção anterior e refino em escala nativa (acervo local) · As mesmas versões na escala de jogo (acervo local)
- Recortes do relevo, da bancada e da junção do anexo (acervo local) · Detalhes ampliados dos três edifícios (acervo local) · Luz contextual (acervo local)
- Ao lado do Castelo nos perímetros do Pacote B, escala nativa (acervo local) · Escala de jogo (acervo local)

A auditoria foi executada com Unity 6000.3.25f1, a 32 e 96 px por unidade. Os 13 pares de base e máscara mantiveram pivô, tela, cantos projetados e ordem de desenho. O validador do Pacote B reabriu a galeria e `KingdomValidation.Run` passou 790 verificações. [Saída da auditoria](provas/validacao.txt)

O relevo do Museu é pequeno na escala nativa. A prancha ampliada permite inspecionar sua anatomia e a faixa entre o anexo e a torre. A validação cobre montagens estáticas da galeria.

[Iluminação do Museu, Laboratório e Observatório](provas/noturna.png).
