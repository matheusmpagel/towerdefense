using System.Collections;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Core;
using TowerDefense.Mapa;

namespace TowerDefense.Sistemas
{
    /// <summary>
    /// Controla as 15 ondas sequenciais por fase (e a expansão secreta para 25 ondas na Fase 5),
    /// incluindo transições dinâmicas de mapa na Onda 10 e após a Onda 15,
    /// chances de modificador por etapa, Elites garantidos no final de cada onda (10+) e Bosses.
    /// Não possui Update(): conta inimigos restantes reagindo aos eventos da CentralDeAvisos.
    /// </summary>
    public class GerenciadorDeOndas : MonoBehaviour
    {
        public const string CaminhoPrefabInimigoPadrao = "Prefabs/InimigoBasico";

        [Header("Referências")]
        [SerializeField] private Caminho caminho;
        [SerializeField] private Inimigo prefabInimigo;

        [Header("Configuração das Ondas")]
        [SerializeField] private int totalOndas = 15;
        [SerializeField] private int inimigosBasePorOnda = 6;
        [SerializeField] private int incrementoInimigosPorOnda = 2;
        [SerializeField] private float intervaloSpawn = 0.72f;
        [SerializeField] private int bonusVidaPorOnda = 7;
        [SerializeField] private float bonusVelocidadePorOnda = 0.09f;
        [SerializeField] private int tempoCountdownEntreOndas = 5;

        private DefinicaoFase _faseAtual;
        private ParteDaFase _parteAtiva;
        private bool _emParte2;
        private bool _emParteSecreta;
        private bool _transicaoEmAndamento;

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
        public bool TransicaoEmAndamento => _transicaoEmAndamento;
        public DefinicaoFase FaseAtual => _faseAtual;
        public ParteDaFase ParteAtiva => _parteAtiva;

        public void Configurar(Caminho caminhoMapa, Inimigo inimigoPrefab = null)
        {
            caminho = caminhoMapa;
            if (inimigoPrefab != null)
                prefabInimigo = inimigoPrefab;

            InicializarDefinicaoDaFase();
        }

        private void Awake()
        {
            if (prefabInimigo == null)
                prefabInimigo = Resources.Load<Inimigo>(CaminhoPrefabInimigoPadrao);

            InicializarDefinicaoDaFase();
        }

        private void InicializarDefinicaoDaFase()
        {
            _faseAtual = SelecaoDeMapa.DefinicaoAtual;
            _parteAtiva = _faseAtual != null ? _faseAtual.Parte1 : ConfiguracaoDeFases.ObterFase(1).Parte1;
            totalOndas = _faseAtual != null ? _faseAtual.OndasBase : 15;
            _emParte2 = false;
            _emParteSecreta = false;
            _transicaoEmAndamento = false;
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
            CentralDeAvisos.OnInimigosEspeciaisBossSolicitados += AoInimigosEspeciaisBossSolicitados;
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
            CentralDeAvisos.OnInimigosEspeciaisBossSolicitados -= AoInimigosEspeciaisBossSolicitados;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
        }

        /// <summary>
        /// Chamado pelo jogador apenas para iniciar a partida (Onda 1).
        /// As ondas seguintes iniciam automaticamente após countdown de 5 segundos.
        /// </summary>
        public void IniciarProximaOnda()
        {
            if (_jogoEncerrado || _partidaIniciada || _transicaoEmAndamento)
                return;

            _partidaIniciada = true;
            IniciarProximaOndaInterna();
        }

