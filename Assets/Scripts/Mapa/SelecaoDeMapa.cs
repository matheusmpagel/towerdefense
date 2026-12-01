using UnityEngine;
using TowerDefense.Combate;

namespace TowerDefense.Mapa
{
    /// <summary>
    /// Guarda o mapa escolhido na tela de seleção para a próxima partida.
    /// Continua valendo ao reiniciar com [R] ou "Jogar Novamente".
    /// </summary>
    public static class SelecaoDeMapa
    {
        /// <summary>Elemento escolhido; null = sortear a cada partida.</summary>
        public static Elemento? ElementoEscolhido { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetarSelecao()
        {
            ElementoEscolhido = null;
        }

        public static void Escolher(Elemento elemento) => ElementoEscolhido = elemento;

        public static void EscolherAleatorio() => ElementoEscolhido = null;
    }
}
