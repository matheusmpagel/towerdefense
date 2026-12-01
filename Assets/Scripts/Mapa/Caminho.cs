using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Core;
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

        [Tooltip("Sorteia um elemento por partida para os inimigos e o Boss; o cenário muda junto (vulcão, tundra...).")]
        [SerializeField] private bool sortearElementoPorPartida = true;

        [Header("Visual")]
        [Tooltip("Desenha também a trilha antiga (linha cinza) por cima do chão pixel art.")]
        [SerializeField] private bool usarLinhaSimples = false;
        [SerializeField] private Elemento elementoBossMapa = Elemento.Agua;

        /// <summary>Trajeto padrão (usado também nas miniaturas da seleção de mapas).</summary>
        public static readonly Vector3[] PontosPadrao =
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

        [SerializeField] private List<Vector3> pontos = new List<Vector3>(PontosPadrao);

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

        private static readonly Elemento[] ElementosSorteaveis =
        {
            Elemento.Fogo, Elemento.Agua, Elemento.Gelo, Elemento.Raio,
            Elemento.Luz, Elemento.Escuridao, Elemento.Terra, Elemento.Vento
        };

        public Elemento ElementoDoMapa => inimigosPossuemElemento ? elementoInimigosMapa : Elemento.Neutro;

        private void Awake()
        {
            // Mapa escolhido na tela de seleção; se for "Aleatório", sorteia.
            Elemento? escolhido = SelecaoDeMapa.ElementoEscolhido;
            if (escolhido.HasValue)
                AplicarElementoDoMapa(escolhido.Value);
            else if (sortearElementoPorPartida)
                AplicarElementoDoMapa(ElementosSorteaveis[Random.Range(0, ElementosSorteaveis.Length)]);

            DesenharTrilha();
            CriarMarcadores();
        }

        private void DesenharTrilha()
        {
            if (pontos == null || pontos.Count < 2)
                return;

            // Chão pixel art (grama + trilha de terra) gerado a partir dos pontos do caminho.
            if (transform.Find("ChaoPixelArt") == null)
            {
                var chao = new GameObject("ChaoPixelArt");
                chao.transform.SetParent(transform, false);
                chao.transform.position = FabricaMapa.CentroDoChao;
                var srChao = chao.AddComponent<SpriteRenderer>();
                srChao.sprite = FabricaMapa.CriarChao(pontos, ElementoDoMapa);
                srChao.sortingOrder = -10;
            }

            if (!usarLinhaSimples)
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

        private void AplicarElementoDoMapa(Elemento elemento)
        {
            bool temElemento = elemento != Elemento.Neutro;
            elementoInimigosMapa = elemento;
            elementoBossMapa = elemento;
            elementosPorOnda = null;
            inimigosPossuemElemento = temElemento;
            bossPossuiElemento = temElemento;
        }

        private void Start()
        {
            // Start roda depois que a HUD já escuta a central, então o aviso aparece no log.
            var tema = FabricaMapa.ObterTema(ElementoDoMapa);
            string inimigos = inimigosPossuemElemento ? $"inimigos de {ElementoDoMapa.ObterNome()}" : "inimigos sem elemento";
            CentralDeAvisos.PublicarLog($"[Mapa] {tema.Nome}: {inimigos}");
        }

        private void CriarMarcadores()
        {
            if (pontos == null || pontos.Count < 2)
                return;

            var portal = CriarMarcador("PortalSpawn", pontos[0], FabricaMapa.Portal, 2.05f);
            if (portal != null && portal.GetComponent<AnimacaoPortal>() == null)
                portal.AddComponent<AnimacaoPortal>();

            CriarMarcador("BaseDefesa", pontos[pontos.Count - 1], FabricaMapa.Base, 1.8f);
        }

        private GameObject CriarMarcador(string nome, Vector3 posicao, Sprite sprite, float escala)
        {
            Transform existente = transform.Find(nome);
            if (existente != null)
                return existente.gameObject;

            var obj = new GameObject(nome);
            obj.transform.SetParent(transform, false);
            obj.transform.position = posicao;
            obj.transform.localScale = new Vector3(escala, escala, 1f);

            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = Color.white;
            sr.sortingOrder = 3;
            return obj;
        }
    }
}
