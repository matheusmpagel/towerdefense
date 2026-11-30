#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Visual;
using TowerDefense.Combate.Poderes;

namespace TowerDefense.EditorTools
{
    /// <summary>
    /// Gera automaticamente os Prefabs editáveis em Assets/Resources/Prefabs/:
    /// InimigoBasico, TorreBasica, ProjetilBasico, CorteEspadaRaio, CloudStrife e os personagens das listas do grupo, cada um com seu poder.
    /// Preserva quaisquer edições feitas pelo usuário nos prefabs existentes.
    /// </summary>
    [InitializeOnLoad]
    public static class GeradorDePrefabsEditor
    {
        private const string PastaPrefabs = "Assets/Resources/Prefabs";
        private const string CaminhoInimigo = PastaPrefabs + "/InimigoBasico.prefab";
        private const string CaminhoTorre = PastaPrefabs + "/TorreBasica.prefab";
        private const string CaminhoProjetil = PastaPrefabs + "/ProjetilBasico.prefab";
        private const string CaminhoCorteEspada = PastaPrefabs + "/CorteEspadaRaio.prefab";
        private const string CaminhoCloud = PastaPrefabs + "/CloudStrife.prefab";
        private const string CaminhoSpriteCloud = "Assets/Sprites/Personagens/CloudStrife.png";
        private const string PastaSprites = "Assets/Sprites/Personagens";
        // Tamanho dos sprites no jogo: número maior = personagem menor.
        private const float PixelsPorUnidadeSprites = 380f;

        // Personagens das listas do grupo: cada um com um poder (Assets/Scripts/Combate/Poderes).
        // Sprite opcional em Assets/Sprites/Personagens/<Arquivo>.png; sem ele, quadrado na cor do elemento.
        private struct DadosPersonagem
        {
            public string Arquivo, Nome, NomePoder, DescricaoPoder;
            public Elemento Elemento; public int Custo, Dano;
            public float Alcance, Intervalo; public System.Type Poder;
            public DadosPersonagem(string arquivo, string nome, Elemento elemento, int custo, int dano,
                float alcance, float intervalo, System.Type poder, string nomePoder, string descricaoPoder)
            {
                Arquivo = arquivo; Nome = nome; Elemento = elemento; Custo = custo; Dano = dano;
                Alcance = alcance; Intervalo = intervalo; Poder = poder; NomePoder = nomePoder; DescricaoPoder = descricaoPoder;
            }
        }

