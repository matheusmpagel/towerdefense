using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Core;
using TowerDefense.Visual;

namespace TowerDefense.Mapa
{
    /// <summary>
    /// Define o trajeto dos inimigos, gerencia o tema visual atual da fase (suportando trocas dinâmicas
    /// nas transições de onda 10 e fase secreta) e fornece elementos dos inimigos e Boss conforme a parte ativa.
    /// </summary>
    public class Caminho : MonoBehaviour
    {
        [Header("Visual")]
        [Tooltip("Desenha também a trilha antiga (linha cinza) por cima do chão pixel art.")]
        [SerializeField] private bool usarLinhaSimples = false;

        /// <summary>Trajeto padrão (usado também nas miniaturas da seleção de fases).</summary>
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

        private DefinicaoFase _faseAtual;
        private ParteDaFase _parteAtiva;
        private SpriteRenderer _rendererChao;

        public IReadOnlyList<Vector3> Pontos => pontos;
        public DefinicaoFase FaseAtual => _faseAtual;
        public ParteDaFase ParteAtiva => _parteAtiva;
        public TemaMapa TemaAtual => _parteAtiva != null ? _parteAtiva.TemaVisual : TemaMapa.CamposVerdes;

        /// <summary>
        /// Sorteia o elemento de um inimigo de acordo com a distribuição ponderada da parte ativa da fase
        /// (ou retorna null na Fase 1, onde inimigos não possuem elemento).
        /// </summary>
        public Elemento? ObterElementoInimigo(int numeroOnda)
        {
            if (_parteAtiva == null)
                return null;

            return _parteAtiva.SortearElementoInimigo();
        }

        /// <summary>
        /// Retorna o elemento do Boss conforme a parte ativa da fase (ou null na Fase 1).
        /// </summary>
        public Elemento? ObterElementoBoss()
        {
            if (_parteAtiva == null)
                return null;

            return _parteAtiva.ObterElementoBoss();
        }

        private void Awake()
        {
            _faseAtual = SelecaoDeMapa.DefinicaoAtual;
            _parteAtiva = _faseAtual != null ? _faseAtual.Parte1 : ConfiguracaoDeFases.ObterFase(1).Parte1;

            DesenharTrilha();
            CriarMarcadores();
        }

        private void Start()
        {
            string nomeParte = _parteAtiva != null ? _parteAtiva.NomeExibido : "Colinas Uivantes";
            string dif = SelecaoDeMapa.DificuldadeEscolhida.ObterNome();
            CentralDeAvisos.PublicarLog($"[Fase {_faseAtual.Numero}] {nomeParte} | Dificuldade: {dif}");

            if (_parteAtiva != null)
                CentralDeAvisos.AvisarBannerFase(_parteAtiva.NomeExibido, _parteAtiva.CorTitulo);
        }

        /// <summary>
        /// Troca dinamicamente a parte ativa da fase e atualiza imediatamente o chão pixel art do mapa.
        /// Chamado no pico da transição branca (Onda 10 ou Fase Secreta após Onda 15).
        /// </summary>
        public void AplicarParteDaFase(ParteDaFase novaParte)
        {
            if (novaParte == null)
                return;

            _parteAtiva = novaParte;
            AtualizarChaoVisual();

            var cam = Camera.main;
            if (cam != null)
            {
                cam.backgroundColor = novaParte.TemaVisual == TemaMapa.Espaco
                    ? Color.black
                    : new Color(0.09f, 0.11f, 0.15f, 1f);
            }
        }

        private void DesenharTrilha()
        {
            if (pontos == null || pontos.Count < 2)
                return;

            Transform existente = transform.Find("ChaoPixelArt");
            if (existente == null)
            {
                var chao = new GameObject("ChaoPixelArt");
                chao.transform.SetParent(transform, false);
                chao.transform.position = FabricaMapa.CentroDoChao;
                _rendererChao = chao.AddComponent<SpriteRenderer>();
                _rendererChao.sortingOrder = -10;
            }
            else
            {
                _rendererChao = existente.GetComponent<SpriteRenderer>();
            }

            AtualizarChaoVisual();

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

        private void AtualizarChaoVisual()
        {
            if (_rendererChao != null && pontos != null && pontos.Count >= 2)
                _rendererChao.sprite = FabricaMapa.CriarChao(pontos, TemaAtual);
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
