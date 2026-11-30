using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Core;

namespace TowerDefense.Sistemas
{
    /// <summary>
    /// Controla o ouro do jogador de forma 100% orientada a eventos.
    /// Não possui Update(): reage a mortes de inimigos e construções de torres.
    /// </summary>
    public class GerenciadorDeEconomia : MonoBehaviour
    {
        [SerializeField] private int ouroInicial = 100;

        private int _ouroAtual;

        public int OuroAtual => _ouroAtual;

        private void Awake()
        {
            _ouroAtual = ouroInicial;
        }

        private void OnEnable()
        {
            CentralDeAvisos.OnInimigoMorreu += AoInimigoMorreu;
            CentralDeAvisos.OnTorreConstruida += AoTorreConstruida;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnInimigoMorreu -= AoInimigoMorreu;
            CentralDeAvisos.OnTorreConstruida -= AoTorreConstruida;
        }

        private void Start()
        {
            CentralDeAvisos.AvisarOuroAlterado(_ouroAtual);
        }

        private void AoInimigoMorreu(Inimigo inimigo, int recompensaOuro)
        {
            _ouroAtual += recompensaOuro;
            CentralDeAvisos.AvisarOuroAlterado(_ouroAtual);
        }

        private void AoTorreConstruida(Torre torre, int custo)
        {
            _ouroAtual = Mathf.Max(0, _ouroAtual - custo);
            CentralDeAvisos.AvisarOuroAlterado(_ouroAtual);
        }
    }
}