        private static readonly DadosPersonagem[] PersonagensExtras =
        {
            new DadosPersonagem("Scaramouche", "Scaramouche", Elemento.Vento, 65, 23, 3.40f, 0.70f, typeof(PoderScaramouche), "Kyougen: Cinco Cerimônias", "A cada 4 ataques, 5 rajadas de vento caem em inimigos aleatórios do alcance e os deixam lentos."),
            new DadosPersonagem("RaidenMGR", "Raiden", Elemento.Raio, 65, 18, 2.80f, 0.50f, typeof(PoderRaidenMGR), "Zandatsu", "Quando o alvo fica abaixo de 20% de vida, corta e elimina na hora; os 3 ataques seguintes causam +50% de dano."),
            new DadosPersonagem("Artoria", "Artoria Pendragon", Elemento.Luz, 65, 30, 3.60f, 0.95f, typeof(PoderArtoria), "Excalibur", "O primeiro ataque de cada onda é a Excalibur: dano 4x em todos no alcance. Avalon: uma vez por partida, quando a base é atingida, cura 2."),
            new DadosPersonagem("Shirou", "Shirou Emiya", Elemento.Neutro, 65, 23, 3.40f, 0.70f, typeof(PoderShirou), "Unlimited Blade Works", "Cada ataque guarda uma espada; com 10 guardadas, todas caem de uma vez em inimigos aleatórios."),
            new DadosPersonagem("Katakuri", "Charlotte Katakuri", Elemento.Terra, 65, 30, 3.00f, 0.85f, typeof(PoderKatakuri), "Observação do Futuro", "Prevê quem vai chegar primeiro: a cada 6 ataques, prende no mochi o inimigo mais avançado por 2s e causa dano dobrado."),
            new DadosPersonagem("JohnnyJoestar", "Johnny Joestar", Elemento.Neutro, 65, 30, 4.00f, 1.00f, typeof(PoderJohnnyJoestar), "Tusk", "Evolui do Act 1 ao Act 4 a cada 10 abates: +20% de dano por Act. No Act 4, a rotação infinita deixa o alvo lento."),
            new DadosPersonagem("Kirito", "Kirito", Elemento.Escuridao, 65, 16, 3.00f, 0.45f, typeof(PoderKirito), "Starburst Stream", "A cada 8 ataques, combo de 16 golpes com as duas espadas; se o alvo cair, passa para o próximo."),
            new DadosPersonagem("Sojourn", "Sojourn", Elemento.Raio, 65, 32, 4.40f, 1.10f, typeof(PoderSojourn), "Railgun", "Carrega 10% por ataque e 30% por abate; em 100%, disparo perfurante de dano 3x em todos no alcance."),
            new DadosPersonagem("Caveira", "Caveira", Elemento.Terra, 65, 29, 2.80f, 0.80f, typeof(PoderCaveira), "Interrogatório", "Passos Silenciosos: o primeiro ataque em cada inimigo causa +75% de dano. A cada 3 abates interroga: ouro em dobro e o próximo inimigo a surgir entra lento."),
            new DadosPersonagem("Poseidon", "Poseidon", Elemento.Agua, 65, 29, 3.60f, 0.90f, typeof(PoderPoseidon), "Maremoto", "A cada 5 ataques, onda em todos no alcance que deixa lentos. Senhor dos Mares: +1 de dano a cada onda vencida."),
            new DadosPersonagem("Musashi", "Miyamoto Musashi", Elemento.Vento, 65, 18, 2.80f, 0.50f, typeof(PoderMusashi), "Niten Ichi-ryu", "Duas espadas: todo ataque golpeia o alvo uma segunda vez (40% do dano). Livro dos Cinco Anéis: +1 de dano a cada onda sobrevivida."),
            new DadosPersonagem("SemRosto", "Sem Rosto", Elemento.Neutro, 65, 24, 3.20f, 0.70f, typeof(PoderSemRosto), "Devorar", "Cada abate é devorado: +1 de dano (até +10). A cada 5 abates, cospe 5 de ouro."),
            new DadosPersonagem("AngelDevil", "Angel Devil", Elemento.Luz, 65, 30, 3.80f, 0.95f, typeof(PoderAngelDevil), "Toque da Vida", "Rouba anos de vida: cada abate guarda o ouro do inimigo como anos; com 30 anos, cura 1 da base. A cada 10 ataques, o toque deixa o alvo lento."),
            new DadosPersonagem("MegaCharizardX", "Mega Charizard X", Elemento.Fogo, 65, 36, 3.40f, 1.10f, typeof(PoderMegaCharizardX), "Chama Azul", "Cada ataque queima o alvo por 2s. Se ele morrer queimando, explode e atinge quem estiver perto."),
            new DadosPersonagem("Alucard", "Alucard", Elemento.Escuridao, 65, 27, 3.60f, 0.85f, typeof(PoderAlucard), "Restrição Nível Zero", "Quando a base é atingida (8s) ou a cada 15 ataques (4s), libera o selo: dispara as duas pistolas (dano dobrado) e cada abate absorve a alma (+1 de dano permanente, até +10)."),
            new DadosPersonagem("Kratos", "Kratos", Elemento.Fogo, 65, 31, 2.80f, 0.85f, typeof(PoderKratos), "Fúria de Esparta", "A fúria enche 8% por ataque e 25% quando a base é atingida. Cheia: 5s de modo berserker, dano dobrado e as Lâminas do Caos acertam quem está em volta do alvo."),
            new DadosPersonagem("Vergil", "Vergil", Elemento.Escuridao, 65, 20, 3.20f, 0.60f, typeof(PoderVergil), "Judgment Cut End", "A cada 12 ataques, para por meio segundo e corta todos no alcance (dano 2x). Depois de cada uso fica mais forte: +2 de dano (até +10)."),
            new DadosPersonagem("Zoro", "Roronoa Zoro", Elemento.Vento, 65, 22, 2.80f, 0.60f, typeof(PoderZoro), "Santoryu", "Três espadas: cada ataque também corta mais 1 inimigo. A cada 15 ataques, Asura: três cortes em todos no alcance."),
            new DadosPersonagem("Guts", "Guts", Elemento.Escuridao, 65, 38, 2.60f, 1.00f, typeof(PoderGuts), "Armadura Berserker", "Quando a base é atingida (e a cada 5 ondas, no Eclipse) veste a armadura por 8s: dano dobrado e a Dragon Slayer acerta todos perto do alvo."),
            new DadosPersonagem("Frieren", "Frieren", Elemento.Luz, 65, 29, 4.40f, 1.00f, typeof(PoderFrieren), "Mana Escondida", "Esconde a mana: o primeiro ataque de cada onda causa dano 4x. A cada 4 ataques, Zoltraak extra (dano 2,5x contra Boss, como caçadora de demônios)."),
            new DadosPersonagem("Gilgamesh", "Gilgamesh", Elemento.Luz, 65, 24, 4.00f, 0.80f, typeof(PoderGilgamesh), "Enuma Elish", "Gate of Babylon: cada ataque dispara 2 tesouros em inimigos aleatórios. A cada 25 ataques, Enuma Elish: dano 5x em todos no alcance."),
            new DadosPersonagem("JinWoo", "Sung Jin-Woo", Elemento.Escuridao, 65, 24, 3.20f, 0.70f, typeof(PoderJinWoo), "Arise", "Cada abate levanta um soldado das sombras (até 5). A cada ataque, cada soldado golpeia um inimigo aleatório."),
            new DadosPersonagem("RockLee", "Rock Lee", Elemento.Terra, 65, 18, 2.40f, 0.45f, typeof(PoderRockLee), "Oito Portões", "A cada 8 abates abre um portão (+10% de dano cada). No oitavo, Portão da Morte: dano 3x por 10s e depois os portões se fecham."),
            new DadosPersonagem("Madoka", "Madoka Kaname", Elemento.Luz, 65, 27, 4.00f, 0.90f, typeof(PoderMadoka), "Lei dos Ciclos", "Flechas que também acertam um segundo inimigo (35% do dano). Uma vez por partida, depois de a base ser atingida 3 vezes, cura 3 e purifica todos os inimigos comuns no alcance."),
            new DadosPersonagem("Inuyasha", "Inuyasha", Elemento.Vento, 65, 28, 3.00f, 0.80f, typeof(PoderInuyasha), "Ferida do Vento", "A cada 4 ataques, golpe em todos no alcance. Contra Boss vira Bakuryuha: dano 2,5x."),
            new DadosPersonagem("Columbina", "Columbina", Elemento.Agua, 65, 25, 3.80f, 0.80f, typeof(PoderColumbina), "Canção da Lua", "A cada 10 ataques canta: todos no alcance ficam bem lentos por 3s. A cada 15 abates, cura 1 da base."),
            new DadosPersonagem("SailorMoon", "Sailor Moon", Elemento.Luz, 65, 26, 3.60f, 0.80f, typeof(PoderSailorMoon), "Moon Healing Escalation", "Purifica na hora inimigos comuns com menos de 20% de vida. A cada 5 purificados, ganha 10 de ouro."),
            new DadosPersonagem("SailorMercury", "Sailor Mercury", Elemento.Gelo, 65, 22, 3.60f, 0.70f, typeof(PoderSailorMercury), "Shine Aqua Illusion", "Cada ataque congela o alvo por 0,4s (o mesmo inimigo só pode ser congelado de novo depois de 3s)."),
            new DadosPersonagem("SailorVenus", "Sailor Venus", Elemento.Luz, 65, 22, 3.80f, 0.70f, typeof(PoderSailorVenus), "Love-Me Chain", "A corrente salta do alvo para o inimigo mais próximo, até 3 saltos, perdendo força a cada salto."),
            new DadosPersonagem("Lelouch", "Lelouch", Elemento.Escuridao, 65, 25, 3.80f, 0.80f, typeof(PoderLelouch), "Geass", "A cada 12 ataques dá uma ordem ao inimigo mais avançado: se for comum, morre; se for Boss ou criatura forte, fica parado por 3s."),
            new DadosPersonagem("Byakuya", "Byakuya Kuchiki", Elemento.Vento, 65, 26, 3.40f, 0.80f, typeof(PoderByakuya), "Senbonzakura Kageyoshi", "A cada 4 ataques, mil pétalas cortam todos no alcance três vezes seguidas."),
            new DadosPersonagem("Red", "Red", Elemento.Neutro, 65, 22, 3.60f, 0.70f, typeof(PoderRed), "Time Pokémon", "Reveza os pokémons a cada ataque: Pikachu (choque que paralisa), Charizard (queimadura) e Blastoise (jato que deixa lentos em volta)."),
            new DadosPersonagem("Luffy", "Monkey D. Luffy", Elemento.Neutro, 65, 25, 2.80f, 0.70f, typeof(PoderLuffy), "Gear 5", "Quando a base é atingida (e a cada 3 ondas) ativa o Gear 5 por 8s: dano dobrado e cada golpe deixa o inimigo de borracha, parado por 0,5s."),
            new DadosPersonagem("Izuku", "Izuku Midoriya", Elemento.Raio, 65, 29, 2.80f, 0.80f, typeof(PoderIzuku), "Detroit Smash 100%", "O One For All sobe 5% a cada ataque e dá metade disso de dano extra. Em 100%, Detroit Smash: dano 4x no alvo e 1x em volta, e volta para 20%."),
            new DadosPersonagem("LadyNagant", "Lady Nagant", Elemento.Neutro, 65, 35, 5.00f, 1.30f, typeof(PoderLadyNagant), "Bala Teleguiada", "Cada tiro faz curva e também acerta o inimigo com mais vida no alcance. A cada 8 tiros, disparo certeiro de dano 2x nele."),
            new DadosPersonagem("Itadori", "Yuji Itadori", Elemento.Neutro, 65, 21, 2.60f, 0.55f, typeof(PoderItadori), "Black Flash", "12% de chance por golpe de acertar um Black Flash (dano 2,5x). Depois de um, entra na zona por 5s e a chance sobe para 35%."),
            new DadosPersonagem("Shigaraki", "Tomura Shigaraki", Elemento.Terra, 65, 31, 3.20f, 0.90f, typeof(PoderShigaraki), "Decadência", "Inimigo atingido começa a se desfazer: quando morre, a decadência pula para o inimigo mais próximo (no máximo uma vez a cada 2s)."),
            new DadosPersonagem("Mahito", "Mahito", Elemento.Escuridao, 65, 25, 3.00f, 0.70f, typeof(PoderMahito), "Expansão de Domínio", "A cada 20 ataques, Autoencarnação da Perfeição: todos os inimigos comuns no alcance perdem 10% da vida máxima. A cada 4 abates, +1 de dano (até +10)."),
            new DadosPersonagem("LightYagami", "Light Yagami", Elemento.Escuridao, 65, 24, 4.20f, 0.80f, typeof(PoderLightYagami), "Death Note", "A cada 12 ataques escreve o nome do alvo no caderno: se for comum, ele morre 4 segundos depois, de ataque cardíaco."),
            new DadosPersonagem("Sesshomaru", "Sesshomaru", Elemento.Luz, 65, 26, 3.20f, 0.75f, typeof(PoderSesshomaru), "Bakusaiga", "A cada 6 ataques, golpe de dano 2,5x que destrói em volta: quem estiver perto do alvo leva dano também."),
            new DadosPersonagem("Kirishima", "Eijiro Kirishima", Elemento.Terra, 65, 27, 2.40f, 0.70f, typeof(PoderKirishima), "Red Riot Unbreakable", "Quando a base é atingida, endurece e devolve a vida perdida (recarga de 30s). Depois disso, +50% de dano por 5s."),
            new DadosPersonagem("AllMight", "All Might", Elemento.Vento, 65, 35, 3.00f, 1.00f, typeof(PoderAllMight), "United States of Smash", "Uma vez por onda, guarda o golpe para o inimigo com mais vida no alcance (Boss ou alguém resistente) e causa dano 8x."),
            new DadosPersonagem("Mizuki", "Mizuki", Elemento.Agua, 65, 26, 3.60f, 0.80f, typeof(PoderMizuki), "Veneno da Serpente Branca", "Cada ataque envenena o alvo (5 ticks de dano) e o deixa um pouco lento."),
            new DadosPersonagem("Tomoe", "Tomoe", Elemento.Fogo, 65, 27, 3.20f, 0.80f, typeof(PoderTomoe), "Fogo de Raposa", "Uma chama de raposa gira em volta: a cada ataque, atinge 1 inimigo aleatório e os deixam queimando."),
            new DadosPersonagem("Kurama", "Kurama", Elemento.Vento, 65, 24, 3.60f, 0.75f, typeof(PoderKurama), "Leque do Tengu", "A cada 5 ataques, uma ventania atinge todos no alcance e os prende no lugar por 1s."),
            new DadosPersonagem("Howl", "Howl", Elemento.Fogo, 65, 27, 3.60f, 0.85f, typeof(PoderHowl), "Calcifer", "Quanto mais inimigos no alcance, mais forte o fogo: +20% de dano por inimigo além do alvo (até +80%)."),
            new DadosPersonagem("Kanade", "Kanade Tachibana", Elemento.Luz, 65, 19, 2.60f, 0.50f, typeof(PoderKanade), "Delay", "Hand Sonic com Delay: meio segundo depois de cada golpe, uma imagem repete o ataque no mesmo alvo."),
            new DadosPersonagem("HuaCheng", "Hua Cheng", Elemento.Escuridao, 65, 22, 3.80f, 0.70f, typeof(PoderHuaCheng), "Borboletas Prateadas", "Cada abate solta 2 borboletas que atacam inimigos aleatórios no alcance (no máximo uma revoada por segundo)."),
            new DadosPersonagem("XieLian", "Xie Lian", Elemento.Luz, 65, 26, 3.40f, 0.80f, typeof(PoderXieLian), "Ruoye", "A cada 6 ataques, a faixa Ruoye amarra o alvo por 1s. A cada 12 abates, a bênção do príncipe cura 1 da base."),
            new DadosPersonagem("DivindadeDoVento", "Divindade do Vento", Elemento.Vento, 65, 24, 4.00f, 0.80f, typeof(PoderDivindadeDoVento), "Leque do Vento", "A cada 8 ataques, um vendaval deixa todos no alcance lentos e 5 rajadas acertam inimigos aleatórios."),
            new DadosPersonagem("Naraku", "Naraku", Elemento.Escuridao, 65, 27, 3.20f, 0.80f, typeof(PoderNaraku), "Miasma", "Cada ataque espalha miasma em todos no alcance (dano pequeno). Absorve os primeiros 10 abates: +1 de dano cada."),
            new DadosPersonagem("Kuga", "Kuga", Elemento.Neutro, 65, 21, 3.00f, 0.60f, typeof(PoderKuga), "Ataque em Sequência", "Cada golpe seguido no mesmo alvo soma +20% de dano (até +60%). Trocar de alvo zera a sequência."),
            new DadosPersonagem("Jotaro", "Jotaro Kujo", Elemento.Neutro, 65, 22, 2.80f, 0.60f, typeof(PoderJotaro), "Star Platinum: The World", "A cada 10 ataques para o tempo: todos no alcance ficam parados por 1,5s enquanto o Star Platinum dá 10 socos seguidos."),
            new DadosPersonagem("Scp173", "SCP-173", Elemento.Terra, 65, 34, 2.60f, 0.90f, typeof(PoderScp173), "Piscar", "A cada 12 ataques, quando ninguém está olhando, quebra o pescoço do inimigo comum mais avançado."),
            new DadosPersonagem("Mahoraga", "Mahoraga", Elemento.Neutro, 65, 28, 3.00f, 0.80f, typeof(PoderMahoraga), "Adaptação", "Se adapta a cada tipo de inimigo: +5% de dano contra aquele tipo a cada golpe, até +60%."),
            new DadosPersonagem("Helldiver", "Helldiver", Elemento.Fogo, 65, 27, 4.20f, 0.90f, typeof(PoderHelldiver), "Estratagemas", "A cada 8 ataques chama um estratagema, em rodízio: Orbital 380mm (dano 3x em todos), Napalm (queima todos) e Reabastecimento (+15 de ouro)."),
            new DadosPersonagem("Qifrey", "Qifrey", Elemento.Luz, 65, 25, 3.80f, 0.80f, typeof(PoderQifrey), "Magia de Desenho", "A cada 4 ataques desenha um glifo aleatório: gelo (para todos por 1s), fogo (dano em todos) ou vento (deixa todos lentos)."),
            new DadosPersonagem("RoyMustang", "Roy Mustang", Elemento.Fogo, 65, 29, 3.60f, 0.90f, typeof(PoderRoyMustang), "Alquimia das Chamas", "Cada estalo explode em volta do alvo. Inútil na chuva: contra inimigos de Água a explosão quase não faz efeito."),
            new DadosPersonagem("KingBradley", "King Bradley", Elemento.Neutro, 65, 19, 2.60f, 0.50f, typeof(PoderKingBradley), "Olho Supremo", "Vê tudo: cada ataque também acerta o inimigo com menos vida no alcance (50% do dano). A cada 6 ataques, 4 cortes seguidos no alvo."),
            new DadosPersonagem("Scp096", "SCP-096", Elemento.Escuridao, 65, 28, 3.00f, 0.80f, typeof(PoderScp096), "Rosto Visto", "O primeiro inimigo que entra no alcance viu o rosto dele: todo ataque também acerta esse inimigo com +150% de dano até ele morrer, onde quer que esteja."),
            new DadosPersonagem("Chara", "Chara", Elemento.Escuridao, 65, 26, 3.40f, 0.80f, typeof(PoderChara), "Determinação", "A cada 30 ataques, teleporta atrás do inimigo comum com mais vida no alcance e causa 999999 de dano (não funciona em Boss nem criatura forte)."),
            new DadosPersonagem("Lain", "Lain", Elemento.Raio, 65, 24, 4.00f, 0.80f, typeof(PoderLain), "Erase", "Uma vez por partida, quando houver 5 ou mais inimigos no alcance, apaga todos os inimigos comuns de uma vez (Boss e criaturas fortes resistem)."),
            new DadosPersonagem("Ranpo", "Ranpo Edogawa", Elemento.Luz, 65, 4, 3.60f, 0.90f, typeof(PoderRanpo), "Super Dedução", "Detetive: no início de cada onda revela quantos inimigos vêm. Quase não causa dano, mas cada inimigo que ele examina fica exposto e leva +40% de dano de TODAS as torres (com mais de um Ranpo, o bônus não soma)."),
            new DadosPersonagem("Minato", "Minato Namikaze", Elemento.Raio, 65, 18, 3.40f, 0.55f, typeof(PoderMinato), "Hiraishin", "Cada ataque crava uma kunai no alvo. A cada 6 ataques, teleporta entre todas as kunais e golpeia cada inimigo marcado."),
            new DadosPersonagem("Ubel", "Übel", Elemento.Vento, 65, 29, 2.80f, 0.80f, typeof(PoderUbel), "Corte Imaginário", "Corta o que acredita que pode cortar: dano dobrado em inimigos comuns, nenhum dano extra em Boss e criaturas fortes."),
            new DadosPersonagem("Chrollo", "Chrollo Lucilfer", Elemento.Escuridao, 65, 24, 3.60f, 0.75f, typeof(PoderChrollo), "Indoor Fish", "A cada 3 ataques solta um peixe de nen (até 3 ao mesmo tempo) que nada pela arena por 4s mordendo inimigos aleatórios."),
        };

