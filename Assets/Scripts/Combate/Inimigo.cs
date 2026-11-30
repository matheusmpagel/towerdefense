using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Visual;

namespace TowerDefense.Combate
{
    /// <summary>
    /// Inimigo (representado por um círculo), configurável via Prefab ([SerializeField]).
    /// Percorre o caminho e publica acontecimentos na CentralDeAvisos ao receber dano, morrer ou alcançar a base.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(CircleCollider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class Inimigo : MonoBehaviour
    {
        [Header("Identidade e Visual")]
        [SerializeField] private string nomeInimigo = "Inimigo Básico";
        [SerializeField] private Color corVisual = new Color(0.90f, 0.25f, 0.28f, 1f);
        [SerializeField] private float tamanhoVisual = 0.68f;

        [Header("Atributos")]
        [SerializeField] private int vidaMaxima = 40;
        [SerializeField] private float velocidade = 2.4f;
        [SerializeField] private int recompensaOuro = 15;
        [SerializeField] private int danoNaBase = 1;

        private int _vidaMaximaEfetiva;
        private int _vidaAtual;
        private float _velocidadeEfetiva;
        private bool _encerrado;
        private bool _jogoAtivo = true;
        private IReadOnlyList<Vector3> _pontosCaminho;
        private int _indicePontoAtual;
        private float _distanciaPercorrida;

        private SpriteRenderer _renderer;
        private Transform _barraVidaPreenchimento;

        public string NomeInimigo => nomeInimigo;
        public int VidaMaxima => vidaMaxima;
        public float Velocidade => velocidade;
        public int RecompensaOuro => recompensaOuro;
        public int DanoNaBase => danoNaBase;
        public bool EstaVivo => !_encerrado && _vidaAtual > 0;
        public float ProgressoNoCaminho => _distanciaPercorrida;

        private void Awake()
        {
            transform.localScale = new Vector3(tamanhoVisual, tamanhoVisual, 1f);

            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer.sprite == null)
                _renderer.sprite = FabricaSprites.Circulo;
            _renderer.color = corVisual;
            _renderer.sortingOrder = 10;

            var col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.45f;

            var rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.simulated = true;

            CriarBarraDeVidaSeNecessario();
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
        }

        /// <summary>
        /// Inicializa o inimigo no caminho usando os atributos definidos no Prefab,
        /// com bônus opcionais para escalonamento de ondas.
        /// </summary>
        public void Inicializar(IReadOnlyList<Vector3> pontosCaminho, int bonusVida = 0, float bonusVelocidade = 0f)
        {
            _pontosCaminho = pontosCaminho;
            _vidaMaximaEfetiva = Mathf.Max(1, vidaMaxima + bonusVida);
            _vidaAtual = _vidaMaximaEfetiva;
            _velocidadeEfetiva = Mathf.Max(0.1f, velocidade + bonusVelocidade);
            _indicePontoAtual = 1;
            _distanciaPercorrida = 0f;
            _encerrado = false;
            _jogoAtivo = true;

            if (_pontosCaminho != null && _pontosCaminho.Count > 0)
                transform.position = _pontosCaminho[0];

            AtualizarBarraDeVida();
            CentralDeAvisos.AvisarInimigoSpawnado(this);
        }

        private void Update()
        {
            if (_encerrado || !_jogoAtivo || _pontosCaminho == null || _indicePontoAtual >= _pontosCaminho.Count)
                return;

            Vector3 destino = _pontosCaminho[_indicePontoAtual];
            float passo = _velocidadeEfetiva * Time.deltaTime;
            Vector3 novaPosicao = Vector3.MoveTowards(transform.position, destino, passo);

            _distanciaPercorrida += Vector3.Distance(transform.position, novaPosicao);
            transform.position = novaPosicao;

            if (Vector3.SqrMagnitude(transform.position - destino) <= 0.0004f)
            {
                _indicePontoAtual++;
                if (_indicePontoAtual >= _pontosCaminho.Count)
                {
                    ChegarNaBase();
                }
            }
        }

        public void ReceberDano(int dano)
        {
            if (_encerrado || dano <= 0)
                return;

            _vidaAtual = Mathf.Max(0, _vidaAtual - dano);
            AtualizarBarraDeVida();
            CentralDeAvisos.AvisarInimigoRecebeuDano(this, dano, _vidaAtual);

            if (_vidaAtual <= 0)
            {
                Morrer();
            }
        }

        private void Morrer()
        {
            if (_encerrado) return;
            _encerrado = true;
            CentralDeAvisos.AvisarInimigoMorreu(this, recompensaOuro);
            Destroy(gameObject);
        }

        private void ChegarNaBase()
        {
            if (_encerrado) return;
            _encerrado = true;
            CentralDeAvisos.AvisarInimigoChegouNaBase(this, danoNaBase);
            Destroy(gameObject);
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            _jogoAtivo = false;
        }

        private void CriarBarraDeVidaSeNecessario()
        {
            Transform existente = transform.Find("BarraVidaFundo/BarraVidaPreenchimento");
            if (existente != null)
            {
                _barraVidaPreenchimento = existente;
                return;
            }

            var fundoObj = new GameObject("BarraVidaFundo");
            fundoObj.transform.SetParent(transform, false);
            fundoObj.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            fundoObj.transform.localScale = new Vector3(0.9f, 0.14f, 1f);
            var fundoSr = fundoObj.AddComponent<SpriteRenderer>();
            fundoSr.sprite = FabricaSprites.Quadrado;
            fundoSr.color = new Color(0.12f, 0.12f, 0.14f, 0.9f);
            fundoSr.sortingOrder = 15;

            var barraObj = new GameObject("BarraVidaPreenchimento");
            barraObj.transform.SetParent(fundoObj.transform, false);
            barraObj.transform.localPosition = Vector3.zero;
            barraObj.transform.localScale = Vector3.one;
            var barraSr = barraObj.AddComponent<SpriteRenderer>();
            barraSr.sprite = FabricaSprites.Quadrado;
            barraSr.color = new Color(0.24f, 0.85f, 0.42f, 1f);
            barraSr.sortingOrder = 16;

            _barraVidaPreenchimento = barraObj.transform;
        }

        private void AtualizarBarraDeVida()
        {
            if (_barraVidaPreenchimento == null || _vidaMaximaEfetiva <= 0)
                return;

            float fracao = Mathf.Clamp01((float)_vidaAtual / _vidaMaximaEfetiva);
            _barraVidaPreenchimento.localScale = new Vector3(fracao, 1f, 1f);
            _barraVidaPreenchimento.localPosition = new Vector3((fracao - 1f) * 0.5f, 0f, 0f);
        }
    }
}
