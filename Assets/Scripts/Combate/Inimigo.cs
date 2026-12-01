using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TowerDefense.Core;
using TowerDefense.Mapa;
using TowerDefense.Visual;

namespace TowerDefense.Combate
{
    /// <summary>
    /// Inimigo (representado por um círculo), configurável via Prefab ([SerializeField]).
    /// Suporta:
    /// - 2 rolagens independentes de modificadores (10% cada -> 1..5), com stacking e visual dedicado;
    /// - Modo reverso (invocado na base pelo Boss Invocador para curar 5% ao alcançá-lo);
    /// - Modo Boss (bola preta grande com rótulo "Mago" ou "Invocador", 20x vida, 30% velocidade e habilidades especiais).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(CircleCollider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class Inimigo : MonoBehaviour
    {
        private const float ChanceModificadorPorRolagem = 0.10f;
        private const float EscalaModificadorDuplicado = 1.42f;
        private const float EscalaCriaturaForte = 1.22f;
        private const float EscalaBoss = 1.55f;

        private const float RaioExplosaoPadrao = 2.6f;
        private const float DuracaoStunExplosaoPorStack = 2.0f;

        private const float IntervaloHabilidadeBoss = 15.0f;
        private const float RaioAreaMago = 5.5f;
        private const float DuracaoStunAreaMago = 3.0f;
        private const float DuracaoStunRaioMago = 20.0f;
        private const float DuracaoCargaAtaqueMortal = 8.0f;
        private const float DuracaoStunBossQte = 5.0f;
        private const float PorcentagemCuraInimigoReverso = 0.05f;

        [Header("Identidade e Visual")]
        [SerializeField] private string nomeInimigo = "Inimigo Básico";
        [SerializeField] private Color corVisual = new Color(0.90f, 0.25f, 0.28f, 1f);
        [SerializeField] private float tamanhoVisual = 0.68f;

        [Header("Atributos")]
        [SerializeField] private int vidaMaxima = 40;
        [SerializeField] private float velocidade = 2.4f;
        [SerializeField] private int recompensaOuro = 30;
        [SerializeField] private int danoNaBase = 1;

        private ModificadorInimigo _modificador1 = ModificadorInimigo.Nenhum;
        private ModificadorInimigo _modificador2 = ModificadorInimigo.Nenhum;
        private TipoBoss _tipoBoss = TipoBoss.Nenhum;
        private bool _ehCriaturaForte;
        private bool _temElemento;
        private Elemento _elemento;

        private int _vidaMaximaEfetiva;
        private int _vidaAtual;
        private int _recompensaOuroEfetiva;
        private int _danoNaBaseEfetivo;
        private float _velocidadeBaseEfetiva;
        private float _acumuladorCura;
        private float _fatorLentidao = 1f;
        private float _lentidaoAte;
        private bool _encerrado;
        private bool _jogoAtivo = true;

        private IReadOnlyList<Vector3> _pontosCaminho;
        private float _comprimentoTotalCaminho;
        private int _indicePontoAtual;
        private float _distanciaPercorrida;

        // Caminho reverso (invocado na base pelo Boss Invocador)
        private bool _direcaoReversa;
        private Inimigo _bossAlvoCura;

        // Estado específico de Boss
        private float _tempoProximaHabilidadeBoss;
        private float _proximoLimiarRaioStun;
        private bool _ataqueDeletarJaDisparado;
        private bool _carregandoAtaqueMortal;
        private float _tempoProximoPulsoEnergia;
        private float _atordoadoAte;

        private SpriteRenderer _renderer;
        private SpriteRenderer _rendererSimboloElemento;
        private Transform _barraVidaPreenchimento;
        private GameObject _indicadorStunBoss;

        public string NomeInimigo => nomeInimigo;
        public int VidaMaxima => vidaMaxima;
        public int VidaMaximaEfetiva => _vidaMaximaEfetiva;
        public float Velocidade => velocidade;
        public int VidaAtual => _vidaAtual;
        public int RecompensaOuro => _recompensaOuroEfetiva > 0 ? _recompensaOuroEfetiva : recompensaOuro;
        public int DanoNaBase => _danoNaBaseEfetivo > 0 ? _danoNaBaseEfetivo : danoNaBase;
        public bool EstaVivo => !_encerrado && _vidaAtual > 0;
        public bool EhBoss => _tipoBoss != TipoBoss.Nenhum;
        public bool InvulneravelPorQte => EhBoss && _carregandoAtaqueMortal;
        public bool EhCriaturaForte => _ehCriaturaForte;
        public bool DerrotaImediataNaBase => EhBoss || _ehCriaturaForte;
        public bool TemElemento => _temElemento;
        public Elemento ElementoAtual => _elemento;
        public TipoBoss TipoBossAtual => _tipoBoss;
        public float ProgressoNoCaminho => _distanciaPercorrida;
        public int IndicePontoAtual => _indicePontoAtual;
        public ModificadorInimigo Modificador1 => _modificador1;
        public ModificadorInimigo Modificador2 => _modificador2;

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
            CentralDeAvisos.OnQteConcluido += AoQteConcluido;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
            CentralDeAvisos.OnQteConcluido -= AoQteConcluido;
        }

        /// <summary>
        /// Realiza a rolagem de modificadores:
        /// - 1ª rolagem usa a chance da fase/parte atual (0% na Fase 1, até 100% na fase secreta).
        /// - 2ª rolagem SEMPRE mantém 10% fixo (e só ocorre se a 1ª rolagem ativou um modificador).
        /// </summary>
        public static void SortearModificadores(out ModificadorInimigo mod1, out ModificadorInimigo mod2,
            float chancePrimeiraRolagem = ChanceModificadorPorRolagem)
        {
            mod1 = ModificadorInimigo.Nenhum;
            mod2 = ModificadorInimigo.Nenhum;

            if (chancePrimeiraRolagem <= 0f)
                return;

            if (Random.value < chancePrimeiraRolagem)
            {
                mod1 = (ModificadorInimigo)Random.Range(1, 6);
                if (Random.value < ConfiguracaoDeFases.ChanceSegundaRolagemModificador)
                    mod2 = (ModificadorInimigo)Random.Range(1, 6);
            }
        }

