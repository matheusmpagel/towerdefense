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
        // TEMPORÁRIO PARA TESTE: 1 milhão de ouro inicial (reverter para 100 depois)
        [SerializeField] private int ouroInicial = 1000000;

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
            CentralDeAvisos.OnTorreAtualizada += AoTorreAtualizada;
            CentralDeAvisos.OnTorreVendida += AoTorreVendida;
            CentralDeAvisos.OnOuroBonus += AoOuroBonus;
            CentralDeAvisos.OnOndaConcluida += AoOndaConcluida;
        }

        private void OnDisable()
        {
            CentralDeAvisos.OnInimigoMorreu -= AoInimigoMorreu;
            CentralDeAvisos.OnTorreConstruida -= AoTorreConstruida;
            CentralDeAvisos.OnTorreAtualizada -= AoTorreAtualizada;
            CentralDeAvisos.OnTorreVendida -= AoTorreVendida;
            CentralDeAvisos.OnOuroBonus -= AoOuroBonus;
            CentralDeAvisos.OnOndaConcluida -= AoOndaConcluida;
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

        private void AoTorreAtualizada(Torre torre, int custoUpgrade)
        {
            _ouroAtual = Mathf.Max(0, _ouroAtual - custoUpgrade);
            CentralDeAvisos.AvisarOuroAlterado(_ouroAtual);
        }

        private void AoOuroBonus(Torre torre, int quantidade)
        {
            _ouroAtual += quantidade;
            CentralDeAvisos.AvisarOuroAlterado(_ouroAtual);
        }

        private void AoTorreVendida(Torre torre, int valorReembolso)
        {
            _ouroAtual += valorReembolso;
            CentralDeAvisos.AvisarOuroAlterado(_ouroAtual);
        }

        private void AoOndaConcluida(int numeroOnda)
        {
            GerenciadorDeEstrelas.AdicionarEstrelas(GerenciadorDeEstrelas.EstrelasPorOndaConcluida);
        }
    }
}
