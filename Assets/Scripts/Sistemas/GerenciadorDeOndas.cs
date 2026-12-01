using System.Collections;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Core;
using TowerDefense.Mapa;

namespace TowerDefense.Sistemas
{
    /// <summary>
    /// Controla a geração automática das ondas instanciando o Prefab de Inimigo configurado via [SerializeField].
    /// O jogador inicia a partida uma única vez; entre ondas ocorre um countdown de 5 segundos.
    /// Ao final da última onda, invoca um Boss aleatório (Invocador ou Mago).
    /// Não possui Update(): conta inimigos restantes reagindo aos eventos da CentralDeAvisos.
    /// </summary>
    public class GerenciadorDeOndas : MonoBehaviour
    {
        public const string CaminhoPrefabInimigoPadrao = "Prefabs/InimigoBasico";

        [Header("Referências")]
        [SerializeField] private Caminho caminho;
        [SerializeField] private Inimigo prefabInimigo;

        [Header("Configuração das Ondas")]
        [SerializeField] private int totalOndas = 5;
        [SerializeField] private int inimigosBasePorOnda = 6;
        [SerializeField] private int incrementoInimigosPorOnda = 4;
        [SerializeField] private float intervaloSpawn = 0.75f;
        [SerializeField] private int bonusVidaPorOnda = 15;
        [SerializeField] private float bonusVelocidadePorOnda = 0.2f;
        [SerializeField] private int tempoCountdownEntreOndas = 5;

        private int _ondaAtual;
        private int _inimigosRestantesNaOnda;
        private int _chegadasNaBasePendentes;
        private bool _partidaIniciada;
        private bool _ondaEmAndamento;
        private bool _jogoEncerrado;
        private Coroutine _rotinaSpawn;
        private Coroutine _rotinaCountdown;

        public int OndaAtual => _ondaAtual;
        public int TotalOndas => totalOndas;
        public bool OndaEmAndamento => _ondaEmAndamento;
        public bool PartidaIniciada => _partidaIniciada;

        public void Configurar(Caminho caminhoMapa, Inimigo inimigoPrefab = null)
        {
            caminho = caminhoMapa;
            if (inimigoPrefab != null)
                prefabInimigo = inimigoPrefab;
        }

        private void Awake()
        {
            if (prefabInimigo == null)
                prefabInimigo = Resources.Load<Inimigo>(CaminhoPrefabInimigoPadrao);
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnInimigoMorreu += AoInimigoFinalizado;
            CentralDeAvisos.OnInimigoChegouNaBase += AoInimigoChegouNaBase;
            CentralDeAvisos.OnPosInimigoChegouNaBase += AoPosInimigoChegouNaBase;
            CentralDeAvisos.OnInimigoRemovidoSemDano += AoInimigoRemovidoSemDano;
            CentralDeAvisos.OnClonesSolicitados += AoClonesSolicitados;
            CentralDeAvisos.OnInvocacaoBoss += AoInvocacaoBoss;
            CentralDeAvisos.OnCriaturaForteBoss += AoCriaturaForteBoss;
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnInimigoMorreu -= AoInimigoFinalizado;
            CentralDeAvisos.OnInimigoChegouNaBase -= AoInimigoChegouNaBase;
            CentralDeAvisos.OnPosInimigoChegouNaBase -= AoPosInimigoChegouNaBase;
            CentralDeAvisos.OnInimigoRemovidoSemDano -= AoInimigoRemovidoSemDano;
            CentralDeAvisos.OnClonesSolicitados -= AoClonesSolicitados;
            CentralDeAvisos.OnInvocacaoBoss -= AoInvocacaoBoss;
            CentralDeAvisos.OnCriaturaForteBoss -= AoCriaturaForteBoss;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
        }

        /// <summary>
        /// Chamado pelo jogador apenas para iniciar a partida (Onda 1).
        /// As ondas seguintes iniciam automaticamente após countdown de 5 segundos.
        /// </summary>
        public void IniciarProximaOnda()
        {
            if (_jogoEncerrado || _partidaIniciada)
                return;

            _partidaIniciada = true;
            IniciarProximaOndaInterna();
        }

