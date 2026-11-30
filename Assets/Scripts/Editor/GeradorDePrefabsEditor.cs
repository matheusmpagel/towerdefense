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
    /// InimigoBasico, TorreBasica, ProjetilBasico, CorteEspadaRaio e CloudStrife.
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

        static GeradorDePrefabsEditor()
        {
            EditorApplication.delayCall += GarantirPrefabsSeAusentes;
        }

        private static void GarantirPrefabsSeAusentes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (!File.Exists(CaminhoInimigo) || !File.Exists(CaminhoTorre) ||
                !File.Exists(CaminhoProjetil) || !File.Exists(CaminhoCorteEspada) || !File.Exists(CaminhoCloud))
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
            if (!File.Exists(CaminhoSpriteCloud))
                return;

            AssetDatabase.ImportAsset(CaminhoSpriteCloud, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(CaminhoSpriteCloud) as TextureImporter;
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
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, 380f))
            {
                importer.spritePixelsPerUnit = 380f;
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
    }
}
#endif
