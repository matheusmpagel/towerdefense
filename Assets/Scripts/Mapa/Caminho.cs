using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Visual;

namespace TowerDefense.Mapa
{
    /// <summary>
    /// Define um trajeto longo com voltas e cruzamentos (estilo Bloons TD 6)
    /// e desenha a trilha visualmente com marcadores de Spawn e Base.
    /// </summary>
    public class Caminho : MonoBehaviour
    {
        [SerializeField] private List<Vector3> pontos = new List<Vector3>
        {
            new Vector3(-13.5f,  4.5f, 0f),
            new Vector3( -6.0f,  4.5f, 0f),
            new Vector3( -6.0f,  0.0f, 0f),
            new Vector3(-10.5f,  0.0f, 0f),
            new Vector3(-10.5f,  2.5f, 0f),
            new Vector3( -3.0f,  2.5f, 0f),
            new Vector3( -3.0f, -4.5f, 0f),
            new Vector3(  3.5f, -4.5f, 0f),
            new Vector3(  3.5f,  0.5f, 0f),
            new Vector3( -0.5f,  0.5f, 0f),
            new Vector3( -0.5f, -2.2f, 0f),
            new Vector3(  8.0f, -2.2f, 0f),
            new Vector3(  8.0f,  4.8f, 0f),
            new Vector3(  4.0f,  4.8f, 0f),
            new Vector3(  4.0f,  2.5f, 0f),
            new Vector3( 11.5f,  2.5f, 0f),
            new Vector3( 11.5f, -4.5f, 0f),
            new Vector3( 13.8f, -4.5f, 0f)
        };

        public IReadOnlyList<Vector3> Pontos => pontos;

        private void Awake()
        {
            DesenharTrilha();
            CriarMarcadores();
        }

        private void DesenharTrilha()
        {
            if (pontos == null || pontos.Count < 2)
                return;

            var linha = GetComponent<LineRenderer>();
            if (linha == null)
                linha = gameObject.AddComponent<LineRenderer>();

            linha.positionCount = pontos.Count;
            linha.SetPositions(pontos.ToArray());
            linha.startWidth = 0.72f;
            linha.endWidth = 0.72f;
            linha.numCornerVertices = 4;
            linha.numCapVertices = 4;
            linha.useWorldSpace = true;
            linha.sortingOrder = 0;

            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
                linha.material = new Material(shader);

            var corTrilha = new Color(0.24f, 0.27f, 0.34f, 1f);
            linha.startColor = corTrilha;
            linha.endColor = corTrilha;
        }

        private void CriarMarcadores()
        {
            if (pontos == null || pontos.Count < 2)
                return;

            CriarMarcador("PortalSpawn", pontos[0], new Color(0.68f, 0.28f, 0.85f, 1f), 1.05f);
            CriarMarcador("BaseDefesa", pontos[pontos.Count - 1], new Color(0.20f, 0.78f, 0.55f, 1f), 1.2f);
        }

        private void CriarMarcador(string nome, Vector3 posicao, Color cor, float escala)
        {
            if (transform.Find(nome) != null)
                return;

            var obj = new GameObject(nome);
            obj.transform.SetParent(transform, false);
            obj.transform.position = posicao;
            obj.transform.localScale = new Vector3(escala, escala, 1f);

            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = FabricaSprites.Quadrado;
            sr.color = cor;
            sr.sortingOrder = 3;
        }
    }
}