        private void IniciarProximaOndaInterna()
        {
            if (_jogoEncerrado || _ondaEmAndamento || _ondaAtual >= totalOndas)
                return;

            if (caminho == null)
                caminho = FindAnyObjectByType<Caminho>();

            if (caminho == null || caminho.Pontos == null || caminho.Pontos.Count < 2)
                return;

            _ondaAtual++;
            bool ehUltimaOnda = _ondaAtual >= totalOndas;
            int quantidadeNormais = inimigosBasePorOnda + (_ondaAtual - 1) * incrementoInimigosPorOnda;
            _inimigosRestantesNaOnda = ehUltimaOnda ? quantidadeNormais + 1 : quantidadeNormais;
            _ondaEmAndamento = true;

            CentralDeAvisos.AvisarOndaIniciada(_ondaAtual, _inimigosRestantesNaOnda);
            _rotinaSpawn = StartCoroutine(SpawnarOnda(quantidadeNormais, ehUltimaOnda));
        }

        private IEnumerator SpawnarOnda(int quantidadeNormais, bool spawnarBossNoFinal)
        {
            int bonusVida = (_ondaAtual - 1) * bonusVidaPorOnda;
            float bonusVelocidade = (_ondaAtual - 1) * bonusVelocidadePorOnda;
            float intervaloAtual = Mathf.Max(0.3f, intervaloSpawn - (_ondaAtual - 1) * 0.07f);
            var espera = new WaitForSeconds(intervaloAtual);

            for (int i = 0; i < quantidadeNormais; i++)
            {
                if (_jogoEncerrado)
                    yield break;

                CriarInimigo(i + 1, bonusVida, bonusVelocidade);
                yield return espera;
            }

            if (spawnarBossNoFinal && !_jogoEncerrado)
            {
                yield return new WaitForSeconds(1.1f);
                if (!_jogoEncerrado)
                    CriarBoss(bonusVida, bonusVelocidade);
            }

            _rotinaSpawn = null;
        }

        private IEnumerator ContagemRegressivaProximaOnda()
        {
            int proximaOnda = _ondaAtual + 1;
            int duracao = Mathf.Max(1, tempoCountdownEntreOndas);

            for (int seg = duracao; seg >= 1; seg--)
            {
                if (_jogoEncerrado)
                    yield break;

                CentralDeAvisos.AvisarCountdownOnda(proximaOnda, seg);
                yield return new WaitForSeconds(1f);
            }

            if (_jogoEncerrado)
                yield break;

            CentralDeAvisos.AvisarCountdownOnda(proximaOnda, 0);
            _rotinaCountdown = null;
            IniciarProximaOndaInterna();
        }

        private void CriarInimigo(int indice, int bonusVida, float bonusVelocidade)
        {
            Inimigo inimigo = InstanciarInimigoBase($"Inimigo_O{_ondaAtual}_{indice}", caminho.Pontos[0]);
            Elemento? elementoOnda = caminho != null ? caminho.ObterElementoInimigo(_ondaAtual) : null;
            inimigo.Inicializar(caminho.Pontos, bonusVida, bonusVelocidade, sortearModificadores: true, elemento: elementoOnda);
        }

        private void CriarBoss(int bonusVida, float bonusVelocidade)
        {
            TipoBoss tipoSorteado = Random.value < 0.5f ? TipoBoss.Invocador : TipoBoss.Mago;
            Inimigo boss = InstanciarInimigoBase($"Boss_{tipoSorteado.ObterNome()}", caminho.Pontos[0]);
            Elemento? elementoBoss = caminho != null ? caminho.ObterElementoBoss() : null;
            boss.InicializarComoBoss(caminho.Pontos, tipoSorteado, bonusVida, bonusVelocidade, elementoBoss);
        }

        private Inimigo InstanciarInimigoBase(string nomeFallback, Vector3 posicao)
        {
            if (prefabInimigo != null)
            {
                Inimigo inst = Instantiate(prefabInimigo, posicao, Quaternion.identity);
                inst.name = nomeFallback;
                return inst;
            }

            var obj = new GameObject(nomeFallback);
            obj.transform.position = posicao;
            return obj.AddComponent<Inimigo>();
        }

