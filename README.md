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

Cada personagem tem um poder. O poder é um componente que **escuta a Central de Avisos** (`OnTorreDisparou`, `OnInimigoMorreu`, `OnInimigoChegouNaBase`) e reage. Ele nunca pergunta à torre se ela atirou. Quando um poder rende ouro ou cura a base, ele publica `OnOuroBonus` ou `OnBaseCurada`, e a economia e a base escutam esses eventos. Quando ativa, publica `OnPoderAtivado` e o aviso aparece no log da HUD.

Código em `Assets/Scripts/Combate/Poderes/`. Todos herdam de `PoderPersonagem` (polimorfismo):

| Poder | O que faz | Exemplos |
|-------|-----------|----------|
| `PoderFuria` | Base atingida ou a cada 8 ataques: dano dobrado por 5s (berserker) | Kratos, Guts, Alucard, Luffy (Gear 5), Rock Lee |
| `PoderCombo` | A cada 5 ataques, sequência de 6 golpes rápidos | Kirito, Vergil, Minato, Itadori |
| `PoderCarregado` | Carrega a cada ataque; cheio, 4x no alvo e 1,5x em área | Sojourn, Artoria, Frieren, All Might |
| `PoderOnda` | A cada 4 ataques, dano em área e lentidão | Poseidon, Byakuya, Sailor Mercury |
| `PoderPararTempo` | A cada 10 ataques, inimigos no alcance param por 2,5s | Jotaro, Lelouch |
| `PoderQueimadura` | Queima o alvo por 3 ticks e respinga em volta | Mega Charizard X, Roy Mustang |
| `PoderAlvosExtras` | Cada ataque atinge mais 2 inimigos | Zoro, Musashi, Gilgamesh, Chrollo |
| `PoderOuro` | A cada 3 abates, ouro em dobro | Caveira, Ranpo |
| `PoderCuraBase` | A cada 8 abates, +1 de vida na base | Angel Devil, Madoka, Xie Lian |
| `PoderCrescer` | Cada abate dá +1 de dano (até +30) | Sem Rosto, Jin-Woo, Mahoraga |
| `PoderExecutar` | Mata na hora inimigo comum com menos de 25% de vida | Light Yagami, Übel, SCP-173 |
| `PoderApagar` | Uma vez por partida, apaga todos os comuns no alcance | Lain |
| `PoderGolpeNoMaisForte` | A cada 20 ataques, 999999 no inimigo com mais vida | Chara |

A lista completa (66 personagens, com elemento, atributos e nome do poder) está em `Assets/Scripts/Editor/GeradorDePrefabsEditor.cs`. Os prefabs são criados pelo menu **Tower Defense > Gerar ou Recriar Prefabs Padrão**. Sem sprite, cada torre aparece como quadrado na cor do elemento.

## Como rodar

1. Abrir a pasta no Unity Hub (versão `6000.6.11f1`).
2. Abrir `Assets/Scenes/SampleScene.unity` e dar Play.

A versão web fica em `docs/` e é publicada pelo GitHub Pages a cada push na `main`.
