# Tower Defense 2D (C# / Unity)

Trabalho G2 de Paradigmas de Linguagens de Programação, turma 3N, grupo 5.
Paradigma: **orientado a eventos**.

Jogar no navegador: https://matheusmpagel.github.io/towerdefense/

## Objetivo do jogo

Os inimigos andam pelo caminho até a base. O jogador posiciona personagens (torres) nos slots para impedir que eles cheguem lá.

- **Vitória:** sobreviver a todas as ondas.
- **Derrota:** a vida da base chega a zero, ou um Boss alcança a base (derrota imediata).

## Regra de ouro: a torre não pergunta se há inimigos

Nenhuma torre tem `Update()` procurando inimigos. Todo o jogo conversa por uma central de avisos (Event Bus):

| Peça | Arquivo | Papel |
|------|---------|-------|
| Central de Avisos | `Assets/Scripts/Core/CentralDeAvisos.cs` | Classe estática com `delegate`s e `event`s. Todo mundo publica e escuta aqui. |
| Sensor de Alcance | `Assets/Scripts/Combate/SensorDeAlcance.cs` | Só reage a `OnTriggerEnter2D`/`OnTriggerExit2D` e avisa a central. |
| Torre | `Assets/Scripts/Combate/Torre.cs` | Assina `OnInimigoEntrouNoAlcance`, `OnInimigoMorreu` etc. em `OnEnable` e cancela em `OnDisable`. |
| Inimigo | `Assets/Scripts/Combate/Inimigo.cs` | Publica dano, morte e chegada na base. |
| Economia, base, ondas | `Assets/Scripts/Sistemas/` | Escutam os eventos (ex.: inimigo morreu, então soma ouro). |
| HUD | `Assets/Scripts/UI/HudCentralDeAvisos.cs` | Só escuta eventos para atualizar a tela. |

Fluxo de um tiro, sem nenhuma peça chamar a outra diretamente:

```
Inimigo entra no colisor do sensor
  -> SensorDeAlcance publica OnInimigoEntrouNoAlcance(torre, inimigo)
  -> Torre escuta e começa a disparar
  -> Projétil acerta, Inimigo publica OnInimigoMorreu(inimigo, ouro)
  -> GerenciadorDeEconomia soma ouro, HUD atualiza, Torre remove o alvo
```

Eventos disponíveis na central: `OnInimigoSpawnado`, `OnInimigoEntrouNoAlcance`, `OnInimigoSaiuDoAlcance`, `OnInimigoRecebeuDano`, `OnInimigoMorreu`, `OnInimigoChegouNaBase`, `OnTorreConstruida`, `OnTorreDisparou`, `OnTorreVendida`, `OnOuroAlterado`, `OnVidaBaseAlterada`, `OnOndaIniciada`, `OnOndaConcluida`, `OnJogoEncerrado`, entre outros (bosses, QTE, equipe, velocidade).

## Elementos

Cada personagem tem um elemento, e os inimigos recebem elementos de acordo com o mapa.

- Atacar um elemento fraco contra o seu: **+50% de dano**.
- Atacar um elemento que resiste ao seu: **-50% de dano**.
- **Neutro** não tem fraqueza nem vantagem.

| Elemento | Fraco contra |
|----------|--------------|
| Fogo | Água |
| Água | Raio |
| Gelo | Fogo |
| Raio | Terra |
| Luz | Escuridão |
| Escuridão | Luz |
| Terra | Vento |
| Vento | Gelo |

A tabela está em `Assets/Scripts/Combate/Elemento.cs`. O botão **?** dentro do jogo abre o guia com os elementos, atributos e modificadores dos inimigos.

## Personagens e poderes

Cada personagem tem um poder único, numa classe própria em `Assets/Scripts/Combate/Poderes/` (ex.: `PoderKratos`, `PoderJotaro`). Todas herdam de `PoderPersonagem`, que **escuta a Central de Avisos** e repassa só os eventos que interessam:

- `AoDisparar`: a torre atirou (`OnTorreDisparou`)
- `AoAbaterInimigo`: um inimigo que ela acertou morreu (`OnInimigoMorreu`)
- `AoBaseAtingida`: a base levou dano (`OnInimigoChegouNaBase`)
- `AoOndaIniciada`, `AoInimigoSpawnado`, `AoInimigoEntrouNoAlcance`, `AoQualquerDano`