        static GeradorDePrefabsEditor()
        {
            EditorApplication.delayCall += GarantirPrefabsSeAusentes;
        }

        private static void GarantirPrefabsSeAusentes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (!File.Exists(CaminhoInimigo) || !File.Exists(CaminhoTorre) ||
                !File.Exists(CaminhoProjetil) || !File.Exists(CaminhoCorteEspada) || !File.Exists(CaminhoCloud) || FaltaAlgumPersonagemExtra())
            {
                GerarPrefabs(sobrescreverExistentes: false);
            }
        }

        [MenuItem("Tower Defense/Gerar ou Recriar Prefabs Padrão")]
        public static void RecriarPrefabsMenu()
        {
            bool confirmar = EditorUtility.DisplayDialog(
                "Recriar Prefabs Padrão",
                "Isso criará/recriará os prefabs padrão em Assets/Resources/Prefabs/ (InimigoBasico, TorreBasica, CloudStrife, ProjetilBasico e CorteEspadaRaio). Deseja continuar?",
                "Sim, recriar",
                "Cancelar");

            if (confirmar)
            {
                GerarPrefabs(sobrescreverExistentes: true);
                EditorUtility.DisplayDialog("Tower Defense", "Prefabs criados em Assets/Resources/Prefabs/.", "OK");
            }
        }

