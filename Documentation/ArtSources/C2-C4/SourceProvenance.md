# C2–C4 — Proveniência dos complementos artísticos

Produção em 20/12/2026 com OpenAI ImageGen integrado, a partir das artes já aprovadas do projeto. Cada arquivo bruto abaixo é preservado integralmente. Os demais assets de AN-01, GLP-01 e UI-S01 permanecem documentados nos respectivos registros técnicos.

| Fonte gerada | SHA-256 | Referência aplicada |
| --- | --- | --- |
| [Bird_NorthEast_ImageGen.png](Bird_NorthEast_ImageGen.png) | **8503b0a2f937b6fd84b1462f7b1b1a3abceda6d2b4d4c0bb2fe71725ea5728e6** | Folha comparativa dos seis animais AN-01; vista traseira nordeste |
| [Chicken_NorthEast_ImageGen.png](Chicken_NorthEast_ImageGen.png) | **67e7db8832fbabb44e0591e747a402c4465e1f49d5803b6bda577636656418f0** | Folha comparativa dos seis animais AN-01; vista traseira nordeste |
| [Cow_NorthEast_ImageGen.png](Cow_NorthEast_ImageGen.png) | **a3dd60ff77a5ade1ad254fbda50abc0b7bfab7b796b054f612a6714b68d6808b** | Folha comparativa dos seis animais AN-01; vista traseira nordeste |
| [Deer_NorthEast_ImageGen.png](Deer_NorthEast_ImageGen.png) | **b2c97277e1a5544d6e143c3240ba148eaa0cf6f8303087e8d43a2fa942fb7177** | Folha comparativa dos seis animais AN-01; vista traseira nordeste |
| [Duck_NorthEast_ImageGen.png](Duck_NorthEast_ImageGen.png) | **727ded915f2f3473d079eb7f7ca38ac9e31be430c9764d97cdb8a09c39621028** | Folha comparativa dos seis animais AN-01; vista traseira nordeste |
| [Museum_ImageGen.png](Museum_ImageGen.png) | **27cc5ac928bb6b6c0672d8b990e82ae0c65b79781353d6204e47a20c794e1f76** | Museum_Base.png e BookIllust_Museu_Color.png; escultura pétrea no frontão |
| [SettingsIcons_ImageGen.png](SettingsIcons_ImageGen.png) | **3c7afdd0b623bdcf384e362daf82ceb5156e0f23c556c773ebf267746ac47fb7** | Interface medieval UI-S01; oito símbolos de música, efeitos, tela e movimento |
| [Sheep_NorthEast_ImageGen.png](Sheep_NorthEast_ImageGen.png) | **7c3d03d1975fe447c51a9a895ac0a9d29097e1268077f9f7f52543b24392c520** | Folha comparativa dos seis animais AN-01; vista traseira nordeste |
| [ShortSweptRepair_ImageGen.png](ShortSweptRepair_ImageGen.png) | **0a76d50089de09822eb4e1278ba9c4615985d404e02e553aec07a0610a842a32** | Roster modular e componentes 48×64 aprovados; recuperação do topo direito do penteado short_swept |

## Processamento e integração

- Fauna: recorte por quadrante da folha, amostragem nearest-neighbor em escala única por espécie, descarte de pixels com alfa inferior a 224, encaixe nos canvases e retângulos de importação das poses aprovadas. Foram adicionados 28 PNGs traseiros, com metadados de Importer clonados de suas poses correspondentes e GUIDs novos. As quatro direções resultam das duas vistas e espelhamento horizontal. As folhas preliminares de pato e pássaro foram descartadas por mostrarem demasiadamente o perfil lateral. As versões finais foram geradas com vista dorsal explícita.
- Cabelo: amostragem apenas do topo direito ausente de short_swept; 21 pixels preenchidos na área transparente, quantizados nos canais e quatro níveis de luminância da composição modular existente. O atlas 384×64 e seu GUID foram mantidos.
- Museu: nova ilustração autoral colorida enquadrada no retângulo original 512×512; a silhueta usa o alfa da mesma rasterização e a tinta sépia usa a luminância dessa imagem registrada. Os três GUIDs originais e o comportamento de coloração progressiva foram mantidos.
- Configurações: oito símbolos recortados da folha, amostrados em canvas 32×32 com alfa binário e configuração Point. O catálogo e o prefab de configurações se referem aos novos GUIDs; os símbolos de mudo permanecem legíveis sem redução artificial de opacidade.

## Fontes anteriores e licenciamento

- A inspeção de dependências das cenas de build localizou referências serializadas à fauna antiga (badger, boar, stag) e aos recortes de personagens de Mana Seed. O ecossistema AN-01 desativa as patrulhas animais legadas e a composição modular tem fallback legado. A referência serializada pode fazer o recurso integrar o player, mesmo quando não é desenhado.
- A autoria dos conjuntos antigos de terreno, atlas Structures, árvores e outros derivados continua sem documentação suficiente nos casos já registrados em [ThirdPartyAssets.md](../../ThirdPartyAssets.md). A licença OFL da Liberation Sans e os avisos TMP/EmojiOne permanecem preservados. A autorização específica informada para Mana Seed requer registro de escopo antes da publicação.
- As folhas IA-assistidas desta etapa e as artes anteriores permanecem no repositório experimental com sua proveniência. Nenhuma remoção ou arquivamento destrutivo foi realizado. O inventário externo inclui dependências transitivas e recursos sem referência detectada nas cenas de build, que exigem revisão individual antes de qualquer retirada.

### C2–C4.1 — relevo esquelético do Museu
- Fonte: Museum_Skeleton_Relief_ImageGen.png (ImageGen, edição orientada pela ilustração aprovada e pelo relevo do sprite Museum_Base.png, imagem de referência de Gabriel).
- SHA-256: E20EE1EDAFF0AB8D9FD601DAD1AA1CB3A39591E25B69A9D9BFB72A3786120FFE.
- Composição restrita ao interior do frontão, com preservação do contorno alfa e da arquitetura aprovada. A mesma região foi convertida para tinta sépia. A silhueta externa permanece idêntica e alinhada, pois o relevo é um detalhe interno.
