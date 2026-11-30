using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Visual;

namespace TowerDefense.Mapa
{
    /// <summary>
    /// Define um trajeto longo com voltas e cruzamentos (estilo Bloons TD 6),
    /// os elementos configurados para os inimigos e Boss deste mapa,
    /// e desenha a trilha visualmente com marcadores de Spawn e Base.
    /// </summary>
    public class Caminho : MonoBehaviour
    {
        [Header("Elementos do Mapa (não aleatórios)")]
        [SerializeField] private bool inimigosPossuemElemento = true;
        [SerializeField] private Elemento elementoInimigosMapa = Elemento.Agua;
        [SerializeField] private Elemento[] elementosPorOnda;
        [SerializeField] private bool bossPossuiElemento = true;
        [SerializeField] private Elemento elementoBossMapa = Elemento.Agua;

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

        /// <summary>
        /// Retorna o elemento configurado para os inimigos da onda neste mapa (ou null se o mapa não usar elementos).
        /// Se elementosPorOnda estiver preenchido no Inspector, usa o elemento da onda correspondente.
        /// </summary>
        public Elemento? ObterElementoInimigo(int numeroOnda)
        {
            if (!inimigosPossuemElemento)
                return null;

            if (elementosPorOnda != null && elementosPorOnda.Length > 0)
            {
                int idx = Mathf.Clamp(numeroOnda - 1, 0, elementosPorOnda.Length - 1);
                return elementosPorOnda[idx];
            }

            return elementoInimigosMapa;
        }

        /// <summary>
        /// Retorna o elemento configurado para o Boss neste mapa (ou null se o Boss não tiver elemento).
        /// </summary>
        public Elemento? ObterElementoBoss()
        {
            return bossPossuiElemento ? elementoBossMapa : (Elemento?)null;
        }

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
