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
    /// InimigoBasico, ProjetilBasico, CorteEspadaRaio, CloudStrife e os personagens das listas do grupo, cada um com seu poder.
    /// Preserva quaisquer edições feitas pelo usuário nos prefabs existentes.
    /// </summary>
    [InitializeOnLoad]
    public static class GeradorDePrefabsEditor
    {
        private const string PastaPrefabs = "Assets/Resources/Prefabs";
        private const string CaminhoInimigo = PastaPrefabs + "/InimigoBasico.prefab";
        private const string CaminhoProjetil = PastaPrefabs + "/ProjetilBasico.prefab";
        private const string CaminhoCorteEspada = PastaPrefabs + "/CorteEspadaRaio.prefab";
        private const string CaminhoCloud = PastaPrefabs + "/CloudStrife.prefab";
        private const string CaminhoSpriteCloud = "Assets/Sprites/Personagens/CloudStrife.png";
        private const string CaminhoSpritePortal = "Assets/Resources/Sprites/PortalSpawnSheet.png";
        private const string PastaSprites = "Assets/Sprites/Personagens";
        // Tamanho dos sprites no jogo: número maior = personagem menor.
        private const float PixelsPorUnidadeSprites = 380f;

        // Personagens das listas do grupo: cada um com um poder (Assets/Scripts/Combate/Poderes).
        // Sprite opcional em Assets/Sprites/Personagens/<Arquivo>.png; sem ele, quadrado na cor do elemento.
        private struct DadosPersonagem
        {
            public string Arquivo, Nome, Serie, NomePoder, DescricaoPoder;
            public Elemento Elemento, ElementoSecundario;
            public bool TemElementoSecundario;
            public int Custo, Dano, Limite, NivelPoder1, NivelPoder2;
            public float Alcance, Intervalo; public bool UsaCorte; public System.Type Poder;
            public DadosPersonagem(string arquivo, string nome, string serie, Elemento elemento, int custo, int dano,
                float alcance, float intervalo, int limite, bool usaCorte, int nivelPoder1, int nivelPoder2,
                System.Type poder, string nomePoder, string descricaoPoder,
                bool temElementoSecundario = false, Elemento elementoSecundario = Elemento.Neutro)
            {
                Arquivo = arquivo; Nome = nome; Serie = serie; Elemento = elemento;
                TemElementoSecundario = temElementoSecundario; ElementoSecundario = elementoSecundario;
                Custo = custo; Dano = dano;
                Alcance = alcance; Intervalo = intervalo; Limite = limite; UsaCorte = usaCorte;
                NivelPoder1 = nivelPoder1; NivelPoder2 = nivelPoder2;
                Poder = poder; NomePoder = nomePoder; DescricaoPoder = descricaoPoder;
            }
        }

        private static readonly DadosPersonagem[] PersonagensExtras =
        {
            new DadosPersonagem("Scaramouche", "Scaramouche", "Genshin Impact", Elemento.Vento, 70, 22, 3.40f, 0.70f, 2, true, 2, 0, typeof(PoderScaramouche), "Kyougen: Cinco Cerimônias", "A cada 4 ataques, 5 rajadas de vento caem em inimigos aleatórios do alcance e os deixam lentos."),
            new DadosPersonagem("RaidenMGR", "Raiden", "Metal Gear", Elemento.Raio, 75, 24, 2.80f, 0.50f, 2, true, 1, 3, typeof(PoderRaidenMGR), "Zandatsu", "[Upg 1] Executa alvo comum com <30% de vida. [Upg 3] Após executar, os 3 ataques seguintes causam dano dobrado."),
            new DadosPersonagem("Artoria", "Artoria Pendragon", "Fate", Elemento.Luz, 90, 32, 3.60f, 0.95f, 1, true, 1, 3, typeof(PoderArtoria), "Excalibur & Avalon", "[Upg 1] Excalibur: 1º ataque da onda causa 3x em todos no alcance. [Upg 3] Avalon: uma vez por partida, ao levar dano na base, cura 2."),
            new DadosPersonagem("Shirou", "Shirou Emiya", "Fate", Elemento.Neutro, 70, 20, 3.40f, 0.70f, 2, true, 2, 0, typeof(PoderShirou), "Unlimited Blade Works", "Cada ataque guarda uma espada; com 10 guardadas, todas caem de uma vez em inimigos aleatórios."),
            new DadosPersonagem("Katakuri", "Charlotte Katakuri", "One Piece", Elemento.Terra, 80, 30, 3.00f, 0.85f, 2, false, 2, 0, typeof(PoderKatakuri), "Observação do Futuro", "Prevê quem vai chegar primeiro: a cada 6 ataques, prende no mochi o inimigo mais avançado por 2s e causa dano dobrado."),
            new DadosPersonagem("JohnnyJoestar", "Johnny Joestar", "JoJo's Bizarre Adventure", Elemento.Neutro, 85, 28, 4.00f, 1.00f, 2, false, 1, 3, typeof(PoderJohnnyJoestar), "Tusk", "[Upg 1] Evolui do Act 1 ao Act 3 (+25% dano por Act a cada 10 abates). [Upg 3] Libera Act 4: rotação infinita deixa o alvo lento."),
            new DadosPersonagem("Kirito", "Kirito", "Sword Art Online", Elemento.Escuridao, 70, 22, 3.00f, 0.45f, 2, true, 3, 0, typeof(PoderKirito), "Starburst Stream", "A cada 8 ataques, combo de 16 golpes com as duas espadas; se o alvo cair, passa para o próximo."),
            new DadosPersonagem("Sojourn", "Sojourn", "Overwatch", Elemento.Raio, 75, 35, 4.40f, 1.10f, 2, false, 3, 0, typeof(PoderSojourn), "Railgun", "Carrega 10% por ataque e 30% por abate; em 100%, disparo perfurante de dano 3x em todos no alcance."),
            new DadosPersonagem("Caveira", "Caveira", "Rainbow Six", Elemento.Terra, 55, 28, 2.80f, 0.80f, 3, false, 1, 3, typeof(PoderCaveira), "Interrogatório", "[Upg 1] Passos Silenciosos: 1º ataque em cada inimigo causa 2x dano. [Upg 3] A cada 3 abates: ouro triplo e próximo inimigo nasce lento."),
            new DadosPersonagem("Poseidon", "Poseidon", "Record of Ragnarok", Elemento.Agua, 80, 30, 3.60f, 0.90f, 2, false, 1, 3, typeof(PoderPoseidon), "Senhor dos Mares & Maremoto", "[Upg 1] +1 de dano a cada onda vencida. [Upg 3] Maremoto: a cada 5 ataques, onda lenta em todos no alcance."),
            new DadosPersonagem("Musashi", "Miyamoto Musashi", "Vagabond", Elemento.Vento, 70, 26, 2.80f, 0.50f, 2, true, 1, 3, typeof(PoderMusashi), "Niten Ichi-ryu", "[Upg 1] Duas espadas: todo ataque golpeia uma segunda vez. [Upg 3] Livro dos Cinco Anéis: +2 de dano a cada onda sobrevivida."),
            new DadosPersonagem("SemRosto", "Sem Rosto", "Studio Ghibli", Elemento.Neutro, 40, 15, 3.20f, 0.70f, 3, false, 1, 3, typeof(PoderSemRosto), "Devorar", "[Upg 1] Cada abate soma +1 de dano (até +30). [Upg 3] A cada 5 abates, cospe +5 de ouro."),
            new DadosPersonagem("AngelDevil", "Angel Devil", "Chainsaw Man", Elemento.Luz, 75, 32, 3.80f, 0.95f, 2, false, 1, 3, typeof(PoderAngelDevil), "Toque da Vida", "[Upg 1] A cada 10 ataques deixa o alvo lento. [Upg 3] Rouba anos por abate; a cada 60 anos cura 1 da base."),
            new DadosPersonagem("MegaCharizardX", "Mega Charizard X", "Pokémon", Elemento.Fogo, 90, 45, 3.40f, 1.10f, 2, false, 3, 0, typeof(PoderMegaCharizardX), "Chama Azul", "Cada ataque queima o alvo por 2s. Se ele morrer queimando, explode e atinge quem estiver perto."),
            new DadosPersonagem("Alucard", "Alucard", "Hellsing", Elemento.Escuridao, 85, 40, 3.60f, 0.85f, 1, false, 1, 3, typeof(PoderAlucard), "Restrição Nível Zero", "[Upg 1] Quando a base é atingida, 8s de dano dobrado. [Upg 3] Cada abate durante o selo dá +1 de dano permanente."),
            new DadosPersonagem("Kratos", "Kratos", "God of War", Elemento.Fogo, 85, 38, 2.80f, 0.85f, 1, true, 3, 0, typeof(PoderKratos), "Fúria de Esparta", "A fúria enche 10% por ataque e 25% quando a base é atingida. Cheia: 6s de modo berserker, dano 2,5x e as Lâminas do Caos acertam quem está em volta do alvo."),
            new DadosPersonagem("Vergil", "Vergil", "Devil May Cry", Elemento.Escuridao, 85, 30, 3.20f, 0.60f, 1, true, 3, 0, typeof(PoderVergil), "Judgment Cut End", "A cada 12 ataques, para por meio segundo e corta todos no alcance (dano 2x). Depois de cada uso fica mais forte: +2 de dano."),
            new DadosPersonagem("Zoro", "Roronoa Zoro", "One Piece", Elemento.Vento, 75, 28, 2.80f, 0.60f, 2, true, 1, 3, typeof(PoderZoro), "Santoryu & Asura", "[Upg 1] Santoryu: cada ataque corta mais 2 inimigos. [Upg 3] Asura: a cada 15 ataques, três cortes em todos no alcance."),
            new DadosPersonagem("Guts", "Guts", "Berserk", Elemento.Escuridao, 85, 42, 2.60f, 1.00f, 1, true, 3, 0, typeof(PoderGuts), "Armadura Berserker", "Quando a base é atingida (e a cada 5 ondas, no Eclipse) veste a armadura por 8s: dano dobrado e a Dragon Slayer acerta todos perto do alvo."),
            new DadosPersonagem("Frieren", "Frieren", "Frieren", Elemento.Luz, 80, 30, 4.40f, 1.00f, 1, false, 1, 3, typeof(PoderFrieren), "Zoltraak & Mana Escondida", "[Upg 1] A cada 3 ataques dispara Zoltraak extra (3x contra Boss). [Upg 3] Mana Escondida: 1º ataque de cada onda causa 4x dano."),
            new DadosPersonagem("Gilgamesh", "Gilgamesh", "Fate", Elemento.Luz, 95, 26, 4.00f, 0.80f, 1, false, 1, 3, typeof(PoderGilgamesh), "Gate of Babylon & Enuma Elish", "[Upg 1] Gate of Babylon: dispara 3 tesouros extras por ataque. [Upg 3] Enuma Elish: a cada 25 ataques, 5x dano em todos no alcance."),
            new DadosPersonagem("JinWoo", "Sung Jin-Woo", "Solo Leveling", Elemento.Escuridao, 80, 26, 3.20f, 0.70f, 1, true, 3, 0, typeof(PoderJinWoo), "Arise", "Cada abate levanta um soldado das sombras (até 10). A cada ataque, cada soldado golpeia um inimigo aleatório."),
            new DadosPersonagem("RockLee", "Rock Lee", "Naruto", Elemento.Terra, 60, 24, 2.40f, 0.45f, 2, false, 1, 3, typeof(PoderRockLee), "Oito Portões", "[Upg 1] Abre portões 1–7 a cada 8 abates (+10% dano cada). [Upg 3] Libera 8º Portão da Morte: dano 3x por 10s."),
            new DadosPersonagem("Madoka", "Madoka Kaname", "Madoka Magica", Elemento.Luz, 75, 24, 4.00f, 0.90f, 1, false, 1, 3, typeof(PoderMadoka), "Lei dos Ciclos", "[Upg 1] Flechas acertam um segundo inimigo. [Upg 3] Após a base sofrer 3 golpes (1x/partida), cura 3 e purifica comuns no alcance."),
            new DadosPersonagem("Inuyasha", "Inuyasha", "Inuyasha", Elemento.Vento, 75, 30, 3.00f, 0.80f, 2, true, 2, 0, typeof(PoderInuyasha), "Ferida do Vento", "A cada 5 ataques, golpe em todos no alcance. Contra Boss vira Bakuryuha: dano 2,5x."),
            new DadosPersonagem("Columbina", "Columbina", "Genshin Impact", Elemento.Agua, 80, 22, 3.80f, 0.80f, 2, false, 1, 3, typeof(PoderColumbina), "Canção da Lua", "[Upg 1] A cada 10 ataques deixa todos no alcance lentos por 3s. [Upg 3] A cada 15 abates, cura 1 da base."),
            new DadosPersonagem("SailorMoon", "Sailor Moon", "Sailor Moon", Elemento.Luz, 75, 24, 3.60f, 0.80f, 2, false, 1, 3, typeof(PoderSailorMoon), "Moon Healing Escalation", "[Upg 1] Purifica inimigos comuns com <30% de vida. [Upg 3] A cada 5 purificados, ganha +10 de ouro."),
            new DadosPersonagem("SailorMercury", "Sailor Mercury", "Sailor Moon", Elemento.Gelo, 65, 18, 3.60f, 0.70f, 3, false, 2, 0, typeof(PoderSailorMercury), "Shine Aqua Illusion", "Cada ataque congela o alvo por 0,4s (o mesmo inimigo só pode ser congelado de novo depois de 3s)."),
            new DadosPersonagem("SailorVenus", "Sailor Venus", "Sailor Moon", Elemento.Luz, 65, 20, 3.80f, 0.70f, 3, false, 2, 0, typeof(PoderSailorVenus), "Love-Me Chain", "A corrente salta do alvo para o inimigo mais próximo, até 3 saltos, perdendo força a cada salto."),
            new DadosPersonagem("Lelouch", "Lelouch", "Code Geass", Elemento.Escuridao, 80, 18, 3.80f, 0.80f, 1, false, 3, 0, typeof(PoderLelouch), "Geass", "A cada 12 ataques dá uma ordem ao inimigo mais avançado: se for comum, morre; se for Boss ou criatura forte, fica parado por 3s."),
            new DadosPersonagem("Byakuya", "Byakuya Kuchiki", "Bleach", Elemento.Vento, 80, 26, 3.40f, 0.80f, 1, true, 3, 0, typeof(PoderByakuya), "Senbonzakura Kageyoshi", "A cada 4 ataques, mil pétalas cortam todos no alcance três vezes seguidas."),
            new DadosPersonagem("Red", "Red", "Pokémon", Elemento.Neutro, 70, 20, 3.60f, 0.70f, 2, false, 2, 0, typeof(PoderRed), "Time Pokémon", "Reveza os pokémons a cada ataque: Pikachu (choque que paralisa), Charizard (queimadura) e Blastoise (jato que deixa lentos em volta)."),
            new DadosPersonagem("Luffy", "Monkey D. Luffy", "One Piece", Elemento.Neutro, 80, 32, 2.80f, 0.70f, 1, false, 3, 0, typeof(PoderLuffy), "Gear 5", "Quando a base é atingida (e a cada 3 ondas) ativa o Gear 5 por 8s: dano dobrado e cada golpe deixa o inimigo de borracha, parado por 0,5s."),
            new DadosPersonagem("Izuku", "Izuku Midoriya", "My Hero Academia", Elemento.Raio, 75, 28, 2.80f, 0.80f, 2, false, 3, 0, typeof(PoderIzuku), "Detroit Smash 100%", "O One For All sobe 5% a cada ataque e dá esse tanto de dano extra. Em 100%, Detroit Smash: dano 5x no alvo e 1,5x em volta, e volta para 20%."),
            new DadosPersonagem("LadyNagant", "Lady Nagant", "My Hero Academia", Elemento.Neutro, 70, 40, 5.00f, 1.30f, 3, false, 1, 3, typeof(PoderLadyNagant), "Bala Teleguiada", "[Upg 1] Cada tiro também acerta o inimigo com mais vida. [Upg 3] A cada 8 tiros, disparo certeiro de 2x nele."),
            new DadosPersonagem("Itadori", "Yuji Itadori", "Jujutsu Kaisen", Elemento.Neutro, 65, 26, 2.60f, 0.55f, 3, false, 2, 0, typeof(PoderItadori), "Black Flash", "12% de chance por golpe de acertar um Black Flash (dano 2,5x). Depois de um, entra na zona por 5s e a chance sobe para 35%."),
            new DadosPersonagem("Shigaraki", "Tomura Shigaraki", "My Hero Academia", Elemento.Terra, 85, 24, 3.20f, 0.90f, 2, false, 3, 0, typeof(PoderShigaraki), "Decadência", "Inimigo atingido começa a se desfazer: quando morre, a decadência pula para o inimigo mais próximo, em cadeia."),
            new DadosPersonagem("Mahito", "Mahito", "Jujutsu Kaisen", Elemento.Escuridao, 75, 22, 3.00f, 0.70f, 2, false, 1, 3, typeof(PoderMahito), "Expansão de Domínio", "[Upg 1] A cada 4 abates ganha +1 de dano. [Upg 3] A cada 20 ataques, comuns no alcance perdem 15% da vida máxima."),
            new DadosPersonagem("LightYagami", "Light Yagami", "Death Note", Elemento.Escuridao, 80, 16, 4.20f, 0.80f, 1, false, 3, 0, typeof(PoderLightYagami), "Death Note", "A cada 10 ataques escreve o nome do alvo no caderno: se for comum, ele morre 4 segundos depois, de ataque cardíaco."),
            new DadosPersonagem("Sesshomaru", "Sesshomaru", "Inuyasha", Elemento.Luz, 85, 32, 3.20f, 0.75f, 2, true, 3, 0, typeof(PoderSesshomaru), "Bakusaiga", "A cada 6 ataques, golpe de dano 3x que destrói em volta: quem estiver perto do alvo leva dano também."),
            new DadosPersonagem("Kirishima", "Eijiro Kirishima", "My Hero Academia", Elemento.Terra, 60, 24, 2.40f, 0.70f, 1, false, 1, 3, typeof(PoderKirishima), "Red Riot Unbreakable", "[Upg 1] Quando a base é atingida, +50% de dano por 5s (recarga 30s). [Upg 3] Também devolve a vida perdida pela base."),
            new DadosPersonagem("AllMight", "All Might", "My Hero Academia", Elemento.Vento, 95, 40, 3.00f, 1.00f, 1, false, 3, 0, typeof(PoderAllMight), "United States of Smash", "Uma vez por onda, guarda o golpe para o inimigo com mais vida no alcance (Boss ou alguém resistente) e causa dano 8x."),
            new DadosPersonagem("Mizuki", "Mizuki", "Kamisama Kiss", Elemento.Agua, 65, 18, 3.60f, 0.80f, 3, false, 2, 0, typeof(PoderMizuki), "Veneno da Serpente Branca", "Cada ataque envenena o alvo (5 ticks de dano) e o deixa um pouco lento."),
            new DadosPersonagem("Tomoe", "Tomoe", "Kamisama Kiss", Elemento.Fogo, 75, 26, 3.20f, 0.80f, 2, false, 2, 0, typeof(PoderTomoe), "Fogo de Raposa", "Duas chamas de raposa giram em volta: a cada ataque, atingem 2 inimigos aleatórios e os deixam queimando."),
            new DadosPersonagem("Kurama", "Kurama", "Kamisama Kiss", Elemento.Vento, 70, 22, 3.60f, 0.75f, 2, false, 2, 0, typeof(PoderKurama), "Leque do Tengu", "A cada 5 ataques, uma ventania atinge todos no alcance e os prende no lugar por 1s."),
            new DadosPersonagem("Howl", "Howl", "Studio Ghibli", Elemento.Fogo, 80, 26, 3.60f, 0.85f, 2, false, 2, 0, typeof(PoderHowl), "Calcifer", "Quanto mais inimigos no alcance, mais forte o fogo: +15% de dano por inimigo além do alvo."),
            new DadosPersonagem("Kanade", "Kanade Tachibana", "Angel Beats!", Elemento.Luz, 65, 22, 2.60f, 0.50f, 3, true, 2, 0, typeof(PoderKanade), "Delay", "Hand Sonic com Delay: meio segundo depois de cada golpe, uma imagem repete o ataque no mesmo alvo."),
            new DadosPersonagem("HuaCheng", "Hua Cheng", "Heaven Official's Blessing", Elemento.Escuridao, 85, 24, 3.80f, 0.70f, 1, false, 3, 0, typeof(PoderHuaCheng), "Borboletas Prateadas", "Cada abate solta 3 borboletas que atacam inimigos aleatórios no alcance (e podem abater outros, soltando mais borboletas)."),
            new DadosPersonagem("XieLian", "Xie Lian", "Heaven Official's Blessing", Elemento.Luz, 70, 18, 3.40f, 0.80f, 2, false, 1, 3, typeof(PoderXieLian), "Ruoye", "[Upg 1] A cada 6 ataques, a faixa Ruoye amarra o alvo por 1s. [Upg 3] A cada 12 abates, cura 1 da base."),
            new DadosPersonagem("Naraku", "Naraku", "Inuyasha", Elemento.Escuridao, 80, 22, 3.20f, 0.80f, 2, false, 1, 3, typeof(PoderNaraku), "Miasma", "[Upg 1] Cada ataque espalha miasma em todos no alcance. [Upg 3] Absorve os primeiros 30 abates (+1 dano cada)."),
            new DadosPersonagem("Jotaro", "Jotaro Kujo", "JoJo's Bizarre Adventure", Elemento.Neutro, 90, 30, 2.80f, 0.60f, 1, false, 3, 0, typeof(PoderJotaro), "Star Platinum: The World", "A cada 10 ataques para o tempo: todos no alcance ficam parados por 2,5s enquanto o Star Platinum dá 10 socos seguidos."),
            new DadosPersonagem("Mahoraga", "Mahoraga", "Jujutsu Kaisen", Elemento.Neutro, 90, 26, 3.00f, 0.80f, 1, false, 3, 0, typeof(PoderMahoraga), "Adaptação", "Se adapta a cada tipo de inimigo: +5% de dano contra aquele tipo a cada golpe, até +100%."),
            new DadosPersonagem("Helldiver", "Helldiver", "Helldivers 2", Elemento.Fogo, 80, 30, 4.20f, 0.90f, 1, false, 3, 0, typeof(PoderHelldiver), "Estratagemas", "A cada 8 ataques chama um estratagema, em rodízio: Orbital 380mm (dano 3x em todos), Napalm (queima todos) e Reabastecimento (+15 de ouro)."),
            new DadosPersonagem("Qifrey", "Qifrey", "Witch Hat Atelier", Elemento.Luz, 75, 22, 3.80f, 0.80f, 2, false, 2, 0, typeof(PoderQifrey), "Magia de Desenho", "A cada 4 ataques desenha um glifo aleatório: gelo (para todos por 1s), fogo (dano em todos) ou vento (deixa todos lentos)."),
            new DadosPersonagem("RoyMustang", "Roy Mustang", "Fullmetal Alchemist", Elemento.Fogo, 85, 32, 3.60f, 0.90f, 2, false, 2, 0, typeof(PoderRoyMustang), "Alquimia das Chamas", "Cada estalo explode em volta do alvo. Inútil na chuva: contra inimigos de Água a explosão quase não faz efeito."),
            new DadosPersonagem("KingBradley", "King Bradley", "Fullmetal Alchemist", Elemento.Neutro, 80, 30, 2.60f, 0.50f, 2, true, 1, 3, typeof(PoderKingBradley), "Olho Supremo", "[Upg 1] Cada ataque também acerta o inimigo com menos vida. [Upg 3] A cada 6 ataques, desfere 6 cortes seguidos no alvo."),
            new DadosPersonagem("Scp096", "SCP-096", "SCP Foundation", Elemento.Escuridao, 85, 36, 3.00f, 0.80f, 1, false, 3, 0, typeof(PoderScp096), "Rosto Visto", "O primeiro inimigo que entra no alcance viu o rosto dele: todo ataque também acerta esse inimigo com dano 3x até ele morrer, onde quer que esteja."),
            new DadosPersonagem("Chara", "Chara", "Undertale", Elemento.Escuridao, 100, 20, 3.40f, 0.80f, 1, true, 3, 0, typeof(PoderChara), "Determinação", "A cada 20 ataques, teleporta atrás do inimigo comum com mais vida no alcance e causa 999999 de dano (não afeta Bosses)."),
            new DadosPersonagem("Lain", "Lain", "Serial Experiments Lain", Elemento.Raio, 90, 14, 4.00f, 0.80f, 1, false, 3, 0, typeof(PoderLain), "Erase", "Uma vez por partida, quando houver 5 ou mais inimigos no alcance, apaga todos os inimigos comuns de uma vez."),
            new DadosPersonagem("Ranpo", "Ranpo Edogawa", "Bungo Stray Dogs", Elemento.Luz, 60, 4, 3.60f, 0.90f, 1, false, 1, 3, typeof(PoderRanpo), "Super Dedução", "[Upg 1] Revela quantos inimigos vêm na onda. [Upg 3] Inimigos examinados ficam expostos e levam +50% de dano de TODAS as torres."),
            new DadosPersonagem("Minato", "Minato Namikaze", "Naruto", Elemento.Raio, 85, 26, 3.40f, 0.55f, 2, false, 2, 0, typeof(PoderMinato), "Hiraishin", "Cada ataque crava uma kunai no alvo. A cada 6 ataques, teleporta entre todas as kunais e golpeia cada inimigo marcado."),
            new DadosPersonagem("Ubel", "Übel", "Frieren", Elemento.Vento, 75, 30, 2.80f, 0.80f, 2, true, 3, 0, typeof(PoderUbel), "Corte Imaginário", "Corta o que acredita que pode cortar: dano 3x extra em inimigos comuns, nenhum dano extra em Boss e criaturas fortes."),
            new DadosPersonagem("Chrollo", "Chrollo Lucilfer", "Hunter x Hunter", Elemento.Escuridao, 85, 22, 3.60f, 0.75f, 2, false, 2, 0, typeof(PoderChrollo), "Indoor Fish", "A cada 3 ataques solta um peixe de nen (até 3 ao mesmo tempo) que nada pela arena por 4s mordendo inimigos aleatórios."),
            // --- Chefes Jogáveis (liberados na loja ao derrotar o respectivo Boss) ---
            new DadosPersonagem("SuguruGeto", "Suguru Geto", "Jujutsu Kaisen", Elemento.Escuridao, 95, 34, 3.70f, 0.78f, 1, false, 1, 3, typeof(PoderSuguruGeto), "Manipulação de Maldições & Uzumaki", "[Upg 1] Absorve maldições por abate (até 12); a cada 4 ataques libera espíritos em até 3 alvos (dano + lentidão). [Upg 3] Uzumaki: com 12 maldições dispara espiral devastador (3,5x no mais forte + 2x em área)."),
            new DadosPersonagem("KilluaZoldyck", "Killua Zoldyck", "Hunter x Hunter", Elemento.Raio, 90, 30, 3.40f, 0.48f, 1, false, 1, 3, typeof(PoderKilluaZoldyck), "Kanmuru: Velocidade Divina", "[Upg 1] Narukami: a cada 5 ataques paralisa o alvo por 1,2s (0,4s em Bosses) e salta para 2 próximos. [Upg 3] Kanmuru: a cada 12 ataques entra em Velocidade Divina por 5s (+60% dano e golpe extra)."),
            new DadosPersonagem("Akainu", "Akainu", "One Piece", Elemento.Fogo, 100, 42, 3.60f, 0.85f, 1, false, 1, 3, typeof(PoderAkainu), "Magu Magu no Mi: Ryusei Kazan", "[Upg 1] Magma queima o alvo (3 ticks), reduz velocidade em 25% e causa +30% de dano abaixo de 50% de vida. [Upg 3] Ryusei Kazan: a cada 8 ataques faz chover 4 meteoros de magma (2,2x em área)."),
            new DadosPersonagem("ToshiroHitsugaya", "Toshiro Hitsugaya", "Bleach", Elemento.Gelo, 95, 32, 3.80f, 0.72f, 1, true, 1, 3, typeof(PoderToshiroHitsugaya), "Daiguren Hyorinmaru", "[Upg 1] Nevasca: a cada 4 ataques atinge todos no alcance (0,85x) e reduz velocidade em 40% por 2,5s. [Upg 3] Zero Absoluto: a cada 12 ataques congela todos no alcance (2s / 0,8s Boss) com 2,5x de dano."),
            new DadosPersonagem("Sephiroth", "Sephiroth", "Final Fantasy VII", Elemento.Luz, 110, 40, 4.00f, 0.70f, 1, true, 1, 3, typeof(PoderSephiroth), "Anjo de Uma Asa & Supernova", "[Upg 1] Octaslash: a cada 5 ataques desfere 4 cortes rápidos de Luz e Trevas (0,9x cada). [Upg 3] Supernova: a cada 15 ataques colapsa o vazio sobre todos no alcance (3,8x dano e 45% lentidão).", temElementoSecundario: true, elementoSecundario: Elemento.Escuridao),
        };

        static GeradorDePrefabsEditor()
        {
            EditorApplication.delayCall += GarantirPrefabsSeAusentes;
        }

        private static void GarantirPrefabsSeAusentes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            bool desatualizados = PrefabsDesatualizados();
            if (desatualizados || !File.Exists(CaminhoInimigo) ||
                !File.Exists(CaminhoProjetil) || !File.Exists(CaminhoCorteEspada) || !File.Exists(CaminhoCloud) || FaltaAlgumPersonagemExtra())
            {
                GerarPrefabs(sobrescreverExistentes: desatualizados);
            }
        }

        private static bool PrefabsDesatualizados()
        {
            var cloud = AssetDatabase.LoadAssetAtPath<Torre>(CaminhoCloud);
            if (cloud != null && (cloud.GetComponent<PoderCloudStrife>() == null || cloud.Serie != "Final Fantasy VII"))
                return true;

            var projScara = AssetDatabase.LoadAssetAtPath<Projetil>($"{PastaPrefabs}/ProjetilScaramouche.prefab");
            if (projScara != null)
            {
                var soProj = new SerializedObject(projScara);
                if (!soProj.FindProperty("estiloCorteEspada").boolValue)
                    return true;
            }

            var gil = AssetDatabase.LoadAssetAtPath<Torre>($"{PastaPrefabs}/Gilgamesh.prefab");
            if (gil != null)
            {
                var poderGil = gil.GetComponent<PoderPersonagem>();
                if (poderGil == null || poderGil.NivelDesbloqueio != 1 || poderGil.NivelSegundoPoder != 3 || gil.Serie != "Fate")
                    return true;
            }

            var sephiroth = AssetDatabase.LoadAssetAtPath<Torre>($"{PastaPrefabs}/Sephiroth.prefab");
            if (sephiroth != null && !sephiroth.TemElementoSecundario)
                return true;

            return false;
        }

        [MenuItem("Tower Defense/Gerar ou Recriar Prefabs Padrão")]
        public static void RecriarPrefabsMenu()
        {
            bool confirmar = EditorUtility.DisplayDialog(
                "Recriar Prefabs Padrão",
                "Isso criará/recriará os prefabs padrão em Assets/Resources/Prefabs/ (InimigoBasico, CloudStrife, personagens extras, ProjetilBasico e CorteEspadaRaio). Deseja continuar?",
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
            ConfigurarImportacaoSprite(CaminhoSpritePortal, 64f);

            CriarOuCarregarProjetil(sobrescreverExistentes);
            Projetil prefabCorteEspada = CriarOuCarregarCorteEspada(sobrescreverExistentes);
            CriarOuCarregarInimigo(sobrescreverExistentes);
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
            if (importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.npotScale = TextureImporterNPOTScale.None;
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
            so.FindProperty("serie").stringValue = "Final Fantasy VII";
            so.FindProperty("elemento").enumValueIndex = (int)Elemento.Raio;
            so.FindProperty("custoOuro").intValue = 60;
            so.FindProperty("limitePorMapa").intValue = 2;
            so.FindProperty("corBase").colorValue = Color.white;
            so.FindProperty("corAtirando").colorValue = new Color(1.0f, 0.96f, 0.72f, 1f);
            so.FindProperty("alcance").floatValue = 3.6f;
            so.FindProperty("intervaloDisparo").floatValue = 0.75f;
            so.FindProperty("danoPorTiro").intValue = 25;
            if (prefabCorteEspada != null)
                so.FindProperty("prefabProjetil").objectReferenceValue = prefabCorteEspada;
            so.ApplyModifiedPropertiesWithoutUndo();

            var poderCloud = temp.AddComponent<PoderCloudStrife>();
            var soPoderCloud = new SerializedObject(poderCloud);
            soPoderCloud.FindProperty("nomePoder").stringValue = "Omnislash";
            soPoderCloud.FindProperty("descricao").stringValue =
                "Limit Break: enche 10% por ataque e 25% quando a base é atingida. Em 100%, desfere 7 cortes rápidos (0,8x cada), saltando para o próximo inimigo se o alvo cair.";
            soPoderCloud.FindProperty("nivelDesbloqueio").intValue = 3;
            soPoderCloud.FindProperty("nivelSegundoPoder").intValue = 0;
            soPoderCloud.ApplyModifiedPropertiesWithoutUndo();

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

            // Projétil colorido pelo elemento (estilo Corte para espadachins e Scaramouche; bolinha para os demais)
            var tempProj = new GameObject($"Projetil{dados.Arquivo}");
            var proj = tempProj.AddComponent<Projetil>();
            var soProj = new SerializedObject(proj);
            soProj.FindProperty("corVisual").colorValue = corElemento;
            if (dados.UsaCorte)
            {
                soProj.FindProperty("estiloCorteEspada").boolValue = true;
                soProj.FindProperty("escalaInicial").floatValue = 0.72f;
                soProj.FindProperty("escalaFinal").floatValue = 1.28f;
            }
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
            so.FindProperty("serie").stringValue = dados.Serie;
            so.FindProperty("elemento").enumValueIndex = (int)dados.Elemento;
            so.FindProperty("temElementoSecundario").boolValue = dados.TemElementoSecundario;
            so.FindProperty("elementoSecundario").enumValueIndex = (int)dados.ElementoSecundario;
            so.FindProperty("custoOuro").intValue = dados.Custo;
            so.FindProperty("limitePorMapa").intValue = Mathf.Clamp(dados.Limite, 1, 3);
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
                soPoder.FindProperty("nivelDesbloqueio").intValue = Mathf.Clamp(dados.NivelPoder1, 1, 3);
                soPoder.FindProperty("nivelSegundoPoder").intValue = Mathf.Clamp(dados.NivelPoder2, 0, 3);
                soPoder.ApplyModifiedPropertiesWithoutUndo();
            }

            var salvo = PrefabUtility.SaveAsPrefabAsset(temp, caminhoPrefab);
            Object.DestroyImmediate(temp);
            return salvo != null ? salvo.GetComponent<Torre>() : null;
        }
    }
}
#endif