**Efeitos visuais:** `Assets/Scripts/Visual/EfeitosDePoder.cs` escuta `OnPoderAtivado` (o nome do poder sobe acima da torre e um anel na cor do elemento se expande) e `OnPoderAtingiu` (clarão no inimigo atingido pelo poder). Não depende de sprite: funciona com o quadrado colorido e com qualquer imagem que for colocada.

Nenhum poder pergunta nada à torre. Quando um poder rende ouro ou cura a base, ele publica `OnOuroBonus` ou `OnBaseCurada`, e a economia e a base escutam. Quando ativa, publica `OnPoderAtivado` e o aviso aparece no log da HUD.

| Personagem | Elemento | Poder |
|------------|----------|-------|
| Cloud Strife | Raio | **Omnislash**: Limit Break: enche 10% por ataque e 25% quando a base é atingida. Em 100%, desfere 7 cortes rápidos (0,8x cada), saltando para o próximo inimigo se o alvo cair. |
| Scaramouche | Vento | **Kyougen: Cinco Cerimônias**: A cada 4 ataques, 5 rajadas de vento caem em inimigos aleatórios do alcance e os deixam lentos. |
| Raiden | Raio | **Zandatsu**: Quando o alvo fica abaixo de 30% de vida, corta e elimina na hora; os 3 ataques seguintes causam dano dobrado. |
| Artoria Pendragon | Luz | **Excalibur**: O primeiro ataque de cada onda é a Excalibur: dano 3x em todos no alcance. Avalon: uma vez por partida, quando a base é atingida, cura 2. |
| Shirou Emiya | Neutro | **Unlimited Blade Works**: Cada ataque guarda uma espada; com 10 guardadas, todas caem de uma vez em inimigos aleatórios. |
| Charlotte Katakuri | Terra | **Observação do Futuro**: Prevê quem vai chegar primeiro: a cada 6 ataques, prende no mochi o inimigo mais avançado por 2s e causa dano dobrado. |
| Johnny Joestar | Neutro | **Tusk**: Evolui do Act 1 ao Act 4 a cada 10 abates: +25% de dano por Act. No Act 4, a rotação infinita deixa o alvo lento. |
| Kirito | Escuridão | **Starburst Stream**: A cada 8 ataques, combo de 16 golpes com as duas espadas; se o alvo cair, passa para o próximo. |
| Sojourn | Raio | **Railgun**: Carrega 10% por ataque e 30% por abate; em 100%, disparo perfurante de dano 3x em todos no alcance. |
| Caveira | Terra | **Interrogatório**: Passos Silenciosos: o primeiro ataque em cada inimigo causa dano dobrado. A cada 3 abates interroga: ouro triplo e o próximo inimigo a surgir entra lento. |
| Poseidon | Água | **Maremoto**: A cada 5 ataques, onda em todos no alcance que deixa lentos. Senhor dos Mares: +1 de dano a cada onda vencida. |
| Miyamoto Musashi | Vento | **Niten Ichi-ryu**: Duas espadas: todo ataque golpeia o alvo uma segunda vez. Livro dos Cinco Anéis: +2 de dano a cada onda sobrevivida. |
| Sem Rosto | Neutro | **Devorar**: Cada abate é devorado: +1 de dano (até +30). A cada 5 abates, cospe 5 de ouro. |
| Angel Devil | Luz | **Toque da Vida**: Rouba anos de vida: cada abate guarda o ouro do inimigo como anos; com 60 anos, cura 1 da base. A cada 10 ataques, o toque deixa o alvo lento. |
| Mega Charizard X | Fogo | **Chama Azul**: Cada ataque queima o alvo por 2s. Se ele morrer queimando, explode e atinge quem estiver perto. |
| Alucard | Escuridão | **Restrição Nível Zero**: Quando a base é atingida, libera o selo por 8s: dispara as duas pistolas (dano dobrado) e cada abate absorve a alma (+1 de dano permanente). |
| Kratos | Fogo | **Fúria de Esparta**: A fúria enche 10% por ataque e 25% quando a base é atingida. Cheia: 6s de modo berserker, dano 2,5x e as Lâminas do Caos acertam quem está em volta do alvo. |
| Vergil | Escuridão | **Judgment Cut End**: A cada 12 ataques, para por meio segundo e corta todos no alcance (dano 2x). Depois de cada uso fica mais forte: +2 de dano. |
| Roronoa Zoro | Vento | **Santoryu**: Três espadas: cada ataque também corta mais 2 inimigos. A cada 15 ataques, Asura: três cortes em todos no alcance. |
| Guts | Escuridão | **Armadura Berserker**: Quando a base é atingida (e a cada 5 ondas, no Eclipse) veste a armadura por 8s: dano dobrado e a Dragon Slayer acerta todos perto do alvo. |
| Frieren | Luz | **Mana Escondida**: Esconde a mana: o primeiro ataque de cada onda causa dano 4x. A cada 3 ataques, Zoltraak extra (dano 3x contra Boss, como caçadora de demônios). |
| Gilgamesh | Luz | **Enuma Elish**: Gate of Babylon: cada ataque dispara 3 tesouros em inimigos aleatórios. A cada 25 ataques, Enuma Elish: dano 5x em todos no alcance. |
| Sung Jin-Woo | Escuridão | **Arise**: Cada abate levanta um soldado das sombras (até 10). A cada ataque, cada soldado golpeia um inimigo aleatório. |
| Rock Lee | Terra | **Oito Portões**: A cada 8 abates abre um portão (+10% de dano cada). No oitavo, Portão da Morte: dano 3x por 10s e depois os portões se fecham. |
| Madoka Kaname | Luz | **Lei dos Ciclos**: Flechas que também acertam um segundo inimigo. Uma vez por partida, depois de a base ser atingida 3 vezes, cura 3 e purifica todos os inimigos comuns no alcance. |
| Inuyasha | Vento | **Ferida do Vento**: A cada 5 ataques, golpe em todos no alcance. Contra Boss vira Bakuryuha: dano 2,5x. |
| Columbina | Água | **Canção da Lua**: A cada 10 ataques canta: todos no alcance ficam bem lentos por 3s. A cada 15 abates, cura 1 da base. |
| Sailor Moon | Luz | **Moon Healing Escalation**: Purifica na hora inimigos comuns com menos de 30% de vida. A cada 5 purificados, ganha 10 de ouro. |
| Sailor Mercury | Gelo | **Shine Aqua Illusion**: Cada ataque congela o alvo por 0,4s (o mesmo inimigo só pode ser congelado de novo depois de 3s). |
| Sailor Venus | Luz | **Love-Me Chain**: A corrente salta do alvo para o inimigo mais próximo, até 3 saltos, perdendo força a cada salto. |
| Lelouch | Escuridão | **Geass**: A cada 12 ataques dá uma ordem ao inimigo mais avançado: se for comum, morre; se for Boss ou criatura forte, fica parado por 3s. |
| Byakuya Kuchiki | Vento | **Senbonzakura Kageyoshi**: A cada 4 ataques, mil pétalas cortam todos no alcance três vezes seguidas. |
| Red | Neutro | **Time Pokémon**: Reveza os pokémons a cada ataque: Pikachu (choque que paralisa), Charizard (queimadura) e Blastoise (jato que deixa lentos em volta). |
| Monkey D. Luffy | Neutro | **Gear 5**: Quando a base é atingida (e a cada 3 ondas) ativa o Gear 5 por 8s: dano dobrado e cada golpe deixa o inimigo de borracha, parado por 0,5s. |
| Izuku Midoriya | Raio | **Detroit Smash 100%**: O One For All sobe 5% a cada ataque e dá esse tanto de dano extra. Em 100%, Detroit Smash: dano 5x no alvo e 1,5x em volta, e volta para 20%. |
| Lady Nagant | Neutro | **Bala Teleguiada**: Cada tiro faz curva e também acerta o inimigo com mais vida no alcance. A cada 8 tiros, disparo certeiro de dano 2x nele. |
| Yuji Itadori | Neutro | **Black Flash**: 12% de chance por golpe de acertar um Black Flash (dano 2,5x). Depois de um, entra na zona por 5s e a chance sobe para 35%. |
| Tomura Shigaraki | Terra | **Decadência**: Inimigo atingido começa a se desfazer: quando morre, a decadência pula para o inimigo mais próximo, em cadeia. |
| Mahito | Escuridão | **Expansão de Domínio**: A cada 20 ataques, Autoencarnação da Perfeição: todos os inimigos comuns no alcance perdem 15% da vida máxima. A cada 4 abates, +1 de dano. |
| Light Yagami | Escuridão | **Death Note**: A cada 10 ataques escreve o nome do alvo no caderno: se for comum, ele morre 4 segundos depois, de ataque cardíaco. |
| Sesshomaru | Luz | **Bakusaiga**: A cada 6 ataques, golpe de dano 3x que destrói em volta: quem estiver perto do alvo leva dano também. |
| Eijiro Kirishima | Terra | **Red Riot Unbreakable**: Quando a base é atingida, endurece e devolve a vida perdida (recarga de 30s). Depois disso, +50% de dano por 5s. |
| All Might | Vento | **United States of Smash**: Uma vez por onda, guarda o golpe para o inimigo com mais vida no alcance (Boss ou alguém resistente) e causa dano 8x. |
| Mizuki | Água | **Veneno da Serpente Branca**: Cada ataque envenena o alvo (5 ticks de dano) e o deixa um pouco lento. |
| Tomoe | Fogo | **Fogo de Raposa**: Duas chamas de raposa giram em volta: a cada ataque, atingem 2 inimigos aleatórios e os deixam queimando. |
| Kurama | Vento | **Leque do Tengu**: A cada 5 ataques, uma ventania atinge todos no alcance e os prende no lugar por 1s. |
| Howl | Fogo | **Calcifer**: Quanto mais inimigos no alcance, mais forte o fogo: +15% de dano por inimigo além do alvo. |
| Kanade Tachibana | Luz | **Delay**: Hand Sonic com Delay: meio segundo depois de cada golpe, uma imagem repete o ataque no mesmo alvo. |
| Hua Cheng | Escuridão | **Borboletas Prateadas**: Cada abate solta 3 borboletas que atacam inimigos aleatórios no alcance (e podem abater outros, soltando mais borboletas). |
| Xie Lian | Luz | **Ruoye**: A cada 6 ataques, a faixa Ruoye amarra o alvo por 1s. A cada 12 abates, a bênção do príncipe cura 1 da base. |
| Divindade do Vento | Vento | **Leque do Vento**: A cada 8 ataques, um vendaval deixa todos no alcance lentos e 5 rajadas acertam inimigos aleatórios. |
| Naraku | Escuridão | **Miasma**: Cada ataque espalha miasma em todos no alcance (dano pequeno). Absorve os primeiros 30 abates: +1 de dano cada. |
| Kuga | Neutro | **Ataque em Sequência**: Cada golpe seguido no mesmo alvo soma +20% de dano (até +100%). Trocar de alvo zera a sequência. |
| Jotaro Kujo | Neutro | **Star Platinum: The World**: A cada 10 ataques para o tempo: todos no alcance ficam parados por 2,5s enquanto o Star Platinum dá 10 socos seguidos. |
| Mahoraga | Neutro | **Adaptação**: Se adapta a cada tipo de inimigo: +5% de dano contra aquele tipo a cada golpe, até +100%. |
| Helldiver | Fogo | **Estratagemas**: A cada 8 ataques chama um estratagema, em rodízio: Orbital 380mm (dano 3x em todos), Napalm (queima todos) e Reabastecimento (+15 de ouro). |
| Qifrey | Luz | **Magia de Desenho**: A cada 4 ataques desenha um glifo aleatório: gelo (para todos por 1s), fogo (dano em todos) ou vento (deixa todos lentos). |
| Roy Mustang | Fogo | **Alquimia das Chamas**: Cada estalo explode em volta do alvo. Inútil na chuva: contra inimigos de Água a explosão quase não faz efeito. |
| King Bradley | Neutro | **Olho Supremo**: Vê tudo: cada ataque também acerta o inimigo com menos vida no alcance. A cada 6 ataques, 6 cortes seguidos no alvo. |
| SCP-096 | Escuridão | **Rosto Visto**: O primeiro inimigo que entra no alcance viu o rosto dele: todo ataque também acerta esse inimigo com dano 3x até ele morrer, onde quer que esteja. |
| Chara | Escuridão | **Determinação**: A cada 20 ataques, teleporta atrás do inimigo com mais vida no alcance e causa 999999 de dano. |
| Lain | Raio | **Erase**: Uma vez por partida, quando houver 5 ou mais inimigos no alcance, apaga todos os inimigos comuns de uma vez. |
| Ranpo Edogawa | Luz | **Super Dedução**: Detetive: no início de cada onda revela quantos inimigos vêm. Quase não causa dano, mas cada inimigo que ele examina fica exposto e leva +50% de dano de TODAS as torres. |
| Minato Namikaze | Raio | **Hiraishin**: Cada ataque crava uma kunai no alvo. A cada 6 ataques, teleporta entre todas as kunais e golpeia cada inimigo marcado. |
| Übel | Vento | **Corte Imaginário**: Corta o que acredita que pode cortar: dano 3x extra em inimigos comuns, nenhum dano extra em Boss e criaturas fortes. |
| Chrollo Lucilfer | Escuridão | **Indoor Fish**: A cada 3 ataques solta um peixe de nen (até 3 ao mesmo tempo) que nada pela arena por 4s mordendo inimigos aleatórios. |