        private void IniciarProximaOndaInterna()
        {
            if (_jogoEncerrado || _ondaEmAndamento || _transicaoEmAndamento || _ondaAtual >= totalOndas)
                return;

            if (caminho == null)
                caminho = FindAnyObjectByType<Caminho>();

            if (caminho == null || caminho.Pontos == null || caminho.Pontos.Count < 2)
                return;

            int proximaOnda = _ondaAtual + 1;

            // Transição de meio de fase (início da Onda 10 nas Fases 2, 3, 4 e 5)
            if (!_emParte2 && _faseAtual != null && _faseAtual.Parte2 != null
                && _faseAtual.OndaInicioParte2 > 0 && proximaOnda == _faseAtual.OndaInicioParte2)
            {
                _emParte2 = true;
                _transicaoEmAndamento = true;
                ParteDaFase parte2 = _faseAtual.Parte2;

                CentralDeAvisos.AvisarTransicaoFase(
                    parte2.NomeExibido,
                    parte2.CorTitulo,
                    aoNoPicoBranco: () =>
                    {
                        _parteAtiva = parte2;
                        caminho?.AplicarParteDaFase(parte2);
                    },
                    aoConcluir: () =>
                    {
                        _transicaoEmAndamento = false;
                        if (!_jogoEncerrado)
                            ExecutarInicioDaOnda();
                    });
                return;
            }

            ExecutarInicioDaOnda();
        }

        private void ExecutarInicioDaOnda()
        {
            if (_jogoEncerrado || _ondaEmAndamento || _ondaAtual >= totalOndas)
                return;

            _ondaAtual++;
            bool faseSecretaPendente = _faseAtual != null && _faseAtual.TemParteSecretaPosOnda15 && !_emParteSecreta;
            bool ehOndaDeBoss = _ondaAtual >= totalOndas && !faseSecretaPendente;
            int quantidadeNormais = inimigosBasePorOnda + (_ondaAtual - 1) * incrementoInimigosPorOnda;
            _inimigosRestantesNaOnda = ehOndaDeBoss ? quantidadeNormais + 1 : quantidadeNormais;
            _ondaEmAndamento = true;

            CentralDeAvisos.AvisarOndaIniciada(_ondaAtual, _inimigosRestantesNaOnda);
            _rotinaSpawn = StartCoroutine(SpawnarOnda(quantidadeNormais, ehOndaDeBoss));
        }