        public static void GerarPrefabs(bool sobrescreverExistentes)
        {
            GarantirPastas();
            ConfigurarImportacaoSpriteCloud();

            Projetil prefabProjetil = CriarOuCarregarProjetil(sobrescreverExistentes);
            Projetil prefabCorteEspada = CriarOuCarregarCorteEspada(sobrescreverExistentes);
            CriarOuCarregarInimigo(sobrescreverExistentes);
            CriarOuCarregarTorre(sobrescreverExistentes, prefabProjetil);
            CriarOuCarregarCloudStrife(sobrescreverExistentes, prefabCorteEspada);
            foreach (var dados in PersonagensExtras)
                CriarOuCarregarPersonagemExtra(sobrescreverExistentes, dados);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void GarantirPastas()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(PastaPrefabs))
                AssetDatabase.CreateFolder("Assets/Resources", "Prefabs");
        }

        private static void ConfigurarImportacaoSpriteCloud()
        {
            ConfigurarImportacaoSprite(CaminhoSpriteCloud, 380f);
        }

        private static void ConfigurarImportacaoSprite(string caminho, float pixelsPorUnidade)
        {
            if (!File.Exists(caminho))
                return;

            AssetDatabase.ImportAsset(caminho, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(caminho) as TextureImporter;
            if (importer == null)
                return;

            bool alterado = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                alterado = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                alterado = true;
            }
            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                alterado = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                alterado = true;
            }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPorUnidade))
            {
                importer.spritePixelsPerUnit = pixelsPorUnidade;
                alterado = true;
            }

            if (alterado)
                importer.SaveAndReimport();
        }

        private static Projetil CriarOuCarregarProjetil(bool sobrescrever)
        {
            if (!sobrescrever && File.Exists(CaminhoProjetil))
                return AssetDatabase.LoadAssetAtPath<Projetil>(CaminhoProjetil);

            var temp = new GameObject("ProjetilBasico");
            temp.AddComponent<Projetil>();

            var salvo = PrefabUtility.SaveAsPrefabAsset(temp, CaminhoProjetil);
            Object.DestroyImmediate(temp);
            return salvo != null ? salvo.GetComponent<Projetil>() : null;
        }

        private static Projetil CriarOuCarregarCorteEspada(bool sobrescrever)
        {
            if (!sobrescrever && File.Exists(CaminhoCorteEspada))
                return AssetDatabase.LoadAssetAtPath<Projetil>(CaminhoCorteEspada);

            var temp = new GameObject("CorteEspadaRaio");
            var proj = temp.AddComponent<Projetil>();

            var so = new SerializedObject(proj);
            so.FindProperty("corVisual").colorValue = new Color(0.55f, 0.94f, 1.0f, 1f);
            so.FindProperty("estiloCorteEspada").boolValue = true;
            so.FindProperty("escalaInicial").floatValue = 0.72f;
            so.FindProperty("escalaFinal").floatValue = 1.28f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var salvo = PrefabUtility.SaveAsPrefabAsset(temp, CaminhoCorteEspada);
            Object.DestroyImmediate(temp);
            return salvo != null ? salvo.GetComponent<Projetil>() : null;
        }

        private static Inimigo CriarOuCarregarInimigo(bool sobrescrever)
        {
            if (!sobrescrever && File.Exists(CaminhoInimigo))
                return AssetDatabase.LoadAssetAtPath<Inimigo>(CaminhoInimigo);

            var temp = new GameObject("InimigoBasico");
            temp.AddComponent<Inimigo>();

            var salvo = PrefabUtility.SaveAsPrefabAsset(temp, CaminhoInimigo);
            Object.DestroyImmediate(temp);
            return salvo != null ? salvo.GetComponent<Inimigo>() : null;
        }

        private static Torre CriarOuCarregarTorre(bool sobrescrever, Projetil prefabProjetil)
        {
            if (!sobrescrever && File.Exists(CaminhoTorre))
                return AssetDatabase.LoadAssetAtPath<Torre>(CaminhoTorre);

            var temp = new GameObject("TorreBasica");
            var torre = temp.AddComponent<Torre>();

            if (prefabProjetil != null)
            {
                var so = new SerializedObject(torre);
                so.FindProperty("prefabProjetil").objectReferenceValue = prefabProjetil;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var salvo = PrefabUtility.SaveAsPrefabAsset(temp, CaminhoTorre);
            Object.DestroyImmediate(temp);
            return salvo != null ? salvo.GetComponent<Torre>() : null;
        }

        private static Torre CriarOuCarregarCloudStrife(bool sobrescrever, Projetil prefabCorteEspada)
        {
            if (!sobrescrever && File.Exists(CaminhoCloud))
                return AssetDatabase.LoadAssetAtPath<Torre>(CaminhoCloud);

            var temp = new GameObject("CloudStrife");
            var torre = temp.AddComponent<Torre>();
            var anim = temp.AddComponent<AnimacaoIdlePersonagem>();

            var soAnim = new SerializedObject(anim);
            soAnim.FindProperty("animarIdle").boolValue = false;
            soAnim.ApplyModifiedPropertiesWithoutUndo();

            var spriteCloud = AssetDatabase.LoadAssetAtPath<Sprite>(CaminhoSpriteCloud);
            var sr = temp.GetComponent<SpriteRenderer>();
            if (sr != null && spriteCloud != null)
            {
                sr.sprite = spriteCloud;
                sr.color = Color.white;
            }

            var so = new SerializedObject(torre);
            so.FindProperty("nomePersonagem").stringValue = "Cloud Strife";
            so.FindProperty("elemento").enumValueIndex = (int)Elemento.Raio;
            so.FindProperty("custoOuro").intValue = 60;
            so.FindProperty("corBase").colorValue = Color.white;
            so.FindProperty("corAtirando").colorValue = new Color(1.0f, 0.96f, 0.72f, 1f);
            so.FindProperty("alcance").floatValue = 3.6f;
            so.FindProperty("intervaloDisparo").floatValue = 0.75f;
            so.FindProperty("danoPorTiro").intValue = 25;
            if (prefabCorteEspada != null)
                so.FindProperty("prefabProjetil").objectReferenceValue = prefabCorteEspada;
            so.ApplyModifiedPropertiesWithoutUndo();

            var salvo = PrefabUtility.SaveAsPrefabAsset(temp, CaminhoCloud);
            Object.DestroyImmediate(temp);
            return salvo != null ? salvo.GetComponent<Torre>() : null;
        }
        private static bool FaltaAlgumPersonagemExtra()
        {
            foreach (var dados in PersonagensExtras)
                if (!File.Exists($"{PastaPrefabs}/{dados.Arquivo}.prefab"))
                    return true;
            return false;
        }

        /// <summary>
        /// Cria o prefab de um personagem: torre com atributos, projétil na cor do elemento e o componente de poder.
        /// </summary>
        private static Torre CriarOuCarregarPersonagemExtra(bool sobrescrever, DadosPersonagem dados)
        {
            string caminhoPrefab = $"{PastaPrefabs}/{dados.Arquivo}.prefab";
            string caminhoProjetil = $"{PastaPrefabs}/Projetil{dados.Arquivo}.prefab";

            if (!sobrescrever && File.Exists(caminhoPrefab))
                return AssetDatabase.LoadAssetAtPath<Torre>(caminhoPrefab);

            Color corElemento = dados.Elemento.ObterCor();

            // Projétil colorido pelo elemento
            var tempProj = new GameObject($"Projetil{dados.Arquivo}");
            var proj = tempProj.AddComponent<Projetil>();
            var soProj = new SerializedObject(proj);
            soProj.FindProperty("corVisual").colorValue = corElemento;
            soProj.ApplyModifiedPropertiesWithoutUndo();
            var projSalvo = PrefabUtility.SaveAsPrefabAsset(tempProj, caminhoProjetil);
            Object.DestroyImmediate(tempProj);

            var temp = new GameObject(dados.Arquivo);
            var torre = temp.AddComponent<Torre>();

            // Sprite opcional: se existir Assets/Sprites/Personagens/<Arquivo>.png, usa ele.
            // Sem sprite, a torre vira um quadrado na cor do elemento.
            string caminhoSprite = $"{PastaSprites}/{dados.Arquivo}.png";
            Sprite sprite = null;
            if (File.Exists(caminhoSprite))
            {
                ConfigurarImportacaoSprite(caminhoSprite, PixelsPorUnidadeSprites);
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(caminhoSprite);
            }
            if (sprite != null)
            {
                temp.GetComponent<SpriteRenderer>().sprite = sprite;
                temp.AddComponent<AnimacaoIdlePersonagem>();
            }

            var so = new SerializedObject(torre);
            so.FindProperty("nomePersonagem").stringValue = dados.Nome;
            so.FindProperty("elemento").enumValueIndex = (int)dados.Elemento;
            so.FindProperty("custoOuro").intValue = dados.Custo;
            so.FindProperty("corBase").colorValue = sprite != null ? Color.white : corElemento;
            so.FindProperty("corAtirando").colorValue = sprite != null
                ? Color.Lerp(Color.white, corElemento, 0.5f)
                : Color.Lerp(corElemento, Color.white, 0.5f);
            so.FindProperty("alcance").floatValue = dados.Alcance;
            so.FindProperty("intervaloDisparo").floatValue = dados.Intervalo;
            so.FindProperty("danoPorTiro").intValue = dados.Dano;
            if (projSalvo != null)
                so.FindProperty("prefabProjetil").objectReferenceValue = projSalvo.GetComponent<Projetil>();
            so.ApplyModifiedPropertiesWithoutUndo();

            if (dados.Poder != null)
            {
                var poder = temp.AddComponent(dados.Poder);
                var soPoder = new SerializedObject(poder);
                soPoder.FindProperty("nomePoder").stringValue = dados.NomePoder;
                soPoder.FindProperty("descricao").stringValue = dados.DescricaoPoder;
                soPoder.ApplyModifiedPropertiesWithoutUndo();
            }

            var salvo = PrefabUtility.SaveAsPrefabAsset(temp, caminhoPrefab);
            Object.DestroyImmediate(temp);
            return salvo != null ? salvo.GetComponent<Torre>() : null;
        }
    }
}
#endif
