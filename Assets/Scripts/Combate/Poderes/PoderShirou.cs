using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Unlimited Blade Works: Cada ataque guarda uma espada; com 10 guardadas, todas caem de uma vez em inimigos aleatórios.
    /// </summary>
    public class PoderShirou : PoderPersonagem
    {
        private int _espadas;

        protected override void AoDisparar(Inimigo alvo)
        {
            _espadas++;
            if (_espadas < 10) return;
            _espadas = 0;
            Anunciar();
            var inimigos = InimigosNoAlcance();
            for (int k = 0; k < 10 && inimigos.Count > 0; k++)
                Ferir(Aleatorio(inimigos), Dano(0.5f));
        }
    }
}
