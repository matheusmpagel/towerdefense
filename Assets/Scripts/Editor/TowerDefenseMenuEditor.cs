#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Sistemas;

namespace TowerDefense.EditorTools
{
    /// <summary>
    /// Atalho no menu do Unity Editor para instanciar toda a hierarquia do jogo na cena atual.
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

            var raiz = InicializadorDoJogo.MontarCenaCompleta();
            Undo.RegisterCreatedObjectUndo(raiz, "Montar Cena Tower Defense");
            Selection.activeGameObject = raiz;
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
    }
}
#endif
