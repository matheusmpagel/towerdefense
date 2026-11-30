using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Zandatsu: Quando o alvo fica abaixo de 20% de vida, corta e elimina na hora; os 3 ataques seguintes causam +50% de dano.
    /// </summary>
    public class PoderRaidenMGR : PoderPersonagem
    {
        private int _turbinados;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (_turbinados > 0)
            {
                _turbinados--;
                Ferir(alvo, Dano(0.5f));
            }

            if (!alvo.EstaVivo || Resistente(alvo) || FracaoVida(alvo) > 0.2f) return;
            Anunciar();
            Executar(alvo);
            _turbinados = 3;
        }
    }
}
