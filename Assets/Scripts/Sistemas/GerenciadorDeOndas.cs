using System.Collections;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Core;
using TowerDefense.Mapa;

namespace TowerDefense.Sistemas
{
    /// <summary>
    /// Controla a geração das ondas usando apenas um tipo de inimigo (círculo).
    /// Não possui Update(): conta inimigos restantes reagindo aos eventos de morte e chegada na base.
    /// </summary>
    public class GerenciadorDeOndas : MonoBehaviour
    {
        [Header("Referências")]
        [SerializeField] private Caminho caminho;

        [Header("Configuração das Ondas")]
        [SerializeField] private int totalOndas = 5;
        [SerializeField] private int inimigosBasePorOnda = 5;
        [SerializeField] private int incrementoInimigosPorOnda = 3;
        [SerializeField] private float intervaloSpawn = 0.85f;
        [SerializeField] private int vidaBaseInimigo = 35;
        [SerializeField] private float velocidadeBaseInimigo = 2.0f;
        [SerializeField] private int recompensaPorInimigo = 15;

        private int _ondaAtual;
        private int _inimigosRestantesNaOnda;
        private bool _ondaEmAndamento;
        private bool _jogoEncerrado;
        private Coroutine _rotinaSpawn;

        public int OndaAtual => _ondaAtual;
        public int TotalOndas => totalOndas;
        public bool OndaEmAndamento => _ondaEmAndamento;

        public void Configurar(Caminho caminhoMapa)
        {
            caminho = caminhoMapa;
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
            int vidaOnda = vidaBaseInimigo + (_ondaAtual - 1) * 15;
            float velocidadeOnda = velocidadeBaseInimigo + (_ondaAtual - 1) * 0.2f;
            float intervaloAtual = Mathf.Max(0.35f, intervaloSpawn - (_ondaAtual - 1) * 0.08f);
            var espera = new WaitForSeconds(intervaloAtual);

            for (int i = 0; i < quantidade; i++)
            {
                if (_jogoEncerrado)
                    yield break;

                CriarInimigo(i + 1, vidaOnda, velocidadeOnda);
                yield return espera;
            }

            _rotinaSpawn = null;
        }

        private void CriarInimigo(int indice, int vida, float velocidade)
        {
            var obj = new GameObject($"Inimigo_O{_ondaAtual}_{indice}");
            obj.transform.localScale = new Vector3(0.68f, 0.68f, 1f);

            var inimigo = obj.AddComponent<Inimigo>();
            inimigo.Inicializar(caminho.Pontos, vida, velocidade, recompensaPorInimigo, 1);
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