        private void AoInimigoFinalizado(Inimigo inimigo, int recompensa)
        {
            RegistrarSaidaDeInimigo();
        }

        private void AoInimigoChegouNaBase(Inimigo inimigo, int dano)
        {
            if (inimigo != null && inimigo.DerrotaImediataNaBase)
                return;

            _chegadasNaBasePendentes++;
        }

        private void AoPosInimigoChegouNaBase()
        {
            while (_chegadasNaBasePendentes > 0)
            {
                _chegadasNaBasePendentes--;
                RegistrarSaidaDeInimigo();
            }
        }

        private void AoInimigoRemovidoSemDano(Inimigo inimigo)
        {
            RegistrarSaidaDeInimigo();
        }

        private void AoClonesSolicitados(Inimigo clonador, int quantidade, int vidaPorClone, int indicePontoAtual, float distanciaPercorrida)
        {
            if (!_ondaEmAndamento || _jogoEncerrado || quantidade <= 0)
                return;

            if (caminho == null)
                caminho = FindAnyObjectByType<Caminho>();
            if (caminho == null || caminho.Pontos == null || caminho.Pontos.Count < 2)
                return;

            _inimigosRestantesNaOnda += quantidade;
            float bonusVelocidade = (_ondaAtual - 1) * bonusVelocidadePorOnda;
            Vector3 origem = clonador != null ? clonador.transform.position : caminho.Pontos[0];

            Elemento? elementoClone = (clonador != null && clonador.TemElemento)
                ? clonador.ElementoAtual
                : caminho.ObterElementoInimigo(_ondaAtual);

            for (int i = 0; i < quantidade; i++)
            {
                float angulo = (i / (float)quantidade) * Mathf.PI * 2f;
                Vector3 offset = new Vector3(Mathf.Cos(angulo), Mathf.Sin(angulo), 0f) * 0.24f;
                Vector3 posSpawn = origem + offset;

                Inimigo clone = InstanciarInimigoBase($"Clone_O{_ondaAtual}_{i + 1}", posSpawn);
                clone.InicializarComoClone(caminho.Pontos, posSpawn, vidaPorClone, bonusVelocidade,
                    indicePontoAtual, distanciaPercorrida, elementoClone);
            }
        }

        private void AoInvocacaoBoss(Inimigo boss, int quantidadeFrente, int quantidadeBase)
        {
            if (!_ondaEmAndamento || _jogoEncerrado || boss == null || !boss.EstaVivo)
                return;

            if (caminho == null)
                caminho = FindAnyObjectByType<Caminho>();
            if (caminho == null || caminho.Pontos == null || caminho.Pontos.Count < 2)
                return;

            int total = Mathf.Max(0, quantidadeFrente) + Mathf.Max(0, quantidadeBase);
            if (total <= 0)
                return;

            _inimigosRestantesNaOnda += total;
            int bonusVida = (_ondaAtual - 1) * bonusVidaPorOnda;
            float bonusVelocidade = (_ondaAtual - 1) * bonusVelocidadePorOnda;

            // Variação 1: invocados à frente do Boss indo em direção à base
            int idxFrente = Mathf.Clamp(boss.IndicePontoAtual, 1, caminho.Pontos.Count - 1);
            Vector3 dirFrente = (caminho.Pontos[idxFrente] - boss.transform.position);
            dirFrente = dirFrente.sqrMagnitude > 0.0001f ? dirFrente.normalized : Vector3.right;
            Vector3 perpFrente = new Vector3(-dirFrente.y, dirFrente.x, 0f);

            Elemento? elementoInvocados = caminho.ObterElementoInimigo(_ondaAtual);

            for (int i = 0; i < quantidadeFrente; i++)
            {
                float avanco = 0.85f + i * 0.28f;
                float lateral = (i - (quantidadeFrente - 1) * 0.5f) * 0.22f;
                Vector3 posSpawn = boss.transform.position + dirFrente * avanco + perpFrente * lateral;

                Inimigo invocado = InstanciarInimigoBase($"InvocadoFrente_{i + 1}", posSpawn);
                invocado.InicializarInvocadoPorBoss(caminho.Pontos, posSpawn, bonusVida, bonusVelocidade,
                    idxFrente, boss.ProgressoNoCaminho + avanco, direcaoReversa: false, bossAlvo: null, elemento: elementoInvocados);
            }

            // Variação 2: invocados NA BASE fazendo o caminho contrário até o Boss (curam 5% se alcançá-lo)
            int ultimoIdx = caminho.Pontos.Count - 1;
            Vector3 posBase = caminho.Pontos[ultimoIdx];
            Vector3 dirReversa = (caminho.Pontos[ultimoIdx - 1] - posBase);
            dirReversa = dirReversa.sqrMagnitude > 0.0001f ? dirReversa.normalized : Vector3.left;
            Vector3 perpReversa = new Vector3(-dirReversa.y, dirReversa.x, 0f);

            for (int i = 0; i < quantidadeBase; i++)
            {
                float avanco = 0.20f + i * 0.30f;
                float lateral = (i - (quantidadeBase - 1) * 0.5f) * 0.22f;
                Vector3 posSpawn = posBase + dirReversa * avanco + perpReversa * lateral;

                Inimigo invocadoReverso = InstanciarInimigoBase($"InvocadoBase_{i + 1}", posSpawn);
                invocadoReverso.InicializarInvocadoPorBoss(caminho.Pontos, posSpawn, bonusVida, bonusVelocidade,
                    ultimoIdx - 1, 0f, direcaoReversa: true, bossAlvo: boss, elemento: elementoInvocados);
            }
        }

