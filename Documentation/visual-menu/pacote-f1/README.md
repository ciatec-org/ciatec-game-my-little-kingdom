# Pacote F1 — iluminação da galeria

Abra [VillageAssetGallery.unity](../../../Assets/Scenes/VillageAssetGallery.unity), desabilite **Vista Dia** do Pacote A e ative **Pacote F1 - Iluminação**. Dê Play e foque a Game View. A vista de referência usa 1600 × 900, a 96 px por unidade.

| Tecla | Período | Ambiente e luzes |
| --- | --- | --- |
| 1 | Amanhecer | Rosa e azul suaves, luzes acesas |
| 2 | Tarde | Cores naturais, luzes apagadas |
| 3 | Entardecer | Âmbar quente, luzes apagadas |
| 4 | Noite | Azul com contraste moderado, luzes acesas |
| 0 | Automático | Retoma o ciclo a partir do período selecionado |

O Inspector também permite escolher **Selected Period** com **Automatic** desmarcado. **Cycle Seconds** começa em **600 s**. As quatro referências são equidistantes na prévia e interpolam continuamente, inclusive de noite para amanhecer. Os 150 s entre referências são uma escolha da galeria. O salto manual usa uma transição de 1 s.

## Implementação

- [GalleryLightingCycle.cs](../../../Assets/Scripts/Gallery/GalleryLightingCycle.cs) controla o fundo da própria câmera e a cor dos SpriteRenderers e Tilemaps registrados no cenário. Ele guarda os valores de origem e os restaura ao desabilitar. Um único componente trata o teclado e amostra a iluminação a até 24 Hz. As referências são coletadas na ativação.
- [VillageLightingGallery.prefab](../../../Assets/Art/Converted/ExperimentalVillage/Lighting/VillageLightingGallery.prefab) reúne arte aprovada, 16 camadas emissivas e 11 projeções de chão. As máscaras seguem seus pivôs e a ordenação existente. Os postes, as lanternas e a tocha do Pacote D usam as âncoras de chão dos prefabs.
- [Sprites do F1](../../../Assets/Art/Converted/ExperimentalVillage/Lighting/Sprites/) incluem o perfil de luz compartilhado no mesmo material da galeria e a lanterna dedicada ao Parque. As projeções ficam acima do piso e dos caminhos e abaixo das estruturas. As estruturas existentes conservam seus sprites, prefabs e GUIDs.

## Parque de Diversões

Os acessos à roda-gigante e ao carrossel receberam duas instâncias de uma mesma luminária. A [arte-fonte do ImageGen](fontes/lanterna-parque.png) foi recortada em um sprite de 12 × 18 px, com Point e 32 PPU. A máscara usa 15 pixels do vidro no mesmo recorte e preserva as barras metálicas. A arte do palco, dos medalhões, das gôndolas e do rotor permanece como aprovada. Detalhe renderizado (acervo local)

<details>
<summary>Prompt da luminária</summary>

> Create a single transparent-background medieval fantasy pixel-art sprite of a very small fixed brass and dark forged-iron hanging lantern for the entrance fence of the amusement park rides shown in the approved references. It is a new dedicated separate fixture, not a re-render of a ride. Orthographic front three-quarter like the project, flat crisp sprite, a compact little iron bracket at its top, warm amber glass center with two thin dark visible metal bars running vertically, small concentrated golden core inside the panes, dark bronze trim, little bright edge from top left illumination. Flat front silhouette readable after shrinking to around 10x13 pixels native at 32 PPU, use an especially deliberate chunky pixel art grid with large square pixel clusters and limited colors. Glass itself is lit amber, surroundings fully transparent, no glow, no fog, no ground shadow, no decorative frame enclosing the whole sprite, no text. Keep all hard shadows and occlusions of the panes and metal frame. This fixture will be used sparingly at stationary wheel access fence and carousel posts. Similar materials to the supplied daytime Park and approved existing fixture reference, a smaller simple rectangular light with a square roof. One object centered, fill roughly 60% of the square board.

As referências foram a vista diurna aprovada do Parque e o sprite `LanternaGancho` do Pacote D.

</details>

## Evidências

- Quatro períodos (acervo local) · amanhecer (acervo local) · — · entardecer (acervo local) · —.
- Pontos médios de amanhecer para tarde (acervo local), tarde para entardecer (acervo local), entardecer para noite (acervo local) e noite para amanhecer (acervo local).
- Portão, postes e chão (acervo local) · Noite nativa (acervo local) · Noite com as projeções desabilitadas (acervo local) · [Relatório do Editor](provas/validacao-editor.txt).

Na Unity **6000.3.25f1**, as capturas confirmaram o encaixe das máscaras, as quatro fases e seus pontos médios. A comparação da mesma vista noturna com e sem projeções identificou **53.984 pixels de diferença** dentro das áreas previstas. `KingdomValidation.Run` passou **790 verificações**.

### Windows Player na Radeon Vega 8

O Player isolado da Unity **6000.3.25f1**, em Direct3D 12, renderizou a câmera do F1 em uma textura de **1600 × 900**. A janela do ensaio estava em 1360 × 768. O teste usou VSync desligado e limite de 120 FPS. O ciclo acelerado de **12 s** atravessou as mudanças de emissão. A duração padrão no prefab é **600 s**.

| Cenário | Quadro mediana / p95 | CPU principal mediana / p95 | Amostras |
| --- | ---: | ---: | ---: |
| Tarde | 8,33 / 8,73 ms | 0,76 / 1,09 ms | 473 |
| Noite | 8,33 / 8,73 ms | 0,81 / 1,18 ms | 470 |
| Ciclo acelerado | 8,33 / 8,73 ms | 0,82 / 1,38 ms | 1.469 |

As teclas **1–4** selecionaram as fases pelo Input System. A tecla **0** retomou a alternância. A amostra de um Canvas de prova conservou o RGB **46, 175, 149** nas quatro fases. A sessão ficou próxima do limitador de 120 FPS. O ambiente de teste não forneceu timestamps separados da GPU. [Relatório do Player](provas/validacao-player.txt) · [API de medição da Unity](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/FrameTimingManager.html)

As primeiras tentativas de leitura da janela oculta falharam ou produziram imagens pretas. Esses resultados foram descartados. O ensaio final renderizou explicitamente a mesma câmera do prefab e conferiu as imagens resultantes. O quadrado verde nas capturas é a amostra de UI do ensaio.

- Player amanhecer (acervo local) · — · entardecer (acervo local) · —.

## Limites

As luzes são efeitos 2D pintados sobre o piso, com oclusão pela ordem de desenho. A avaliação de conforto visual nesta etapa usou as capturas da galeria. O mapa jogável, a integração com o relógio de uma sessão e a distribuição definitiva das fontes seguem pendentes.