Atributos de cada um em `Assets/Scripts/Editor/GeradorDePrefabsEditor.cs`. Os prefabs são criados pelo menu **Tower Defense > Gerar ou Recriar Prefabs Padrão**.

## O que foi feito na branch `personagens-elementos`

Feito sem Unity e sem testar. Antes de juntar na `main`, alguém com Unity precisa seguir o passo a passo abaixo.

- **66 personagens** das listas do grupo, cada um com elemento, custo, dano, alcance e velocidade de ataque.
- **Um poder único por personagem**, cada um numa classe em `Assets/Scripts/Combate/Poderes/`, todos herdando de `PoderPersonagem`.
- **Três eventos novos na Central de Avisos:** `OnPoderAtivado` (vai para o log da HUD), `OnOuroBonus` (a economia escuta) e `OnBaseCurada` (a base escuta).
- **`Torre`:** expõe `AlvosNoAlcance` e ganhou `AumentarDano`, usados pelos poderes.
- **`Inimigo`:** ganhou `VidaAtual` e `AplicarLentidao` (fator 0 deixa parado), usados pelos poderes de lentidão e de parar o tempo.
- **Efeitos visuais dos poderes** (`EfeitosDePoder`), criados pelo `InicializadorDoJogo` e ligados só por eventos.
- **Tela de seleção de mapas:** ao clicar em JOGAR abre a escolha entre 9 mapas, cada um com miniatura do cenário e o elemento dos inimigos: Vulcão (Fogo), Ilhas do Oceano (Água), Tundra Congelada (Gelo), Planície da Tempestade (Raio), Templo Celeste (Luz), Abismo Sombrio (Escuridão), Cânion do Deserto (Terra), Planalto dos Ventos (Vento) e Campos Verdes (sem elemento), além de ALEATÓRIO. A escolha fica em `SelecaoDeMapa` e vale também ao reiniciar a partida. O `Caminho` aplica o elemento nos inimigos e no Boss, e o nome do mapa aparece no log da HUD.
- **Mapa em pixel art** gerado em código (`Assets/Scripts/Visual/FabricaMapa.cs`): grama com flores e arbustos, trilha de terra seguindo os pontos do `Caminho`, portal de spawn, forte da base e slots como placas de pedra. Não usa imagem externa. Para voltar à linha cinza antiga, marcar `usarLinhaSimples` no `Caminho`.
- **Gerador de prefabs:** cria um prefab e um projétil na cor do elemento para cada personagem, já com o poder. Se existir sprite, usa o sprite.
- **Tela de personagens:** com mais de 9 personagens, os cards encolhem para 8 colunas.

