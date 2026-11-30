using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Arise: Cada abate levanta um soldado das sombras (até 10). A cada ataque, cada soldado golpeia um inimigo aleatório.
    /// </summary>
    public class PoderJinWoo : PoderPersonagem
    {
        private int _sombras;

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (_sombras >= 10) return;
            _sombras++;
            if (_sombras % 5 == 0) Anunciar();
        }

        protected override void AoDisparar(Inimigo alvo)
        {
            var inimigos = InimigosNoAlcance();
            for (int k = 0; k < _sombras && inimigos.Count > 0; k++)
                Ferir(Aleatorio(inimigos), Dano(0.2f));
        }
    }
}
