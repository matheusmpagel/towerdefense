#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Core;
using TowerDefense.Sistemas;

namespace TowerDefense.EditorTools
{
    /// <summary>
    /// Atalhos no menu do Unity Editor para montar a cena na Hierarquia já vinculada aos Prefabs.
    /// </summary>
    public static class TowerDefenseMenuEditor
    {
        [MenuItem("Tower Defense/Montar Cena na Hierarquia")]
        public static void MontarCenaNaHierarquia()
        {
            var existente = Object.FindFirstObjectByType<GerenciadorDeOndas>();
            if (existente != null)
            {
                EditorUtility.DisplayDialog(
                    "Tower Defense",
                    "A cena já possui um GerenciadorDeOndas configurado.",
                    "OK");
                return;
            }

            GeradorDePrefabsEditor.GerarPrefabs(sobrescreverExistentes: false);

            var raiz = InicializadorDoJogo.MontarCenaCompleta();

            // Vincula os Prefabs gerados diretamente nos campos [SerializeField] da cena
            var ondas = raiz.GetComponentInChildren<GerenciadorDeOndas>();
            var prefabInimigo = AssetDatabase.LoadAssetAtPath<Inimigo>("Assets/Resources/Prefabs/InimigoBasico.prefab");
            if (ondas != null && prefabInimigo != null)
            {
                var so = new SerializedObject(ondas);
                so.FindProperty("prefabInimigo").objectReferenceValue = prefabInimigo;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var construtor = raiz.GetComponentInChildren<ConstrutorDeTorres>();
            var prefabTorre = AssetDatabase.LoadAssetAtPath<Torre>("Assets/Resources/Prefabs/TorreBasica.prefab");
            if (construtor != null && prefabTorre != null)
            {
                var so = new SerializedObject(construtor);
                var lista = so.FindProperty("personagensDisponiveis");
                lista.ClearArray();
                lista.InsertArrayElementAtIndex(0);
                lista.GetArrayElementAtIndex(0).objectReferenceValue = prefabTorre;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            Undo.RegisterCreatedObjectUndo(raiz, "Montar Cena Tower Defense");
            Selection.activeGameObject = raiz;
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
    }
}
#endif