### Passo a passo no Unity

1. `git checkout personagens-elementos` e abrir o projeto no Unity.
2. Esperar compilar e corrigir algum erro que aparecer no Console.
3. (Opcional) Colocar os sprites, como explicado abaixo.
4. Rodar o menu **Tower Defense > Gerar ou Recriar Prefabs Padrão**. Atenção: ele recria também os prefabs que já existem (Cloud, torre básica), então mudanças feitas à mão neles se perdem.
5. Dar Play, equipar alguns personagens e conferir no log da HUD as mensagens `[Poder] ...`.
6. Conferir se a tela de escolha de personagens comporta todos. Se não couber, aumentar o painel ou colocar um `ScrollRect` no `GridPersonagens` (`Assets/Scripts/UI/TelaInicialMenu.cs`).
7. Gerar a build WebGL de novo e dar merge na `main` para atualizar o site.

## Como colocar os sprites

Especificação completa do formato (tamanho, fundo, direção, checklist) em [`GUIA-SPRITES.md`](GUIA-SPRITES.md).

O gerador procura um PNG com o nome do arquivo do personagem. Se achar, usa a imagem; se não achar, o personagem fica como quadrado na cor do elemento.

1. Salvar a imagem em `Assets/Sprites/Personagens/` com o nome exato da tabela abaixo (maiúsculas e minúsculas contam).
2. A imagem precisa ser PNG com fundo transparente, de corpo inteiro, com o personagem **virado para a esquerda** (o jogo espelha sozinho quando ele ataca para a direita).
3. Rodar **Tower Defense > Gerar ou Recriar Prefabs Padrão**. O gerador já configura a importação (Sprite, filtro Point, sem compressão) e adiciona a animação de idle e de ataque.
4. Se os personagens ficarem grandes ou pequenos demais, mudar `PixelsPorUnidadeSprites` no topo de `Assets/Scripts/Editor/GeradorDePrefabsEditor.cs` (padrão 380, o mesmo do Cloud; número maior deixa o personagem menor) e rodar o menu de novo.

