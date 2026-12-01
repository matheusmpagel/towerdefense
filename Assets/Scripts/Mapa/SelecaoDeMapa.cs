using UnityEngine;

namespace TowerDefense.Mapa
{
    /// <summary>
    /// Guarda a fase (1..5) e a dificuldade escolhidas na tela de seleção para a próxima partida.
    /// Continua valendo ao reiniciar com [R] ou "Jogar Novamente".
    /// </summary>
    public static class SelecaoDeMapa
    {
        public static int FaseEscolhida { get; private set; } = 1;
        public static DificuldadeJogo DificuldadeEscolhida { get; private set; } = DificuldadeJogo.Normal;

        public static DefinicaoFase DefinicaoAtual => ConfiguracaoDeFases.ObterFase(FaseEscolhida);
        public static float MultiplicadorVidaDificuldade => DificuldadeEscolhida.ObterMultiplicadorVida();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetarSelecao()
        {
            FaseEscolhida = 1;
            DificuldadeEscolhida = DificuldadeJogo.Normal;
        }

        public static void EscolherFase(int numeroFase)
        {
            FaseEscolhida = Mathf.Clamp(numeroFase, 1, ConfiguracaoDeFases.TotalFases);
        }

        public static void EscolherDificuldade(DificuldadeJogo dificuldade)
        {
            DificuldadeEscolhida = dificuldade;
        }

        public static DificuldadeJogo AlternarDificuldade()
        {
            DificuldadeEscolhida = DificuldadeEscolhida.Proxima();
            return DificuldadeEscolhida;
        }
    }
}