        public int ContarModificador(ModificadorInimigo tipo)
        {
            if (tipo == ModificadorInimigo.Nenhum)
                return 0;

            int total = 0;
            if (_modificador1 == tipo) total++;
            if (_modificador2 == tipo) total++;
            return total;
        }

        /// <summary>
        /// Inicializa o inimigo no caminho usando os atributos definidos no Prefab,
        /// aplicando chance de modificador da fase, opção de Elite garantido e multiplicador de vida (fase + dificuldade).
        /// </summary>
        public void Inicializar(IReadOnlyList<Vector3> pontosCaminho, int bonusVida = 0, float bonusVelocidade = 0f,
            bool sortearModificadores = true, Elemento? elemento = null,
            float chanceModificador1 = ChanceModificadorPorRolagem,
            bool forcarElite = false, float chanceModificadorElite = 0f,
            float multiplicadorVidaFase = 1f)
        {
            _tipoBoss = TipoBoss.Nenhum;
            _ehCriaturaForte = false;
            _direcaoReversa = false;
            _bossAlvoCura = null;
            _recompensaOuroEfetiva = recompensaOuro;
            _danoNaBaseEfetivo = danoNaBase;

            ConfigurarBaseComModificadores(pontosCaminho, bonusVida, bonusVelocidade, sortearModificadores,
                chanceModificador1, forcarElite, chanceModificadorElite, multiplicadorVidaFase);
            _indicePontoAtual = 1;
            _distanciaPercorrida = 0f;

            if (_pontosCaminho != null && _pontosCaminho.Count > 0)
                transform.position = _pontosCaminho[0];

            AplicarVisualModificadores();
            ConfigurarElemento(elemento);
            AtualizarBarraDeVida();
            CentralDeAvisos.AvisarInimigoSpawnado(this);

            PublicarLogModificadorSeEspecial();
        }

        /// <summary>
        /// Inicializa um inimigo normal (sem modificadores) gerado por um Clonador,
        /// continuando do ponto exato em que o Clonador morreu.
        /// (vidaFixa já deriva da vida efetiva do Clonador, herdando a dificuldade.)
        /// </summary>
        public void InicializarComoClone(IReadOnlyList<Vector3> pontosCaminho, Vector3 posicaoSpawn,
            int vidaFixa, float bonusVelocidade, int indicePontoInicial, float distanciaInicial,
            Elemento? elemento = null)
        {
            _tipoBoss = TipoBoss.Nenhum;
            _ehCriaturaForte = false;
            _direcaoReversa = false;
            _bossAlvoCura = null;
            _recompensaOuroEfetiva = recompensaOuro;
            _danoNaBaseEfetivo = danoNaBase;
            _pontosCaminho = pontosCaminho;
            _comprimentoTotalCaminho = CalcularComprimentoCaminho(pontosCaminho);
            _modificador1 = ModificadorInimigo.Nenhum;
            _modificador2 = ModificadorInimigo.Nenhum;

            _vidaMaximaEfetiva = Mathf.Max(1, vidaFixa);
            _vidaAtual = _vidaMaximaEfetiva;
            _velocidadeBaseEfetiva = Mathf.Max(0.1f, velocidade + bonusVelocidade);
            _acumuladorCura = 0f;
            _indicePontoAtual = _pontosCaminho != null && _pontosCaminho.Count > 1
                ? Mathf.Clamp(indicePontoInicial, 1, _pontosCaminho.Count - 1)
                : 1;
            _distanciaPercorrida = Mathf.Max(0f, distanciaInicial);
            _encerrado = false;
            _jogoAtivo = true;

            transform.position = posicaoSpawn;

            AplicarVisualModificadores();
            ConfigurarElemento(elemento);
            AtualizarBarraDeVida();
            CentralDeAvisos.AvisarInimigoSpawnado(this);
        }

        /// <summary>
        /// Inicializa um inimigo invocado pelo Boss Invocador:
        /// - direcaoReversa = false: sai à frente do Boss indo para a base;
        /// - direcaoReversa = true: nasce na base fazendo o caminho contrário até o Boss (cura 5% se alcançá-lo).
        /// </summary>
        public void InicializarInvocadoPorBoss(IReadOnlyList<Vector3> pontosCaminho, Vector3 posicaoSpawn,
            int bonusVida, float bonusVelocidade, int indicePontoInicial, float distanciaInicial,
            bool direcaoReversa, Inimigo bossAlvo, Elemento? elemento = null,
            float chanceModificador1 = ChanceModificadorPorRolagem, float multiplicadorVidaFase = 1f)
        {
            _tipoBoss = TipoBoss.Nenhum;
            _ehCriaturaForte = false;
            _direcaoReversa = direcaoReversa;
            _bossAlvoCura = direcaoReversa ? bossAlvo : null;
            _recompensaOuroEfetiva = recompensaOuro;
            _danoNaBaseEfetivo = danoNaBase;

            ConfigurarBaseComModificadores(pontosCaminho, bonusVida, bonusVelocidade,
                sortearModificadores: chanceModificador1 > 0f,
                chanceModificador1: chanceModificador1,
                forcarElite: false, chanceModificadorElite: 0f,
                multiplicadorVidaFase: multiplicadorVidaFase);

            if (_pontosCaminho != null && _pontosCaminho.Count > 1)
            {
                _indicePontoAtual = direcaoReversa
                    ? Mathf.Clamp(indicePontoInicial, 0, _pontosCaminho.Count - 2)
                    : Mathf.Clamp(indicePontoInicial, 1, _pontosCaminho.Count - 1);
            }
            else
            {
                _indicePontoAtual = 0;
            }

            _distanciaPercorrida = Mathf.Max(0f, distanciaInicial);
            transform.position = posicaoSpawn;

            AplicarVisualModificadores();
            ConfigurarElemento(elemento);
            if (_direcaoReversa)
                CriarAuraInimigoReverso();

            AtualizarBarraDeVida();
            CentralDeAvisos.AvisarInimigoSpawnado(this);
        }

