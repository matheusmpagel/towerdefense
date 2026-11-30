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

        // Personagens das listas do grupo: cada um com um poder (Assets/Scripts/Combate/Poderes).
        // Sem sprite: a torre usa o quadrado na cor do elemento.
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
            new DadosPersonagem("Scaramouche", "Scaramouche", Elemento.Vento, 70, 22, 3.40f, 0.70f, typeof(PoderOnda), "Kyougen: Cinco Cerimônias", "A cada 4 ataques, rajada de vento em área que deixa os inimigos lentos."),
            new DadosPersonagem("RaidenMGR", "Raiden", Elemento.Raio, 75, 24, 2.80f, 0.50f, typeof(PoderCombo), "Modo Lâmina", "A cada 5 ataques, sequência de 6 cortes rápidos."),
            new DadosPersonagem("Artoria", "Artoria Pendragon", Elemento.Luz, 90, 32, 3.60f, 0.95f, typeof(PoderCarregado), "Excalibur", "Carrega a cada ataque; cheia, dano 4x no alvo e 1,5x em todos no alcance."),
            new DadosPersonagem("Shirou", "Shirou Emiya", Elemento.Neutro, 70, 20, 3.40f, 0.70f, typeof(PoderAlvosExtras), "Unlimited Blade Works", "Cada ataque também atinge mais 2 inimigos no alcance."),
            new DadosPersonagem("Katakuri", "Charlotte Katakuri", Elemento.Terra, 80, 30, 3.00f, 0.85f, typeof(PoderOnda), "Mochi Viscoso", "A cada 4 ataques, mochi em área que prende e deixa os inimigos lentos."),
            new DadosPersonagem("JohnnyJoestar", "Johnny Joestar", Elemento.Neutro, 85, 28, 4.00f, 1.00f, typeof(PoderCarregado), "Tusk Act 4", "Carrega a rotação infinita; cheia, tiro devastador no alvo e em volta."),
            new DadosPersonagem("Kirito", "Kirito", Elemento.Escuridao, 70, 22, 3.00f, 0.45f, typeof(PoderCombo), "Starburst Stream", "A cada 5 ataques, combo de 6 golpes com as duas espadas."),
            new DadosPersonagem("Sojourn", "Sojourn", Elemento.Raio, 75, 35, 4.40f, 1.10f, typeof(PoderCarregado), "Railgun", "Carrega a cada ataque; cheia, disparo perfurante que atinge todos no alcance."),
            new DadosPersonagem("Caveira", "Caveira", Elemento.Terra, 55, 28, 2.80f, 0.80f, typeof(PoderOuro), "Interrogatório", "A cada 3 abates, interroga o inimigo e rende ouro em dobro."),
            new DadosPersonagem("Poseidon", "Poseidon", Elemento.Agua, 80, 30, 3.60f, 0.90f, typeof(PoderOnda), "Maremoto", "A cada 4 ataques, onda que atinge todos no alcance e deixa lentos."),
            new DadosPersonagem("Musashi", "Miyamoto Musashi", Elemento.Vento, 70, 26, 2.80f, 0.50f, typeof(PoderAlvosExtras), "Niten Ichi-ryu", "Luta com duas espadas: cada ataque também atinge mais 2 inimigos."),
            new DadosPersonagem("SemRosto", "Sem Rosto", Elemento.Neutro, 40, 15, 3.20f, 0.70f, typeof(PoderCrescer), "Devorar", "Cada abate aumenta o dano em +1 (até +30)."),
            new DadosPersonagem("AngelDevil", "Angel Devil", Elemento.Luz, 75, 32, 3.80f, 0.95f, typeof(PoderCuraBase), "Toque da Vida", "A cada 8 abates, recupera 1 de vida da base."),
            new DadosPersonagem("MegaCharizardX", "Mega Charizard X", Elemento.Fogo, 90, 45, 3.40f, 1.10f, typeof(PoderQueimadura), "Chama Azul", "Cada ataque queima o alvo por 3 ticks e respinga em quem está perto."),
            new DadosPersonagem("Alucard", "Alucard", Elemento.Escuridao, 85, 40, 3.60f, 0.85f, typeof(PoderFuria), "Restrição Nível Zero", "Quando a base é atingida ou a cada 8 ataques, entra em fúria: dano dobrado por 5s."),
            new DadosPersonagem("Kratos", "Kratos", Elemento.Fogo, 85, 38, 2.80f, 0.85f, typeof(PoderFuria), "Fúria de Esparta", "Quando a base é atingida ou a cada 8 ataques, entra em modo berserker: dano dobrado por 5s."),
            new DadosPersonagem("Vergil", "Vergil", Elemento.Escuridao, 85, 30, 3.20f, 0.60f, typeof(PoderCombo), "Judgment Cut End", "A cada 5 ataques, rajada de 6 cortes dimensionais."),
            new DadosPersonagem("Zoro", "Roronoa Zoro", Elemento.Vento, 75, 28, 2.80f, 0.60f, typeof(PoderAlvosExtras), "Santoryu", "Estilo três espadas: cada ataque também atinge mais 2 inimigos."),
            new DadosPersonagem("Guts", "Guts", Elemento.Escuridao, 85, 42, 2.60f, 1.00f, typeof(PoderFuria), "Armadura Berserker", "Quando a base é atingida ou a cada 8 ataques, dano dobrado por 5s."),
            new DadosPersonagem("Frieren", "Frieren", Elemento.Luz, 80, 30, 4.40f, 1.00f, typeof(PoderCarregado), "Zoltraak", "Carrega a cada ataque; cheia, magia de dano 4x no alvo e 1,5x em área."),
            new DadosPersonagem("Gilgamesh", "Gilgamesh", Elemento.Luz, 95, 26, 4.00f, 0.80f, typeof(PoderAlvosExtras), "Gate of Babylon", "Chuva de armas: cada ataque também atinge mais 2 inimigos."),
            new DadosPersonagem("JinWoo", "Sung Jin-Woo", Elemento.Escuridao, 80, 26, 3.20f, 0.70f, typeof(PoderCrescer), "Exército das Sombras", "Cada abate vira soldado das sombras: +1 de dano (até +30)."),
            new DadosPersonagem("RockLee", "Rock Lee", Elemento.Terra, 60, 24, 2.40f, 0.45f, typeof(PoderFuria), "Oito Portões", "Quando a base é atingida ou a cada 8 ataques, abre os portões: dano dobrado por 5s."),
            new DadosPersonagem("Madoka", "Madoka Kaname", Elemento.Luz, 75, 24, 4.00f, 0.90f, typeof(PoderCuraBase), "Lei dos Ciclos", "A cada 8 abates, recupera 1 de vida da base."),
            new DadosPersonagem("Inuyasha", "Inuyasha", Elemento.Vento, 75, 30, 3.00f, 0.80f, typeof(PoderOnda), "Ferida do Vento", "A cada 4 ataques, golpe em área que atinge todos no alcance."),
            new DadosPersonagem("Columbina", "Columbina", Elemento.Agua, 80, 22, 3.80f, 0.80f, typeof(PoderCuraBase), "Canção da Lua", "A cada 8 abates, recupera 1 de vida da base."),
            new DadosPersonagem("SailorMoon", "Sailor Moon", Elemento.Luz, 75, 24, 3.60f, 0.80f, typeof(PoderExecutar), "Moon Healing Escalation", "Purifica na hora inimigos comuns com menos de 25% de vida."),
            new DadosPersonagem("SailorMercury", "Sailor Mercury", Elemento.Gelo, 65, 18, 3.60f, 0.70f, typeof(PoderOnda), "Shine Aqua Illusion", "A cada 4 ataques, névoa gelada em área que deixa os inimigos lentos."),
            new DadosPersonagem("SailorVenus", "Sailor Venus", Elemento.Luz, 65, 20, 3.80f, 0.70f, typeof(PoderAlvosExtras), "Love-Me Chain", "A corrente atinge o alvo e mais 2 inimigos no alcance."),
            new DadosPersonagem("Lelouch", "Lelouch", Elemento.Escuridao, 80, 18, 3.80f, 0.80f, typeof(PoderPararTempo), "Geass", "A cada 10 ataques, ordena que os inimigos no alcance parem por 2,5s."),
            new DadosPersonagem("Byakuya", "Byakuya Kuchiki", Elemento.Vento, 80, 26, 3.40f, 0.80f, typeof(PoderOnda), "Senbonzakura Kageyoshi", "A cada 4 ataques, mil lâminas atingem todos no alcance."),
            new DadosPersonagem("Red", "Red", Elemento.Neutro, 70, 20, 3.60f, 0.70f, typeof(PoderAlvosExtras), "Time Completo", "Os pokémons atacam juntos: cada ataque atinge mais 2 inimigos."),
            new DadosPersonagem("Luffy", "Monkey D. Luffy", Elemento.Neutro, 80, 32, 2.80f, 0.70f, typeof(PoderFuria), "Gear 5", "Quando a base é atingida ou a cada 8 ataques, Gear 5: dano dobrado por 5s."),
            new DadosPersonagem("Izuku", "Izuku Midoriya", Elemento.Raio, 75, 28, 2.80f, 0.80f, typeof(PoderCarregado), "Detroit Smash 100%", "Carrega o One For All; cheio, golpe 4x no alvo e 1,5x em volta."),
            new DadosPersonagem("LadyNagant", "Lady Nagant", Elemento.Neutro, 70, 40, 5.00f, 1.30f, typeof(PoderExecutar), "Bala Teleguiada", "Elimina na hora inimigos comuns com menos de 25% de vida."),
            new DadosPersonagem("Itadori", "Yuji Itadori", Elemento.Neutro, 65, 26, 2.60f, 0.55f, typeof(PoderCombo), "Black Flash", "A cada 5 ataques, sequência de golpes com dano extra."),
            new DadosPersonagem("Shigaraki", "Tomura Shigaraki", Elemento.Terra, 85, 24, 3.20f, 0.90f, typeof(PoderOnda), "Decadência", "A cada 4 ataques, decadência em área que fere e deixa lentos."),
            new DadosPersonagem("Mahito", "Mahito", Elemento.Escuridao, 75, 22, 3.00f, 0.70f, typeof(PoderCrescer), "Transfiguração Ociosa", "Cada abate deixa o Mahito mais forte: +1 de dano (até +30)."),
            new DadosPersonagem("LightYagami", "Light Yagami", Elemento.Escuridao, 80, 16, 4.20f, 0.80f, typeof(PoderExecutar), "Death Note", "Escreve o nome: inimigos comuns com menos de 25% de vida morrem na hora."),
            new DadosPersonagem("Sesshomaru", "Sesshomaru", Elemento.Luz, 85, 32, 3.20f, 0.75f, typeof(PoderCombo), "Bakusaiga", "A cada 5 ataques, sequência de golpes destruidores."),
            new DadosPersonagem("Kirishima", "Eijiro Kirishima", Elemento.Terra, 60, 24, 2.40f, 0.70f, typeof(PoderFuria), "Endurecimento Inquebrável", "Quando a base é atingida ou a cada 8 ataques, endurece: dano dobrado por 5s."),
            new DadosPersonagem("AllMight", "All Might", Elemento.Vento, 95, 40, 3.00f, 1.00f, typeof(PoderCarregado), "United States of Smash", "Carrega a cada ataque; cheio, soco 4x no alvo e 1,5x em volta."),
            new DadosPersonagem("Mizuki", "Mizuki", Elemento.Agua, 65, 18, 3.60f, 0.80f, typeof(PoderCuraBase), "Proteção do Santuário", "A cada 8 abates, recupera 1 de vida da base."),
            new DadosPersonagem("Tomoe", "Tomoe", Elemento.Fogo, 75, 26, 3.20f, 0.80f, typeof(PoderQueimadura), "Fogo de Raposa", "Cada ataque queima o alvo por 3 ticks e respinga em volta."),
            new DadosPersonagem("Kurama", "Kurama", Elemento.Vento, 70, 22, 3.60f, 0.75f, typeof(PoderOnda), "Leque do Tengu", "A cada 4 ataques, ventania em área que deixa lentos."),
            new DadosPersonagem("Howl", "Howl", Elemento.Fogo, 80, 26, 3.60f, 0.85f, typeof(PoderQueimadura), "Calcifer", "Cada ataque queima o alvo por 3 ticks e respinga em volta."),
            new DadosPersonagem("Kanade", "Kanade Tachibana", Elemento.Luz, 65, 22, 2.60f, 0.50f, typeof(PoderCombo), "Hand Sonic", "A cada 5 ataques, sequência rápida de cortes."),
            new DadosPersonagem("HuaCheng", "Hua Cheng", Elemento.Escuridao, 85, 24, 3.80f, 0.70f, typeof(PoderAlvosExtras), "Borboletas Prateadas", "Cada ataque também atinge mais 2 inimigos no alcance."),
            new DadosPersonagem("XieLian", "Xie Lian", Elemento.Luz, 70, 18, 3.40f, 0.80f, typeof(PoderCuraBase), "Bênção do Príncipe", "A cada 8 abates, recupera 1 de vida da base."),
            new DadosPersonagem("DivindadeDoVento", "Divindade do Vento", Elemento.Vento, 75, 22, 4.00f, 0.80f, typeof(PoderOnda), "Leque do Vento", "A cada 4 ataques, vendaval em área que deixa lentos."),
            new DadosPersonagem("Naraku", "Naraku", Elemento.Escuridao, 80, 22, 3.20f, 0.80f, typeof(PoderCrescer), "Absorver", "Absorve cada inimigo abatido: +1 de dano (até +30)."),
            new DadosPersonagem("Kuga", "Kuga", Elemento.Neutro, 60, 22, 3.00f, 0.60f, typeof(PoderCombo), "Ataque Rápido", "A cada 5 ataques, sequência de golpes rápidos."),
            new DadosPersonagem("Jotaro", "Jotaro Kujo", Elemento.Neutro, 90, 30, 2.80f, 0.60f, typeof(PoderPararTempo), "Star Platinum: The World", "A cada 10 ataques, para o tempo dos inimigos no alcance por 2,5s."),
            new DadosPersonagem("Scp173", "SCP-173", Elemento.Terra, 70, 30, 2.60f, 0.90f, typeof(PoderExecutar), "Piscar", "Quando ninguém olha: elimina na hora inimigos comuns com menos de 25% de vida."),
            new DadosPersonagem("Mahoraga", "Mahoraga", Elemento.Neutro, 90, 26, 3.00f, 0.80f, typeof(PoderCrescer), "Adaptação", "Se adapta a cada abate: +1 de dano (até +30)."),
            new DadosPersonagem("Helldiver", "Helldiver", Elemento.Fogo, 80, 30, 4.20f, 0.90f, typeof(PoderCarregado), "Ataque Orbital", "Carrega a cada ataque; cheio, bombardeio 4x no alvo e 1,5x em área."),
            new DadosPersonagem("Qifrey", "Qifrey", Elemento.Luz, 75, 22, 3.80f, 0.80f, typeof(PoderOnda), "Magia de Desenho", "A cada 4 ataques, círculo mágico em área que deixa lentos."),
            new DadosPersonagem("RoyMustang", "Roy Mustang", Elemento.Fogo, 85, 32, 3.60f, 0.90f, typeof(PoderQueimadura), "Alquimia das Chamas", "Estalo de dedos: queima o alvo por 3 ticks e respinga em volta."),
            new DadosPersonagem("KingBradley", "King Bradley", Elemento.Neutro, 80, 30, 2.60f, 0.50f, typeof(PoderCombo), "Olho Supremo", "A cada 5 ataques, sequência de cortes precisos."),
            new DadosPersonagem("Scp096", "SCP-096", Elemento.Escuridao, 85, 36, 3.00f, 0.80f, typeof(PoderFuria), "Rosto Visto", "Quando a base é atingida ou a cada 8 ataques, fica furioso: dano dobrado por 5s."),
            new DadosPersonagem("Chara", "Chara", Elemento.Escuridao, 100, 20, 3.40f, 0.80f, typeof(PoderGolpeNoMaisForte), "Determinação", "A cada 20 ataques, golpe de 999999 no inimigo com mais vida no alcance."),
            new DadosPersonagem("Lain", "Lain", Elemento.Raio, 90, 14, 4.00f, 0.80f, typeof(PoderApagar), "Erase", "Uma vez por partida, com 5 ou mais inimigos no alcance, apaga todos os comuns."),
            new DadosPersonagem("Ranpo", "Ranpo Edogawa", Elemento.Luz, 60, 12, 3.60f, 0.90f, typeof(PoderOuro), "Super Dedução", "A cada 3 abates, deduz o ponto fraco e rende ouro em dobro."),
            new DadosPersonagem("Minato", "Minato Namikaze", Elemento.Raio, 85, 26, 3.40f, 0.55f, typeof(PoderCombo), "Hiraishin", "A cada 5 ataques, teleporta entre as kunais e golpeia 6 vezes."),
            new DadosPersonagem("Ubel", "Übel", Elemento.Vento, 75, 30, 2.80f, 0.80f, typeof(PoderExecutar), "Corte Imaginário", "Corta o que acredita que pode: inimigos comuns com menos de 25% de vida morrem na hora."),
            new DadosPersonagem("Chrollo", "Chrollo Lucilfer", Elemento.Escuridao, 85, 22, 3.60f, 0.75f, typeof(PoderAlvosExtras), "Indoor Fish", "Os peixes de nen atacam o alvo e mais 2 inimigos."),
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

            var so = new SerializedObject(torre);
            so.FindProperty("nomePersonagem").stringValue = dados.Nome;
            so.FindProperty("elemento").enumValueIndex = (int)dados.Elemento;
            so.FindProperty("custoOuro").intValue = dados.Custo;
            so.FindProperty("corBase").colorValue = corElemento;
            so.FindProperty("corAtirando").colorValue = Color.Lerp(corElemento, Color.white, 0.5f);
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
