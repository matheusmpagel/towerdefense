using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Visual;

namespace TowerDefense.Combate
{
    /// <summary>
    /// Projétil ou Corte de Espada disparado pela torre.
    /// Escuta eventos de morte/chegada do alvo para se encerrar de forma limpa se o alvo sumir no trajeto.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class Projetil : MonoBehaviour
    {
        [Header("Visual")]
        [SerializeField] private Color corVisual = new Color(1.0f, 0.88f, 0.25f, 1f);
        [SerializeField] private bool estiloCorteEspada = false;
        [SerializeField] private float escalaInicial = 0.24f;
        [SerializeField] private float escalaFinal = 0.24f;

        private Inimigo _alvo;
        private int _dano;
        private float _velocidade;
        private float _distanciaInicial;
        private bool _encerrado;
        private bool _temElemento;
        private Elemento _elemento;
        private bool _temElementoSecundario;
        private Elemento _elementoSecundario;
        private bool _curarAlvo;

        private void Awake()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr.sprite == null)
                sr.sprite = estiloCorteEspada ? FabricaSprites.CorteEspada : FabricaSprites.Circulo;
            sr.color = corVisual;
            sr.sortingOrder = 12;

            transform.localScale = new Vector3(escalaInicial, escalaInicial, 1f);
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnInimigoMorreu += AoInimigoMorreu;
            CentralDeAvisos.OnInimigoChegouNaBase += AoInimigoChegouNaBase;
            CentralDeAvisos.OnInimigoRemovidoSemDano += AoInimigoRemovidoSemDano;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnInimigoMorreu -= AoInimigoMorreu;
            CentralDeAvisos.OnInimigoChegouNaBase -= AoInimigoChegouNaBase;
            CentralDeAvisos.OnInimigoRemovidoSemDano -= AoInimigoRemovidoSemDano;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
        }

        public void Configurar(Inimigo alvo, int dano, float velocidade, Elemento? elemento = null,
            bool temElementoSecundario = false, Elemento elementoSecundario = Elemento.Neutro,
            bool curarAlvo = false)
        {
            _alvo = alvo;
            _dano = dano;
            _velocidade = velocidade;
            _temElemento = elemento.HasValue;
            _elemento = elemento ?? Elemento.Neutro;
            _temElementoSecundario = _temElemento && temElementoSecundario;
            _elementoSecundario = elementoSecundario;
            _curarAlvo = curarAlvo;
            _encerrado = false;

            if (_curarAlvo)
            {
                var sr = GetComponent<SpriteRenderer>();
                if (sr != null)
                    sr.color = new Color(0.45f, 1.0f, 0.52f, 1f);
            }

            if (_alvo != null)
            {
                _distanciaInicial = Mathf.Max(0.1f, Vector3.Distance(transform.position, _alvo.transform.position));
                AtualizarRotacao(_alvo.transform.position - transform.position);
            }
        }

        private void Update()
        {
            if (_encerrado) return;

            if (_alvo == null || !_alvo.EstaVivo)
            {
                Encerrar();
                return;
            }

            Vector3 destino = _alvo.transform.position;
            Vector3 direcao = destino - transform.position;
            AtualizarRotacao(direcao);

            transform.position = Vector3.MoveTowards(transform.position, destino, _velocidade * Time.deltaTime);

            if (estiloCorteEspada && _distanciaInicial > 0.01f)
            {
                float distAtual = Vector3.Distance(transform.position, destino);
                float progresso = Mathf.Clamp01(1f - (distAtual / _distanciaInicial));
                float escala = Mathf.Lerp(escalaInicial, escalaFinal, progresso);
                transform.localScale = new Vector3(escala, escala, 1f);
            }

            if (Vector3.SqrMagnitude(transform.position - destino) <= 0.06f)
            {
                if (_curarAlvo)
                    _alvo.CurarValorFixo(_dano);
                else if (_temElemento)
                    _alvo.ReceberDano(_dano, _elemento, _temElementoSecundario, _elementoSecundario);
                else
                    _alvo.ReceberDano(_dano);
                Encerrar();
            }
        }

        private void AtualizarRotacao(Vector3 direcao)
        {
            if (!estiloCorteEspada || direcao.sqrMagnitude <= 0.0001f)
                return;

            float angulo = Mathf.Atan2(direcao.y, direcao.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angulo);
        }

        private void AoInimigoMorreu(Inimigo inimigo, int recompensa)
        {
            if (inimigo == _alvo)
                Encerrar();
        }

        private void AoInimigoChegouNaBase(Inimigo inimigo, int danoNaBase)
        {
            if (inimigo == _alvo)
                Encerrar();
        }

        private void AoInimigoRemovidoSemDano(Inimigo inimigo)
        {
            if (inimigo == _alvo)
                Encerrar();
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            Encerrar();
        }

        private void Encerrar()
        {
            if (_encerrado) return;
            _encerrado = true;
            Destroy(gameObject);
        }
    }
}