        /// <summary>
        /// Inicializa a criatura muito forte invocada pelo Boss Invocador caso o jogador falhe o QTE:
        /// 10x a vida normal da onda (escalada pela fase e dificuldade), 40% menos velocidade (0.60x) e derrota imediata ao alcançar a base.
        /// </summary>
        public void InicializarComoCriaturaForte(IReadOnlyList<Vector3> pontosCaminho, Vector3 posicaoSpawn,
            int bonusVida, float bonusVelocidade, int indicePontoInicial, float distanciaInicial,
            Elemento? elemento = null, float multiplicadorVidaFase = 1f)
        {
            _tipoBoss = TipoBoss.Nenhum;
            _ehCriaturaForte = true;
            _direcaoReversa = false;
            _bossAlvoCura = null;
            _modificador1 = ModificadorInimigo.Nenhum;
            _modificador2 = ModificadorInimigo.Nenhum;

            _pontosCaminho = pontosCaminho;
            _comprimentoTotalCaminho = CalcularComprimentoCaminho(pontosCaminho);

            float multTotal = Mathf.Max(0.1f, multiplicadorVidaFase) * SelecaoDeMapa.MultiplicadorVidaDificuldade;
            int vidaBaseNormal = Mathf.Max(1, Mathf.RoundToInt((vidaMaxima + bonusVida) * multTotal));
            _vidaMaximaEfetiva = Mathf.Max(1, vidaBaseNormal * 10);
            _vidaAtual = _vidaMaximaEfetiva;
            _velocidadeBaseEfetiva = Mathf.Max(0.1f, velocidade + bonusVelocidade) * 0.60f;
            _recompensaOuroEfetiva = 60;
            _danoNaBaseEfetivo = 3;
            _acumuladorCura = 0f;

            _indicePontoAtual = _pontosCaminho != null && _pontosCaminho.Count > 1
                ? Mathf.Clamp(indicePontoInicial, 1, _pontosCaminho.Count - 1)
                : 1;
            _distanciaPercorrida = Mathf.Max(0f, distanciaInicial);
            _encerrado = false;
            _jogoAtivo = true;

            transform.position = posicaoSpawn;

            if (_renderer == null)
                _renderer = GetComponent<SpriteRenderer>();
            transform.localScale = new Vector3(EscalaCriaturaForte, EscalaCriaturaForte, 1f);
            _renderer.sprite = FabricaSprites.Circulo;
            _renderer.color = new Color(0.06f, 0.42f, 0.22f, 1f);
            _renderer.sortingOrder = 11;

            var auraObj = new GameObject("AuraCriaturaForte");
            auraObj.transform.SetParent(transform, false);
            auraObj.transform.localPosition = Vector3.zero;
            auraObj.transform.localScale = new Vector3(0.56f, 0.56f, 1f);
            var auraSr = auraObj.AddComponent<SpriteRenderer>();
            auraSr.sprite = FabricaSprites.AnelAlcance;
            auraSr.color = new Color(0.24f, 1.0f, 0.45f, 0.90f);
            auraSr.sortingOrder = 12;

            ConfigurarElemento(elemento);
            AtualizarBarraDeVida();
            CentralDeAvisos.AvisarInimigoSpawnado(this);
        }

        /// <summary>
        /// Inicializa este inimigo como o BOSS da onda final (bola preta grande, 20x vida escalada
        /// pela fase e dificuldade, 30% velocidade e derrota imediata ao alcançar a base).
        /// </summary>
        public void InicializarComoBoss(IReadOnlyList<Vector3> pontosCaminho, TipoBoss tipoBoss,
            int bonusVida, float bonusVelocidade, Elemento? elemento = null, float multiplicadorVidaFase = 1f)
        {
            _tipoBoss = tipoBoss;
            _ehCriaturaForte = false;
            _direcaoReversa = false;
            _bossAlvoCura = null;
            _modificador1 = ModificadorInimigo.Nenhum;
            _modificador2 = ModificadorInimigo.Nenhum;

            _pontosCaminho = pontosCaminho;
            _comprimentoTotalCaminho = CalcularComprimentoCaminho(pontosCaminho);

            float multTotal = Mathf.Max(0.1f, multiplicadorVidaFase) * SelecaoDeMapa.MultiplicadorVidaDificuldade;
            int vidaBaseNormal = Mathf.Max(1, Mathf.RoundToInt((vidaMaxima + bonusVida) * multTotal));
            _vidaMaximaEfetiva = Mathf.Max(1, vidaBaseNormal * 20);
            _vidaAtual = _vidaMaximaEfetiva;
            _velocidadeBaseEfetiva = Mathf.Max(0.1f, velocidade + bonusVelocidade) * 0.30f;
            _recompensaOuroEfetiva = 150;
            _danoNaBaseEfetivo = 10;
            _acumuladorCura = 0f;

            _indicePontoAtual = 1;
            _distanciaPercorrida = 0f;
            _encerrado = false;
            _jogoAtivo = true;

            _tempoProximaHabilidadeBoss = IntervaloHabilidadeBoss;
            _proximoLimiarRaioStun = 0.75f;
            _ataqueDeletarJaDisparado = false;
            _carregandoAtaqueMortal = false;
            _tempoProximoPulsoEnergia = 0f;
            _atordoadoAte = 0f;

            if (_pontosCaminho != null && _pontosCaminho.Count > 0)
                transform.position = _pontosCaminho[0];

            AplicarVisualBoss(tipoBoss);
            ConfigurarElemento(elemento);
            AtualizarBarraDeVida();
            CentralDeAvisos.AvisarInimigoSpawnado(this);
            string infoElem = _temElemento ? $" | Elemento: {_elemento.ObterNome()}" : string.Empty;
            CentralDeAvisos.PublicarLog($"[BOSS] Boss {tipoBoss.ObterNome()} apareceu! (Vida: {_vidaMaximaEfetiva}{infoElem})");
        }

