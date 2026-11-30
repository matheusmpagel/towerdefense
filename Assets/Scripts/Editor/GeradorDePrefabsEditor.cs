#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Visual;

namespace TowerDefense.EditorTools
{
    /// <summary>
    /// Gera automaticamente os Prefabs editáveis em Assets/Resources/Prefabs/:
    /// InimigoBasico, TorreBasica, ProjetilBasico, CorteEspadaRaio, CloudStrife e um personagem por elemento.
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

        // Personagens extras (lista do Daniel). Sprites em pixel art em Assets/Sprites/Personagens.
        private struct DadosPersonagem
        {
            public string Arquivo, Nome; public Elemento Elemento; public int Custo, Dano;
            public float Alcance, Intervalo;
            public DadosPersonagem(string arquivo, string nome, Elemento elemento, int custo, int dano, float alcance, float intervalo)
            { Arquivo = arquivo; Nome = nome; Elemento = elemento; Custo = custo; Dano = dano; Alcance = alcance; Intervalo = intervalo; }
        }

        private static readonly DadosPersonagem[] PersonagensExtras =
        {
            new DadosPersonagem("Kirito",         "Kirito",            Elemento.Gelo,      65, 22, 3.0f, 0.45f),
            new DadosPersonagem("Sojourn",        "Sojourn",           Elemento.Raio,      75, 35, 4.4f, 1.10f),
            new DadosPersonagem("Caveira",        "Caveira",           Elemento.Terra,     55, 28, 2.8f, 0.80f),
            new DadosPersonagem("Poseidon",       "Poseidon",          Elemento.Agua,      80, 30, 3.6f, 0.90f),
            new DadosPersonagem("Musashi",        "Miyamoto Musashi",  Elemento.Vento,     70, 26, 2.8f, 0.50f),
            new DadosPersonagem("SemRosto",       "Sem Rosto",         Elemento.Neutro,    40, 15, 3.2f, 0.70f),
            new DadosPersonagem("AngelDevil",     "Angel Devil",       Elemento.Luz,       75, 32, 3.8f, 0.95f),
            new DadosPersonagem("MegaCharizardX", "Mega Charizard X",  Elemento.Fogo,      90, 45, 3.4f, 1.10f),
            new DadosPersonagem("Alucard",        "Alucard",           Elemento.Escuridao, 85, 40, 3.6f, 0.85f),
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
        /// Cria o prefab de um personagem extra com projétil próprio na cor do seu elemento.
        /// </summary>
        private static Torre CriarOuCarregarPersonagemExtra(bool sobrescrever, DadosPersonagem dados)
        {
            string caminhoPrefab = $"{PastaPrefabs}/{dados.Arquivo}.prefab";
            string caminhoProjetil = $"{PastaPrefabs}/Projetil{dados.Arquivo}.prefab";
            string caminhoSprite = $"{PastaSprites}/{dados.Arquivo}.png";

            if (!sobrescrever && File.Exists(caminhoPrefab))
                return AssetDatabase.LoadAssetAtPath<Torre>(caminhoPrefab);

            ConfigurarImportacaoSprite(caminhoSprite, 260f);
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
            temp.AddComponent<AnimacaoIdlePersonagem>();

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(caminhoSprite);
            var sr = temp.GetComponent<SpriteRenderer>();
            if (sr != null && sprite != null)
            {
                sr.sprite = sprite;
                sr.color = Color.white;
            }

            var so = new SerializedObject(torre);
            so.FindProperty("nomePersonagem").stringValue = dados.Nome;
            so.FindProperty("elemento").enumValueIndex = (int)dados.Elemento;
            so.FindProperty("custoOuro").intValue = dados.Custo;
            so.FindProperty("corBase").colorValue = Color.white;
            so.FindProperty("corAtirando").colorValue = Color.Lerp(Color.white, corElemento, 0.5f);
            so.FindProperty("alcance").floatValue = dados.Alcance;
            so.FindProperty("intervaloDisparo").floatValue = dados.Intervalo;
            so.FindProperty("danoPorTiro").intValue = dados.Dano;
            if (projSalvo != null)
                so.FindProperty("prefabProjetil").objectReferenceValue = projSalvo.GetComponent<Projetil>();
            so.ApplyModifiedPropertiesWithoutUndo();

            var salvo = PrefabUtility.SaveAsPrefabAsset(temp, caminhoPrefab);
            Object.DestroyImmediate(temp);
            return salvo != null ? salvo.GetComponent<Torre>() : null;
        }
    }
}
#endif