        private IEnumerator SpawnarOnda(int quantidadeNormais, bool spawnarBossNoFinal)
        {
            int bonusVida = (_ondaAtual - 1) * bonusVidaPorOnda;
            float bonusVelocidade = Mathf.Min(1.8f, (_ondaAtual - 1) * bonusVelocidadePorOnda);
            float intervaloAtual = Mathf.Max(0.22f, intervaloSpawn - (_ondaAtual - 1) * 0.025f);
            var espera = new WaitForSeconds(intervaloAtual);

            int elitesNoFinal = _parteAtiva != null
                ? Mathf.Min(_parteAtiva.ElitesGarantidosNoFinal, quantidadeNormais)
                : 0;
            int indiceInicioElites = quantidadeNormais - elitesNoFinal;

            for (int i = 0; i < quantidadeNormais; i++)
            {
                if (_jogoEncerrado)
                    yield break;

                bool forcarElite = elitesNoFinal > 0 && i >= indiceInicioElites;
                CriarInimigo(i + 1, bonusVida, bonusVelocidade, forcarElite);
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

        private void CriarInimigo(int indice, int bonusVida, float bonusVelocidade, bool forcarElite)
        {
            Inimigo inimigo = InstanciarInimigoBase($"Inimigo_O{_ondaAtual}_{indice}", caminho.Pontos[0]);
            Elemento? elementoOnda = caminho != null ? caminho.ObterElementoInimigo(_ondaAtual) : null;

            float chanceMod1 = _parteAtiva != null ? _parteAtiva.ChanceModificador1 : 0f;
            float chanceModElite = _parteAtiva != null ? _parteAtiva.ChanceModificadorElite : 0f;
            float multVidaFase = _parteAtiva != null ? _parteAtiva.MultiplicadorVidaParte : 1f;

            inimigo.Inicializar(
                caminho.Pontos,
                bonusVida,
                bonusVelocidade,
                sortearModificadores: chanceMod1 > 0f,
                elemento: elementoOnda,
                chanceModificador1: chanceMod1,
                forcarElite: forcarElite,
                chanceModificadorElite: chanceModElite,
                multiplicadorVidaFase: multVidaFase);
        }

        private void CriarBoss(int bonusVida, float bonusVelocidade)
        {
            int numeroFase = _faseAtual != null ? _faseAtual.Numero : SelecaoDeMapa.FaseEscolhida;
            TipoBoss tipoBoss = TipoBossExtensoes.ObterBossDaFase(numeroFase);
            float multVidaFase = _parteAtiva != null ? _parteAtiva.MultiplicadorVidaParte : 1f;

            CentralDeAvisos.AvisarAlertaBoss(tipoBoss, aoSpawnar: () =>
            {
                if (_jogoEncerrado || caminho == null || caminho.Pontos == null || caminho.Pontos.Count < 2)
                    return;

                Inimigo boss = InstanciarInimigoBase($"Boss_{tipoBoss.ObterNomePrefab()}", caminho.Pontos[0]);
                boss.InicializarComoBoss(
                    caminho.Pontos,
                    tipoBoss,
                    bonusVida,
                    bonusVelocidade,
                    tipoBoss.ObterElementoInicial(),
                    multVidaFase);
            });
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
            float bonusVelocidade = Mathf.Min(1.8f, (_ondaAtual - 1) * bonusVelocidadePorOnda);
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
            float bonusVelocidade = Mathf.Min(1.8f, (_ondaAtual - 1) * bonusVelocidadePorOnda);
            float chanceMod1 = _parteAtiva != null ? _parteAtiva.ChanceModificador1 : 0f;
            float multVidaFase = _parteAtiva != null ? _parteAtiva.MultiplicadorVidaParte : 1f;

            // Variação 1: invocados à frente do Boss indo em direção à base
            int idxFrente = Mathf.Clamp(boss.IndicePontoAtual, 1, caminho.Pontos.Count - 1);
            Vector3 dirFrente = (caminho.Pontos[idxFrente] - boss.transform.position);
            dirFrente = dirFrente.sqrMagnitude > 0.0001f ? dirFrente.normalized : Vector3.right;
            Vector3 perpFrente = new Vector3(-dirFrente.y, dirFrente.x, 0f);

            for (int i = 0; i < quantidadeFrente; i++)
            {
                float avanco = 0.85f + i * 0.28f;
                float lateral = (i - (quantidadeFrente - 1) * 0.5f) * 0.22f;
                Vector3 posSpawn = boss.transform.position + dirFrente * avanco + perpFrente * lateral;

                Elemento? elementoInvocado = caminho.ObterElementoInimigo(_ondaAtual);
                Inimigo invocado = InstanciarInimigoBase($"InvocadoFrente_{i + 1}", posSpawn);
                invocado.InicializarInvocadoPorBoss(caminho.Pontos, posSpawn, bonusVida, bonusVelocidade,
                    idxFrente, boss.ProgressoNoCaminho + avanco, direcaoReversa: false, bossAlvo: null,
                    elemento: elementoInvocado, chanceModificador1: chanceMod1, multiplicadorVidaFase: multVidaFase);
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

                Elemento? elementoInvocado = caminho.ObterElementoInimigo(_ondaAtual);
                Inimigo invocadoReverso = InstanciarInimigoBase($"InvocadoBase_{i + 1}", posSpawn);
                invocadoReverso.InicializarInvocadoPorBoss(caminho.Pontos, posSpawn, bonusVida, bonusVelocidade,
                    ultimoIdx - 1, 0f, direcaoReversa: true, bossAlvo: boss,
                    elemento: elementoInvocado, chanceModificador1: chanceMod1, multiplicadorVidaFase: multVidaFase);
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
            float bonusVelocidade = Mathf.Min(1.8f, (_ondaAtual - 1) * bonusVelocidadePorOnda);
            float multVidaFase = _parteAtiva != null ? _parteAtiva.MultiplicadorVidaParte : 1f;

            int idxFrente = Mathf.Clamp(boss.IndicePontoAtual, 1, caminho.Pontos.Count - 1);
            Vector3 dir = caminho.Pontos[idxFrente] - boss.transform.position;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.right;
            Vector3 posSpawn = boss.transform.position + dir * 0.75f;

            Elemento? elementoCriatura = boss.TemElemento ? boss.ElementoAtual : caminho.ObterElementoBoss();
            Inimigo criatura = InstanciarInimigoBase("CriaturaSupremaBoss", posSpawn);
            criatura.InicializarComoCriaturaForte(caminho.Pontos, posSpawn, bonusVida, bonusVelocidade,
                idxFrente, boss.ProgressoNoCaminho + 0.75f, elementoCriatura, multVidaFase);
        }

        private void AoInimigosEspeciaisBossSolicitados(Inimigo boss, Vector3 origem, int quantidade,
            ModificadorInimigo modForcado, bool garantirModificadoresAleatorios)
        {
            if (!_ondaEmAndamento || _jogoEncerrado || quantidade <= 0)
                return;

            if (caminho == null)
                caminho = FindAnyObjectByType<Caminho>();
            if (caminho == null || caminho.Pontos == null || caminho.Pontos.Count < 2)
                return;

            _inimigosRestantesNaOnda += quantidade;
            int bonusVida = (_ondaAtual - 1) * bonusVidaPorOnda;
            float bonusVelocidade = Mathf.Min(1.8f, (_ondaAtual - 1) * bonusVelocidadePorOnda);
            float multVidaFase = _parteAtiva != null ? _parteAtiva.MultiplicadorVidaParte : 1f;

            bool spawnNoComeco = garantirModificadoresAleatorios || boss == null;
            int idxDestino = spawnNoComeco
                ? 1
                : Mathf.Clamp(boss.IndicePontoAtual, 1, caminho.Pontos.Count - 1);
            float distBase = spawnNoComeco ? 0f : boss.ProgressoNoCaminho;

            Vector3 dir = caminho.Pontos[idxDestino] - origem;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.right;
            Vector3 perp = new Vector3(-dir.y, dir.x, 0f);

            for (int i = 0; i < quantidade; i++)
            {
                float avanco = 0.25f + i * 0.35f;
                float lateral = (i - (quantidade - 1) * 0.5f) * 0.24f;
                Vector3 posSpawn = origem + dir * avanco + perp * lateral;
                Elemento? elemento = caminho.ObterElementoInimigo(_ondaAtual);

                Inimigo inimigo = InstanciarInimigoBase($"LacaioBoss_{i + 1}", posSpawn);
                inimigo.InicializarEspecialDeBoss(
                    caminho.Pontos,
                    posSpawn,
                    bonusVida,
                    bonusVelocidade,
                    idxDestino,
                    distBase + avanco,
                    modForcado,
                    garantirModificadoresAleatorios,
                    elemento,
                    multVidaFase);
            }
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
                    // Fase 5: ao encerrar a Onda 15, ativa a fase secreta espacial e expande para 25 ondas (15/25)!
                    if (_faseAtual != null && _faseAtual.TemParteSecretaPosOnda15 && !_emParteSecreta && _faseAtual.ParteSecreta != null)
                    {
                        _emParteSecreta = true;
                        _transicaoEmAndamento = true;
                        ParteDaFase secreta = _faseAtual.ParteSecreta;

                        CentralDeAvisos.AvisarTransicaoFase(
                            secreta.NomeExibido,
                            secreta.CorTitulo,
                            aoNoPicoBranco: () =>
                            {
                                _parteAtiva = secreta;
                                caminho?.AplicarParteDaFase(secreta);
                                totalOndas = _faseAtual.OndasComSecreto;
                                CentralDeAvisos.AvisarTotalOndasAlterado(_ondaAtual, totalOndas);
                            },
                            aoConcluir: () =>
                            {
                                _transicaoEmAndamento = false;
                                if (!_jogoEncerrado)
                                    _rotinaCountdown = StartCoroutine(ContagemRegressivaProximaOnda());
                            });
                        return;
                    }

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
            _transicaoEmAndamento = false;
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