        public void CurarPorcentagem(float fracaoVidaMaxima)
        {
            if (_encerrado || _vidaAtual <= 0 || fracaoVidaMaxima <= 0f)
                return;

            int cura = Mathf.Max(1, Mathf.RoundToInt(_vidaMaximaEfetiva * fracaoVidaMaxima));
            _vidaAtual = Mathf.Min(_vidaMaximaEfetiva, _vidaAtual + cura);
            AtualizarBarraDeVida();
            CriarEfeitoOndaVisual(transform.position, 1.35f, new Color(0.24f, 0.94f, 0.50f, 0.85f), 0.32f);
        }

        private void ConfigurarBaseComModificadores(IReadOnlyList<Vector3> pontosCaminho, int bonusVida, float bonusVelocidade,
            bool sortearModificadores, float chanceModificador1 = ChanceModificadorPorRolagem,
            bool forcarElite = false, float chanceModificadorElite = 0f, float multiplicadorVidaFase = 1f)
        {
            _pontosCaminho = pontosCaminho;
            _comprimentoTotalCaminho = CalcularComprimentoCaminho(pontosCaminho);

            if (forcarElite)
            {
                _modificador1 = ModificadorInimigo.Elite;
                _modificador2 = (chanceModificadorElite > 0f && Random.value < chanceModificadorElite)
                    ? (ModificadorInimigo)Random.Range(1, 6)
                    : ModificadorInimigo.Nenhum;
            }
            else if (sortearModificadores && chanceModificador1 > 0f)
            {
                SortearModificadores(out _modificador1, out _modificador2, chanceModificador1);
            }
            else
            {
                _modificador1 = ModificadorInimigo.Nenhum;
                _modificador2 = ModificadorInimigo.Nenhum;
            }

            float multTotal = Mathf.Max(0.1f, multiplicadorVidaFase) * SelecaoDeMapa.MultiplicadorVidaDificuldade;
            int vidaBase = Mathf.Max(1, Mathf.RoundToInt((vidaMaxima + bonusVida) * multTotal));
            int stacksElite = ContarModificador(ModificadorInimigo.Elite);
            float multVelocidadeElite = 1f;

            if (stacksElite == 1)
            {
                _vidaMaximaEfetiva = Mathf.Max(1, vidaBase * 2);
                multVelocidadeElite = 0.70f; // ~30% mais lento
            }
            else if (stacksElite >= 2)
            {
                _vidaMaximaEfetiva = Mathf.Max(1, vidaBase * 4);
                multVelocidadeElite = 0.50f; // ~50% mais lento
            }
            else
            {
                _vidaMaximaEfetiva = vidaBase;
            }

            _vidaAtual = _vidaMaximaEfetiva;
            _velocidadeBaseEfetiva = Mathf.Max(0.1f, velocidade + bonusVelocidade) * multVelocidadeElite;
            _acumuladorCura = 0f;
            _encerrado = false;
            _jogoAtivo = true;
        }

        private void PublicarLogModificadorSeEspecial()
        {
            if (_modificador1 == ModificadorInimigo.Nenhum)
                return;

            string descricaoMods = _modificador2 != ModificadorInimigo.Nenhum
                ? $"{_modificador1.ObterNome()} + {_modificador2.ObterNome()}"
                : _modificador1.ObterNome();
            CentralDeAvisos.PublicarLog($"[Especial] Inimigo {descricaoMods} entrou na onda!");
        }

        private void AplicarVisualModificadores()
        {
            if (_renderer == null)
                _renderer = GetComponent<SpriteRenderer>();

            bool semMods = _modificador1 == ModificadorInimigo.Nenhum && _modificador2 == ModificadorInimigo.Nenhum;
            bool doisMods = _modificador1 != ModificadorInimigo.Nenhum && _modificador2 != ModificadorInimigo.Nenhum;
            bool doisIguais = doisMods && _modificador1 == _modificador2;

            float escala = doisIguais ? tamanhoVisual * EscalaModificadorDuplicado : tamanhoVisual;
            transform.localScale = new Vector3(escala, escala, 1f);

            if (semMods)
            {
                _renderer.sprite = FabricaSprites.Circulo;
                _renderer.color = ModificadorInimigoExtensoes.CorNormal;
            }
            else if (!doisMods || doisIguais)
            {
                _renderer.sprite = FabricaSprites.Circulo;
                _renderer.color = _modificador1.ObterCor();
            }
            else
            {
                _renderer.sprite = FabricaSprites.ObterCirculoBicolor(_modificador1.ObterCor(), _modificador2.ObterCor());
                _renderer.color = Color.white;
            }
        }

        private void AplicarVisualBoss(TipoBoss tipoBoss)
        {
            if (_renderer == null)
                _renderer = GetComponent<SpriteRenderer>();

            transform.localScale = new Vector3(EscalaBoss, EscalaBoss, 1f);
            _renderer.sprite = FabricaSprites.Circulo;
            _renderer.color = new Color(0.03f, 0.03f, 0.04f, 1f); // Bola preta
            _renderer.sortingOrder = 12;

            // Contorno fino discreto para destacar a bola preta sobre o fundo escuro
            var contornoObj = new GameObject("ContornoBoss");
            contornoObj.transform.SetParent(transform, false);
            contornoObj.transform.localPosition = Vector3.zero;
            contornoObj.transform.localScale = new Vector3(0.51f, 0.51f, 1f);
            var contornoSr = contornoObj.AddComponent<SpriteRenderer>();
            contornoSr.sprite = FabricaSprites.AnelAlcance;
            contornoSr.color = new Color(0.75f, 0.78f, 0.86f, 0.65f);
            contornoSr.sortingOrder = 11;

            // Indicador visual de stun (oculto inicialmente)
            _indicadorStunBoss = new GameObject("IndicadorStunBoss");
            _indicadorStunBoss.transform.SetParent(transform, false);
            _indicadorStunBoss.transform.localPosition = Vector3.zero;
            _indicadorStunBoss.transform.localScale = new Vector3(0.62f, 0.62f, 1f);
            var stunSr = _indicadorStunBoss.AddComponent<SpriteRenderer>();
            stunSr.sprite = FabricaSprites.AnelAlcance;
            stunSr.color = new Color(1.0f, 0.78f, 0.16f, 0.95f);
            stunSr.sortingOrder = 17;
            _indicadorStunBoss.SetActive(false);

            CriarRotuloTextoBoss(tipoBoss.ObterNome());
        }

