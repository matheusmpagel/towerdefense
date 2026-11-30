# Guia técnico de sprites

Especificação para quem for criar ou ajustar os sprites dos personagens, seja pessoa ou ferramenta. Aqui está só o formato que o jogo espera; a lista de personagens e os nomes de arquivo estão no `README.md`, seção **Como colocar os sprites**.

## Onde salvar

- Pasta: `Assets/Sprites/Personagens/`
- Nome: exatamente o da tabela do README (ex.: `Kratos.png`). Maiúsculas e minúsculas contam.
- Um arquivo por personagem. Não criar subpastas.
- Não criar nem editar arquivos `.meta`. O Unity gera sozinho.

## Formato da imagem

| Item | Valor |
|------|-------|
| Tipo | PNG RGBA |
| Fundo | Transparente (alpha 0). Sem cor sólida, sem sombra no chão, sem moldura |
| Estilo | Pixel art, com cada pixel nítido e sem antialiasing nas bordas |
| Tamanho | Entre 128 e 640 px no maior lado. Referência: `CloudStrife.png` tem 632x464 |
| Enquadramento | Corpo inteiro, centralizado, com pouca margem transparente em volta |
| Direção | Personagem **virado para a esquerda**. O jogo espelha quando ele ataca para a direita |
| Pose | De combate ou ataque, uma pose só (sem sprite sheet) |
| Texto | Nenhum texto, logo ou marca d'água na imagem |

Se a ferramenta não gerar transparência, gerar com fundo verde puro `#00FF00` e remover o verde depois. Nenhum pixel do personagem pode ser desse verde.

## Consistência entre personagens

- Mesma escala aparente: personagens de tamanho humano devem ocupar mais ou menos a mesma altura em pixels. Criaturas grandes podem ser maiores.
- Mesmo nível de detalhe e de contorno para todos. Usar `CloudStrife.png` como referência de estilo.
- A cor do elemento do personagem (tabela no README) pode aparecer em detalhes, como brilho da arma ou efeito, para ajudar a identificar no mapa.

## Depois de salvar

1. Abrir o projeto no Unity na branch `personagens-elementos`.
2. Rodar **Tower Defense > Gerar ou Recriar Prefabs Padrão**. O gerador configura a importação (Sprite, filtro Point, sem compressão, 380 pixels por unidade) e põe o sprite no prefab.
3. Dar Play e conferir:
   - O personagem aparece no slot, não como quadrado colorido. Se aparecer quadrado, o nome do arquivo está errado.
   - O tamanho combina com o do Cloud. Se todos estiverem grandes ou pequenos, ajustar `PixelsPorUnidadeSprites` em `Assets/Scripts/Editor/GeradorDePrefabsEditor.cs` e rodar o menu de novo.
   - Ao atacar, o personagem vira para o lado do inimigo. Se virar ao contrário, a imagem foi feita olhando para a direita: espelhar o PNG.

## Checklist por arquivo

- [ ] Nome igual ao da tabela do README
- [ ] PNG com fundo transparente
- [ ] Corpo inteiro, virado para a esquerda
- [ ] Pixel art nítida, sem borda borrada
- [ ] Sem texto nem marca d'água
- [ ] Tamanho entre 128 e 640 px no maior lado
