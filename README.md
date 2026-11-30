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

## Personagens

| Personagem | Elemento | Origem |
|------------|----------|--------|
| Cloud Strife | Raio | Final Fantasy VII |
| Kirito | Gelo | Sword Art Online |
| Sojourn | Raio | Overwatch |
| Caveira | Terra | Rainbow Six Siege |
| Poseidon | Água | Mitologia grega |
| Miyamoto Musashi | Vento | Vagabond |
| Sem Rosto | Neutro | A Viagem de Chihiro |
| Angel Devil | Luz | Chainsaw Man |
| Mega Charizard X | Fogo | Pokémon |
| Alucard | Escuridão | Hellsing |

Os personagens novos são gerados pelo menu **Tower Defense > Gerar ou Recriar Prefabs Padrão**, a partir da lista em `Assets/Scripts/Editor/GeradorDePrefabsEditor.cs`. Sprites em `Assets/Sprites/Personagens/`.

## Como rodar

1. Abrir a pasta no Unity Hub (versão `6000.6.11f1`).
2. Abrir `Assets/Scenes/SampleScene.unity` e dar Play.

A versão web fica em `docs/` e é publicada pelo GitHub Pages a cada push na `main`.
