using System.Collections;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Core;
using TowerDefense.Mapa;

namespace TowerDefense.Sistemas
{
    /// <summary>
    /// Controla a geração das ondas instanciando o Prefab de Inimigo configurado via [SerializeField].
    /// Não possui Update(): conta inimigos restantes reagindo aos eventos de morte e chegada na base.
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

        private int _ondaAtual;
        private int _inimigosRestantesNaOnda;
        private bool _ondaEmAndamento;
        private bool _jogoEncerrado;
        private Coroutine _rotinaSpawn;

        public int OndaAtual => _ondaAtual;
        public int TotalOndas => totalOndas;
        public bool OndaEmAndamento => _ondaEmAndamento;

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
            CentralDeAvisos.OnJogoEncerrado += AoJogoEncerrado;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnInimigoMorreu -= AoInimigoFinalizado;
            CentralDeAvisos.OnInimigoChegouNaBase -= AoInimigoChegouNaBase;
            CentralDeAvisos.OnJogoEncerrado -= AoJogoEncerrado;
        }

        public void IniciarProximaOnda()
        {
            if (_jogoEncerrado || _ondaEmAndamento || _ondaAtual >= totalOndas)
                return;

            if (caminho == null)
                caminho = FindFirstObjectByType<Caminho>();

            if (caminho == null || caminho.Pontos == null || caminho.Pontos.Count < 2)
                return;

            _ondaAtual++;
            int quantidade = inimigosBasePorOnda + (_ondaAtual - 1) * incrementoInimigosPorOnda;
            _inimigosRestantesNaOnda = quantidade;
            _ondaEmAndamento = true;

            CentralDeAvisos.AvisarOndaIniciada(_ondaAtual, quantidade);
            _rotinaSpawn = StartCoroutine(SpawnarOnda(quantidade));
        }

        private IEnumerator SpawnarOnda(int quantidade)
        {
            int bonusVida = (_ondaAtual - 1) * bonusVidaPorOnda;
            float bonusVelocidade = (_ondaAtual - 1) * bonusVelocidadePorOnda;
            float intervaloAtual = Mathf.Max(0.3f, intervaloSpawn - (_ondaAtual - 1) * 0.07f);
            var espera = new WaitForSeconds(intervaloAtual);

            for (int i = 0; i < quantidade; i++)
            {
                if (_jogoEncerrado)
                    yield break;

                CriarInimigo(i + 1, bonusVida, bonusVelocidade);
                yield return espera;
            }

            _rotinaSpawn = null;
        }

        private void CriarInimigo(int indice, int bonusVida, float bonusVelocidade)
        {
            Inimigo inimigo;
            if (prefabInimigo != null)
            {
                inimigo = Instantiate(prefabInimigo, caminho.Pontos[0], Quaternion.identity);
                inimigo.name = $"{prefabInimigo.NomeInimigo}_O{_ondaAtual}_{indice}";
            }
            else
            {
                var obj = new GameObject($"Inimigo_O{_ondaAtual}_{indice}");
                inimigo = obj.AddComponent<Inimigo>();
            }

            inimigo.Inicializar(caminho.Pontos, bonusVida, bonusVelocidade);
        }

        private void AoInimigoFinalizado(Inimigo inimigo, int recompensa)
        {
            RegistrarSaidaDeInimigo();
        }

        private void AoInimigoChegouNaBase(Inimigo inimigo, int dano)
        {
            RegistrarSaidaDeInimigo();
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
            }
        }

        private void AoJogoEncerrado(bool vitoria)
        {
            _jogoEncerrado = true;
            _ondaEmAndamento = false;
            if (_rotinaSpawn != null)
            {
                StopCoroutine(_rotinaSpawn);
                _rotinaSpawn = null;
            }
        }
    }
}
