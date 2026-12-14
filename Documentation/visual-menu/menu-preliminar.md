# Menu preliminar do reino

O menu experimental usa uma cópia cenográfica da vila, com câmera estática. O cenário da sessão é carregado separadamente para o fluxo original. **Novo jogo** abre o tutorial e **Sair** fecha o jogo. **Continuar**, **Configurações** e **Créditos** têm feedback visual e permanecem provisórios nesta iteração.

Os cinco controles usam `AccessibleButton` do [PR #580](https://github.com/ciatec-org/ciatec-game-my-little-kingdom/pull/580), com foco desenhado no estilo do menu. Setas navegam, Enter confirma e o mouse mantém hover, foco e clique. A integração preserva a proteção contra submissão no mesmo quadro de seleção, inclusive nos controles existentes do tutorial e da Vila. O início e o formato da sessão de telemetria seguem a base.

## Integração

Este recorte é baseado na branch de #580, para que o diff de revisão contenha apenas o menu. Integrar #580 e então apontar este PR para `develop`, conferindo o diff. [PR #581](https://github.com/ciatec-org/ciatec-game-my-little-kingdom/pull/581) é a base do [PR #582](https://github.com/ciatec-org/ciatec-game-my-little-kingdom/pull/582). A integração entre as duas linhas preserva o fluxo de trials de #582 e a acessibilidade de #580.

## Origem visual

O símbolo CIATec foi fornecido ao projeto. O letreiro foi produzido com ImageGen para esta iteração do menu. O hash SHA-256 do PNG importado é `e5a0b63485bae3f3979bb3270b13c5c8a0a523c67bcde69d52d0aafe9f7f182b`.

### Prompt do letreiro

> A single production-ready transparent pixel-art title sprite for a cheerful medieval fantasy children's PC game. Exact readable text in two lines, 'My Little' above 'Kingdom' (capitalize M L K, use lower-case elsewhere), no other text. The first line is narrower and smaller; 'Kingdom' is bold wide hand-lettered fantasy serif with charming blocky, stair-stepped 16-bit pixel edges, inspired by hand-pixelled storybook type as a genre, fully original. Crisp regular square pixels, as if drawn on a logical 240×96 pixel canvas, no antialiasing or subpixels. Restrained flat palette: warm cream main fill, ochre stepped lower edges, dark warm umber outline and very restrained shadow separating it from green pixel scenery. Small simple three-point pixel-gold crown above the lettering as part of the wordmark, tiny relative to text. Absolutely no scenery, no character, no trees, no border, no coat of arms, no plaque, no ribbon, no shine, no metallic gradients. Horizontal compact shape, roughly 2.55:1 content aspect, centered with a small safety margin. Truly transparent alpha around the glyphs and between the letters. The design must remain legible in a 360 px wide left-column slot in gameplay. Carefully spell My Little Kingdom.
