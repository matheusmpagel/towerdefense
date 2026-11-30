#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using TowerDefense.Combate;

namespace TowerDefense.EditorTools
{
    /// <summary>
    /// Gera automaticamente os Prefabs editáveis de Torre, Inimigo e Projétil em
    /// Assets/Resources/Prefabs/ caso ainda não existam, preservando edições feitas pelo usuário no Inspector.
    /// </summary>
    [InitializeOnLoad]
    public static class GeradorDePrefabsEditor
    {
        private const string PastaPrefabs = "Assets/Resources/Prefabs";
        private const string CaminhoInimigo = PastaPrefabs + "/InimigoBasico.prefab";
        private const string CaminhoTorre = PastaPrefabs + "/TorreBasica.prefab";
        private const string CaminhoProjetil = PastaPrefabs + "/ProjetilBasico.prefab";

        static GeradorDePrefabsEditor()
        {
            EditorApplication.delayCall += GarantirPrefabsSeAusentes;
        }

        private static void GarantirPrefabsSeAusentes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (!File.Exists(CaminhoInimigo) || !File.Exists(CaminhoTorre) || !File.Exists(CaminhoProjetil))
            {
                GerarPrefabs(sobrescreverExistentes: false);
            }
        }

        [MenuItem("Tower Defense/Gerar ou Recriar Prefabs Padrão")]
        public static void RecriarPrefabsMenu()
        {
            bool confirmar = !File.Exists(CaminhoTorre) && !File.Exists(CaminhoInimigo)
                || EditorUtility.DisplayDialog(
                    "Recriar Prefabs Padrão",
                    "Isso recriará os prefabs padrão em Assets/Resources/Prefabs/ (InimigoBasico, TorreBasica e ProjetilBasico). Deseja continuar?",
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

            Projetil prefabProjetil = CriarOuCarregarProjetil(sobrescreverExistentes);
            CriarOuCarregarInimigo(sobrescreverExistentes);
            CriarOuCarregarTorre(sobrescreverExistentes, prefabProjetil);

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

        private static Projetil CriarOuCarregarProjetil(bool sobrescrever)
        {
            if (!sobrescrever && File.Exists(CaminhoProjetil))
                return AssetDatabase.LoadAssetAtPath<Projetil>(CaminhoProjetil);

            var temp = new GameObject("ProjetilBasico");
            temp.transform.localScale = new Vector3(0.24f, 0.24f, 1f);
            temp.AddComponent<Projetil>();

            var salvo = PrefabUtility.SaveAsPrefabAsset(temp, CaminhoProjetil);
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
                var prop = so.FindProperty("prefabProjetil");
                if (prop != null)
                {
                    prop.objectReferenceValue = prefabProjetil;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            var salvo = PrefabUtility.SaveAsPrefabAsset(temp, CaminhoTorre);
            Object.DestroyImmediate(temp);
            return salvo != null ? salvo.GetComponent<Torre>() : null;
        }
    }
}
#endif