        private void AoCriaturaForteBoss(Inimigo boss)
        {
            if (!_ondaEmAndamento || _jogoEncerrado || boss == null || !boss.EstaVivo)
                return;

            if (caminho == null)
                caminho = FindAnyObjectByType<Caminho>();
            if (caminho == null || caminho.Pontos == null || caminho.Pontos.Count < 2)
                return;

            _inimigosRestantesNaOnda += 1;
            int bonusVida = (_ondaAtual - 1) * bonusVidaPorOnda;
            float bonusVelocidade = (_ondaAtual - 1) * bonusVelocidadePorOnda;

            int idxFrente = Mathf.Clamp(boss.IndicePontoAtual, 1, caminho.Pontos.Count - 1);
            Vector3 dir = caminho.Pontos[idxFrente] - boss.transform.position;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.right;
            Vector3 posSpawn = boss.transform.position + dir * 0.75f;

            Elemento? elementoCriatura = boss.TemElemento ? boss.ElementoAtual : caminho.ObterElementoBoss();
            Inimigo criatura = InstanciarInimigoBase("CriaturaSupremaBoss", posSpawn);
            criatura.InicializarComoCriaturaForte(caminho.Pontos, posSpawn, bonusVida, bonusVelocidade,
                idxFrente, boss.ProgressoNoCaminho + 0.75f, elementoCriatura);
        }

        private void RegistrarSaidaDeInimigo()
        {
            if (!_ondaEmAndamento || _jogoEncerrado)
                return;

            _inimigosRestantesNaOnda = Mathf.Max(0, _inimigosRestantesNaOnda - 1);

            if (_inimigosRestantesNaOnda == 0)
            {
                _ondaEmAndamento = false;
                CentralDeAvisos.AvisarOndaConcluida(_ondaAtual);

                if (_ondaAtual >= totalOndas && !_jogoEncerrado)
                {
                    CentralDeAvisos.AvisarJogoEncerrado(true);
                }
                else if (!_jogoEncerrado)
                {
                    _rotinaCountdown = StartCoroutine(ContagemRegressivaProximaOnda());
                }
            }
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            _jogoEncerrado = true;
            _ondaEmAndamento = false;
            _chegadasNaBasePendentes = 0;

            if (_rotinaSpawn != null)
            {
                StopCoroutine(_rotinaSpawn);
                _rotinaSpawn = null;
            }

            if (_rotinaCountdown != null)
            {
                StopCoroutine(_rotinaCountdown);
                _rotinaCountdown = null;
            }
        }
    }
}