        private void CriarRotuloTextoBoss(string textoBoss)
        {
            var canvasObj = new GameObject("RotuloBoss");
            canvasObj.transform.SetParent(transform, false);
            canvasObj.transform.localPosition = new Vector3(0f, 0.86f, 0f);

            float fatorCompensacao = 0.012f / Mathf.Max(0.1f, EscalaBoss);
            canvasObj.transform.localScale = new Vector3(fatorCompensacao, fatorCompensacao, 1f);

            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 25;

            var rectCanvas = canvasObj.GetComponent<RectTransform>();
            rectCanvas.sizeDelta = new Vector2(260f, 54f);

            var textoObj = new GameObject("TextoTipoBoss");
            textoObj.transform.SetParent(canvasObj.transform, false);
            var rectTexto = textoObj.AddComponent<RectTransform>();
            rectTexto.anchorMin = Vector2.zero;
            rectTexto.anchorMax = Vector2.one;
            rectTexto.offsetMin = Vector2.zero;
            rectTexto.offsetMax = Vector2.zero;

            var txt = textoObj.AddComponent<Text>();
            Font fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (fonte == null)
                fonte = Font.CreateDynamicFontFromOSFont("Arial", 32);
            txt.font = fonte;
            txt.text = textoBoss;
            txt.fontSize = 34;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            var outline = textoObj.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);
        }

        private void ConfigurarElemento(Elemento? elemento)
        {
            _temElemento = elemento.HasValue;
            _elemento = elemento ?? Elemento.Neutro;
            AtualizarVisualSimboloElemento();
        }

        private void AtualizarVisualSimboloElemento()
        {
            if (!_temElemento)
            {
                if (_rendererSimboloElemento != null)
                    _rendererSimboloElemento.gameObject.SetActive(false);
                return;
            }

            if (_rendererSimboloElemento == null)
            {
                Transform existente = transform.Find("SimboloElemento");
                GameObject obj = existente != null ? existente.gameObject : new GameObject("SimboloElemento");
                obj.transform.SetParent(transform, false);
                obj.transform.localPosition = Vector3.zero;
                obj.transform.localScale = new Vector3(0.62f, 0.62f, 1f);

                _rendererSimboloElemento = obj.GetComponent<SpriteRenderer>();
                if (_rendererSimboloElemento == null)
                    _rendererSimboloElemento = obj.AddComponent<SpriteRenderer>();
                _rendererSimboloElemento.sortingOrder = 14;
            }

            _rendererSimboloElemento.sprite = FabricaSprites.ObterSimboloElemento(_elemento);
            _rendererSimboloElemento.color = Color.white;
            _rendererSimboloElemento.gameObject.SetActive(true);
        }

        private void CriarAuraInimigoReverso()
        {
            var auraObj = new GameObject("AuraCuraBoss");
            auraObj.transform.SetParent(transform, false);
            auraObj.transform.localPosition = Vector3.zero;
            auraObj.transform.localScale = new Vector3(0.64f, 0.64f, 1f);
            var sr = auraObj.AddComponent<SpriteRenderer>();
            sr.sprite = FabricaSprites.AnelAlcance;
            sr.color = new Color(0.24f, 0.96f, 0.66f, 0.72f);
            sr.sortingOrder = 9;
        }

        private void Update()
        {
            if (_encerrado || !_jogoAtivo || _pontosCaminho == null)
                return;

            // Boss: tratamento de stun e carregamento de ataque mortal (Mago)
            if (EhBoss)
            {
                bool atordoado = Time.time < _atordoadoAte;
                if (_indicadorStunBoss != null && _indicadorStunBoss.activeSelf != atordoado)
                    _indicadorStunBoss.SetActive(atordoado);

                if (atordoado)
                    return;

                if (_carregandoAtaqueMortal)
                {
                    AtualizarPulsosCarregamentoMago();
                    return;
                }

                AtualizarHabilidadesBossPeriodicas();
            }

            // Healer: cura 10% (1 stack) ou 20% (2 stacks) da vida máxima por segundo
            int stacksHealer = ContarModificador(ModificadorInimigo.Healer);
            if (stacksHealer > 0)
            {
                if (_vidaAtual < _vidaMaximaEfetiva)
                {
                    float taxaPorSegundo = stacksHealer * 0.10f;
                    _acumuladorCura += _vidaMaximaEfetiva * taxaPorSegundo * Time.deltaTime;
                    if (_acumuladorCura >= 1f)
                    {
                        int cura = Mathf.FloorToInt(_acumuladorCura);
                        _acumuladorCura -= cura;
                        _vidaAtual = Mathf.Min(_vidaMaximaEfetiva, _vidaAtual + cura);
                        AtualizarBarraDeVida();
                    }
                }
                else
                {
                    _acumuladorCura = 0f;
                }
            }

            // Decelerador: 1 stack (2x -> 1x) | 2 stacks (3x -> 2x) conforme avança
            float velocidadeAtual = _velocidadeBaseEfetiva;
            if (Time.time < _lentidaoAte)
                velocidadeAtual *= _fatorLentidao;
            int stacksDecelerador = ContarModificador(ModificadorInimigo.Decelerador);
            if (stacksDecelerador > 0)
            {
                float progresso = _comprimentoTotalCaminho > 0.001f
                    ? Mathf.Clamp01(_distanciaPercorrida / _comprimentoTotalCaminho)
                    : 1f;
                float multDecelerador = Mathf.Lerp(1f + stacksDecelerador, stacksDecelerador, progresso);
                velocidadeAtual *= multDecelerador;
            }

            // Movimento no caminho (normal ou reverso)
            if (_direcaoReversa)
            {
                AtualizarMovimentoReverso(velocidadeAtual);
                return;
            }

            if (_indicePontoAtual >= _pontosCaminho.Count)
                return;

            Vector3 destino = _pontosCaminho[_indicePontoAtual];
            float passo = velocidadeAtual * Time.deltaTime;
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

        private void AtualizarMovimentoReverso(float velocidadeAtual)
        {
            if (_bossAlvoCura != null && _bossAlvoCura.EstaVivo)
            {
                if (Vector2.Distance(transform.position, _bossAlvoCura.transform.position) <= 1.0f)
                {
                    _encerrado = true;
                    _bossAlvoCura.CurarPorcentagem(PorcentagemCuraInimigoReverso);
                    CentralDeAvisos.AvisarInimigoRemovidoSemDano(this,
                        "[Boss Invocador] Inimigo da base alcançou o Boss e curou 5% da vida!");
                    Destroy(gameObject);
                    return;
                }
            }

            if (_indicePontoAtual < 0 || _indicePontoAtual >= _pontosCaminho.Count)
            {
                SairDoMapaSemDano();
                return;
            }

            Vector3 destino = _pontosCaminho[_indicePontoAtual];
            float passo = velocidadeAtual * Time.deltaTime;
            Vector3 novaPosicao = Vector3.MoveTowards(transform.position, destino, passo);

            _distanciaPercorrida += Vector3.Distance(transform.position, novaPosicao);
            transform.position = novaPosicao;

            if (Vector3.SqrMagnitude(transform.position - destino) <= 0.0004f ||
                (_indicePontoAtual == 0 && Vector2.Distance(transform.position, _pontosCaminho[0]) <= 0.15f))
            {
                _indicePontoAtual--;
                if (_indicePontoAtual < 0)
                {
                    SairDoMapaSemDano();
                }
            }
        }

        private void AtualizarHabilidadesBossPeriodicas()
        {
            _tempoProximaHabilidadeBoss -= Time.deltaTime;
            if (_tempoProximaHabilidadeBoss > 0f)
                return;

            _tempoProximaHabilidadeBoss = IntervaloHabilidadeBoss;

            if (_tipoBoss == TipoBoss.Invocador)
            {
                // Invoca 5 inimigos a cada 15s: 3 à frente do Boss (indo à base) e 2 na base (caminho contrário)
                CriarEfeitoOndaVisual(transform.position, 2.2f, new Color(0.68f, 0.28f, 0.94f, 0.85f), 0.42f);
                CentralDeAvisos.AvisarInvocacaoBoss(this, quantidadeFrente: 3, quantidadeBase: 2);
            }
            else if (_tipoBoss == TipoBoss.Mago)
            {
                // Ataque em grande área a cada 15s atordoando torres ao redor
                CriarEfeitoOndaVisual(transform.position, RaioAreaMago, new Color(0.55f, 0.30f, 1.0f, 0.90f), 0.50f);
                CentralDeAvisos.AvisarExplosaoInimigo(transform.position, RaioAreaMago, DuracaoStunAreaMago);
            }
        }

        private void AtualizarPulsosCarregamentoMago()
        {
            _tempoProximoPulsoEnergia -= Time.unscaledDeltaTime;
            if (_tempoProximoPulsoEnergia <= 0f)
            {
                _tempoProximoPulsoEnergia = 0.72f;
                Color corPulso = _tipoBoss == TipoBoss.Invocador
                    ? new Color(0.18f, 1.0f, 0.42f, 0.92f)
                    : new Color(1.0f, 0.16f, 0.38f, 0.90f);
                CriarEfeitoOndaVisual(transform.position, 3.2f, corPulso, 0.55f, usarTempoNaoEscalado: true);
            }
        }

        /// <summary>
        /// Reduz a velocidade por um tempo (fator 0 = parado). Usado pelos poderes dos personagens.
        /// </summary>
        public void AplicarLentidao(float fator, float duracao)
        {
            if (_encerrado || duracao <= 0f)
                return;

            fator = Mathf.Clamp01(fator);
            if (Time.time >= _lentidaoAte || fator < _fatorLentidao)
                _fatorLentidao = fator;
            _lentidaoAte = Mathf.Max(_lentidaoAte, Time.time + duracao);
        }

        public void ReceberDano(int dano)
        {
            ReceberDanoInterno(dano, temElementoAtaque: false, Elemento.Neutro);
        }

        public void ReceberDano(int dano, Elemento elementoAtaque)
        {
            ReceberDanoInterno(dano, temElementoAtaque: true, elementoAtaque);
        }

        private void ReceberDanoInterno(int dano, bool temElementoAtaque, Elemento elementoAtaque)
        {
            if (_encerrado || dano <= 0 || InvulneravelPorQte)
                return;

            int danoFinal = dano;
            if (temElementoAtaque && _temElemento)
            {
                float multiplicador = ElementoExtensions.ObterMultiplicadorDano(elementoAtaque, _elemento);
                if (!Mathf.Approximately(multiplicador, 1.0f))
                {
                    danoFinal = (int)System.Math.Round(dano * (double)multiplicador,
                        System.MidpointRounding.AwayFromZero);
                    danoFinal = multiplicador > 1.0f
                        ? Mathf.Max(dano + 1, danoFinal)
                        : Mathf.Max(1, danoFinal);
                }
            }

            _vidaAtual = Mathf.Max(0, _vidaAtual - danoFinal);
            AtualizarBarraDeVida();
            CentralDeAvisos.AvisarInimigoRecebeuDano(this, danoFinal, _vidaAtual);

            if (_vidaAtual <= 0)
            {
                Morrer();
                return;
            }

            if (_tipoBoss == TipoBoss.Mago)
            {
                VerificarLimiaresDeVidaBossMago();
            }
            else if (_tipoBoss == TipoBoss.Invocador)
            {
                VerificarLimiarDeVidaBossInvocador();
            }
        }

        private void VerificarLimiarDeVidaBossInvocador()
        {
            float fracaoVida = (float)_vidaAtual / _vidaMaximaEfetiva;
            if (!_ataqueDeletarJaDisparado && fracaoVida <= 0.50f)
            {
                _ataqueDeletarJaDisparado = true;
                _carregandoAtaqueMortal = true;
                _tempoProximoPulsoEnergia = 0f;
                CentralDeAvisos.AvisarQteOrbesIniciado(this, quantidadeOrbes: 5, DuracaoCargaAtaqueMortal);
            }
        }

        private void VerificarLimiaresDeVidaBossMago()
        {
            float fracaoVida = (float)_vidaAtual / _vidaMaximaEfetiva;

            // A cada 25% de vida perdida (75%, 50%, 25%), lança raio que atordoa torre aleatória por 20s
            while (_proximoLimiarRaioStun > 0.01f && fracaoVida <= _proximoLimiarRaioStun)
            {
                _proximoLimiarRaioStun -= 0.25f;
                DispararRaioStunTorreAleatoria(DuracaoStunRaioMago);
            }

            // Abaixo de 50% de vida, inicia carregamento de 8s + QTE para deletar uma torre aleatória
            if (!_ataqueDeletarJaDisparado && fracaoVida < 0.50f)
            {
                _ataqueDeletarJaDisparado = true;
                IniciarCarregamentoAtaqueMortal();
            }
        }

        private void DispararRaioStunTorreAleatoria(float duracaoStun)
        {
            Torre alvo = SortearTorreAleatoria(preferirNaoAtordoada: true);
            if (alvo == null)
                return;

            CriarEfeitoRaioVisual(transform.position, alvo.transform.position, new Color(0.35f, 0.85f, 1.0f, 1f), 0.16f);
            CentralDeAvisos.AvisarRaioAtordoarTorre(this, alvo, duracaoStun);
        }

        private void IniciarCarregamentoAtaqueMortal()
        {
            _carregandoAtaqueMortal = true;
            _tempoProximoPulsoEnergia = 0f;

            char[] letras = GerarSequenciaLetrasAleatorias(5);
            CentralDeAvisos.AvisarQteIniciado(this, letras, DuracaoCargaAtaqueMortal);
        }

        private void AoQteConcluido(Inimigo boss, bool sucesso)
        {
            if (boss != this || !_carregandoAtaqueMortal || _encerrado)
                return;

            _carregandoAtaqueMortal = false;

            if (sucesso)
            {
                _atordoadoAte = Time.time + DuracaoStunBossQte;
                if (_indicadorStunBoss != null)
                    _indicadorStunBoss.SetActive(true);
                CriarEfeitoOndaVisual(transform.position, 2.4f, new Color(0.24f, 0.92f, 0.56f, 0.90f), 0.40f);
                string acao = _tipoBoss == TipoBoss.Invocador ? "Invocação cancelada" : "Ataque cancelado";
                CentralDeAvisos.PublicarLog($"[QTE] Sucesso! {acao} e Boss {_tipoBoss.ObterNome()} atordoado por {DuracaoStunBossQte:0.#}s!");
            }
            else if (_tipoBoss == TipoBoss.Invocador)
            {
                CriarEfeitoOndaVisual(transform.position, 3.6f, new Color(0.18f, 1.0f, 0.42f, 0.95f), 0.55f);
                CentralDeAvisos.AvisarCriaturaForteBoss(this);
            }
            else
            {
                Torre alvo = SortearTorreAleatoria(preferirNaoAtordoada: false);
                if (alvo != null)
                {
                    CriarEfeitoRaioVisual(transform.position, alvo.transform.position, new Color(1.0f, 0.14f, 0.22f, 1f), 0.28f);
                    CentralDeAvisos.AvisarTorreDestruidaPorBoss(this, alvo);
                }
                else
                {
                    CentralDeAvisos.PublicarLog("[Boss Mago] Raio destruidor disparado, mas não havia torres no mapa.");
                }
            }
        }

        private static char[] GerarSequenciaLetrasAleatorias(int quantidade)
        {
            var letras = new char[quantidade];
            char anterior = '\0';
            for (int i = 0; i < quantidade; i++)
            {
                char sorteada;
                do
                {
                    sorteada = (char)('A' + Random.Range(0, 26));
                } while (sorteada == anterior);

                letras[i] = sorteada;
                anterior = sorteada;
            }
            return letras;
        }

        private static Torre SortearTorreAleatoria(bool preferirNaoAtordoada)
        {
            var torres = Torre.TorresAtivas;
            if (torres == null || torres.Count == 0)
                return null;

            var candidatas = new List<Torre>(torres.Count);
            if (preferirNaoAtordoada)
            {
                for (int i = 0; i < torres.Count; i++)
                {
                    if (torres[i] != null && !torres[i].EstaAtordoada)
                        candidatas.Add(torres[i]);
                }
            }

            if (candidatas.Count == 0)
            {
                for (int i = 0; i < torres.Count; i++)
                {
                    if (torres[i] != null)
                        candidatas.Add(torres[i]);
                }
            }

            if (candidatas.Count == 0)
                return null;

            return candidatas[Random.Range(0, candidatas.Count)];
        }

        private void Morrer()
        {
            if (_encerrado) return;
            _encerrado = true;

            if (_carregandoAtaqueMortal)
            {
                _carregandoAtaqueMortal = false;
                CentralDeAvisos.AvisarQteConcluido(this, true);
            }

            int stacksExplosivo = ContarModificador(ModificadorInimigo.Explosivo);
            if (stacksExplosivo > 0)
            {
                float duracaoStun = stacksExplosivo * DuracaoStunExplosaoPorStack; // 2s ou 4s
                CriarEfeitoOndaVisual(transform.position, RaioExplosaoPadrao, new Color(1.0f, 0.52f, 0.12f, 0.85f), 0.34f);
                CentralDeAvisos.AvisarExplosaoInimigo(transform.position, RaioExplosaoPadrao, duracaoStun);
            }

            int stacksClonador = ContarModificador(ModificadorInimigo.Clonador);
            if (stacksClonador > 0)
            {
                int quantidadeClones = stacksClonador * 3; // 3 ou 6
                int vidaPorClone = Mathf.Max(1, Mathf.RoundToInt(_vidaMaximaEfetiva / 3f));
                CentralDeAvisos.AvisarClonesSolicitados(this, quantidadeClones, vidaPorClone, _indicePontoAtual, _distanciaPercorrida);
            }

            CentralDeAvisos.AvisarInimigoMorreu(this, RecompensaOuro);
            Destroy(gameObject);
        }

        private void ChegarNaBase()
        {
            if (_encerrado) return;
            _encerrado = true;

            if (_carregandoAtaqueMortal)
            {
                _carregandoAtaqueMortal = false;
                CentralDeAvisos.AvisarQteConcluido(this, false);
            }

            CentralDeAvisos.AvisarInimigoChegouNaBase(this, DanoNaBase);
            Destroy(gameObject);
        }

        private void SairDoMapaSemDano()
        {
            if (_encerrado) return;
            _encerrado = true;

            if (_direcaoReversa)
            {
                CriarEfeitoOndaVisual(transform.position, 1.0f, new Color(0.24f, 0.96f, 0.66f, 0.78f), 0.25f);
                CentralDeAvisos.AvisarInimigoRemovidoSemDano(this,
                    "[Boss Invocador] Inimigo de cura chegou ao spawn e desapareceu.");
            }
            else
            {
                CentralDeAvisos.AvisarInimigoRemovidoSemDano(this);
            }

            Destroy(gameObject);
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            _jogoAtivo = false;
            _carregandoAtaqueMortal = false;
        }

        private static float CalcularComprimentoCaminho(IReadOnlyList<Vector3> pontos)
        {
            if (pontos == null || pontos.Count < 2)
                return 0f;

            float total = 0f;
            for (int i = 1; i < pontos.Count; i++)
                total += Vector3.Distance(pontos[i - 1], pontos[i]);
            return total;
        }

        private static void CriarEfeitoOndaVisual(Vector3 centro, float raio, Color cor, float duracao, bool usarTempoNaoEscalado = false)
        {
            var obj = new GameObject("EfeitoOndaVisual");
            obj.transform.position = centro;
            var efeito = obj.AddComponent<EfeitoOndaVisual>();
            efeito.Iniciar(raio, cor, duracao, usarTempoNaoEscalado);
        }

        private static void CriarEfeitoRaioVisual(Vector3 origem, Vector3 destino, Color cor, float largura)
        {
            var obj = new GameObject("EfeitoRaioBoss");
            var efeito = obj.AddComponent<EfeitoRaioVisual>();
            efeito.Iniciar(origem, destino, cor, largura);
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

        /// <summary>
        /// Onda circular expansiva temporária para explosões, pulsos de carregamento, cura e área do Boss.
        /// </summary>
        private class EfeitoOndaVisual : MonoBehaviour
        {
            private SpriteRenderer _sr;
            private float _raioAlvo;
            private Color _corBase;
            private float _duracao;
            private bool _tempoNaoEscalado;

            public void Iniciar(float raio, Color cor, float duracao, bool usarTempoNaoEscalado)
            {
                _raioAlvo = raio;
                _corBase = cor;
                _duracao = Mathf.Max(0.1f, duracao);
                _tempoNaoEscalado = usarTempoNaoEscalado;

                _sr = gameObject.AddComponent<SpriteRenderer>();
                _sr.sprite = FabricaSprites.AnelAlcance;
                _sr.color = cor;
                _sr.sortingOrder = 18;
                transform.localScale = new Vector3(0.2f, 0.2f, 1f);
                StartCoroutine(Animar());
            }

            private IEnumerator Animar()
            {
                float decorrido = 0f;
                while (decorrido < _duracao)
                {
                    decorrido += _tempoNaoEscalado ? Time.unscaledDeltaTime : Time.deltaTime;
                    float t = Mathf.Clamp01(decorrido / _duracao);
                    float escala = Mathf.Lerp(0.25f, _raioAlvo, 1f - Mathf.Pow(1f - t, 2f));
                    transform.localScale = new Vector3(escala, escala, 1f);
                    _sr.color = new Color(_corBase.r, _corBase.g, _corBase.b, Mathf.Lerp(_corBase.a, 0f, t));
                    yield return null;
                }

                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Raio visual em zigue-zague entre o Boss Mago e a torre alvo (stun 20s ou destruição).
        /// </summary>
        private class EfeitoRaioVisual : MonoBehaviour
        {
            private LineRenderer _linha;
            private Color _cor;

            public void Iniciar(Vector3 origem, Vector3 destino, Color cor, float largura)
            {
                _cor = cor;
                _linha = gameObject.AddComponent<LineRenderer>();
                _linha.useWorldSpace = true;
                _linha.sortingOrder = 22;
                _linha.startWidth = largura;
                _linha.endWidth = largura * 0.65f;

                var shader = Shader.Find("Sprites/Default");
                if (shader != null)
                    _linha.material = new Material(shader);

                const int segmentos = 8;
                _linha.positionCount = segmentos + 1;
                Vector3 dir = destino - origem;
                Vector3 perp = new Vector3(-dir.y, dir.x, 0f).normalized;

                for (int i = 0; i <= segmentos; i++)
                {
                    float t = i / (float)segmentos;
                    Vector3 ponto = Vector3.Lerp(origem, destino, t);
                    if (i > 0 && i < segmentos)
                        ponto += perp * Random.Range(-0.35f, 0.35f);
                    ponto.z = 0f;
                    _linha.SetPosition(i, ponto);
                }

                _linha.startColor = cor;
                _linha.endColor = cor;
                StartCoroutine(Animar());
            }

            private IEnumerator Animar()
            {
                const float duracao = 0.48f;
                float decorrido = 0f;
                while (decorrido < duracao)
                {
                    decorrido += Time.unscaledDeltaTime;
                    float alpha = Mathf.Lerp(1f, 0f, decorrido / duracao);
                    var c = new Color(_cor.r, _cor.g, _cor.b, alpha);
                    _linha.startColor = c;
                    _linha.endColor = c;
                    yield return null;
                }

                Destroy(gameObject);
            }
        }
    }
}