Para trocar só um personagem, basta substituir o PNG e rodar o menu outra vez.

| Personagem | Nome do arquivo |
|------------|-----------------|
| Scaramouche | `Scaramouche.png` |
| Raiden | `RaidenMGR.png` |
| Artoria Pendragon | `Artoria.png` |
| Shirou Emiya | `Shirou.png` |
| Charlotte Katakuri | `Katakuri.png` |
| Johnny Joestar | `JohnnyJoestar.png` |
| Kirito | `Kirito.png` |
| Sojourn | `Sojourn.png` |
| Caveira | `Caveira.png` |
| Poseidon | `Poseidon.png` |
| Miyamoto Musashi | `Musashi.png` |
| Sem Rosto | `SemRosto.png` |
| Angel Devil | `AngelDevil.png` |
| Mega Charizard X | `MegaCharizardX.png` |
| Alucard | `Alucard.png` |
| Kratos | `Kratos.png` |
| Vergil | `Vergil.png` |
| Roronoa Zoro | `Zoro.png` |
| Guts | `Guts.png` |
| Frieren | `Frieren.png` |
| Gilgamesh | `Gilgamesh.png` |
| Sung Jin-Woo | `JinWoo.png` |
| Rock Lee | `RockLee.png` |
| Madoka Kaname | `Madoka.png` |
| Inuyasha | `Inuyasha.png` |
| Columbina | `Columbina.png` |
| Sailor Moon | `SailorMoon.png` |
| Sailor Mercury | `SailorMercury.png` |
| Sailor Venus | `SailorVenus.png` |
| Lelouch | `Lelouch.png` |
| Byakuya Kuchiki | `Byakuya.png` |
| Red | `Red.png` |
| Monkey D. Luffy | `Luffy.png` |
| Izuku Midoriya | `Izuku.png` |
| Lady Nagant | `LadyNagant.png` |
| Yuji Itadori | `Itadori.png` |
| Tomura Shigaraki | `Shigaraki.png` |
| Mahito | `Mahito.png` |
| Light Yagami | `LightYagami.png` |
| Sesshomaru | `Sesshomaru.png` |
| Eijiro Kirishima | `Kirishima.png` |
| All Might | `AllMight.png` |
| Mizuki | `Mizuki.png` |
| Tomoe | `Tomoe.png` |
| Kurama | `Kurama.png` |
| Howl | `Howl.png` |
| Kanade Tachibana | `Kanade.png` |
| Hua Cheng | `HuaCheng.png` |
| Xie Lian | `XieLian.png` |
| Divindade do Vento | `DivindadeDoVento.png` |
| Naraku | `Naraku.png` |
| Kuga | `Kuga.png` |
| Jotaro Kujo | `Jotaro.png` |
| Mahoraga | `Mahoraga.png` |
| Helldiver | `Helldiver.png` |
| Qifrey | `Qifrey.png` |
| Roy Mustang | `RoyMustang.png` |
| King Bradley | `KingBradley.png` |
| SCP-096 | `Scp096.png` |
| Chara | `Chara.png` |
| Lain | `Lain.png` |
| Ranpo Edogawa | `Ranpo.png` |
| Minato Namikaze | `Minato.png` |
| Übel | `Ubel.png` |
| Chrollo Lucilfer | `Chrollo.png` |

## Como rodar

1. Abrir a pasta no Unity Hub (versão `6000.6.11f1`).
2. Abrir `Assets/Scenes/SampleScene.unity` e dar Play.

A versão web fica em `docs/` e é publicada pelo GitHub Pages a cada push na `main`.
