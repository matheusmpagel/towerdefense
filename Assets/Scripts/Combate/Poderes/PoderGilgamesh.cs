using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Enuma Elish: Gate of Babylon: cada ataque dispara 3 tesouros em inimigos aleatórios. A cada 25 ataques, Enuma Elish: dano 5x em todos no alcance.
    /// </summary>
    public class PoderGilgamesh : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            var inimigos = InimigosNoAlcance();
            for (int k = 0; k < 3 && inimigos.Count > 0; k++)
                Ferir(Aleatorio(inimigos), Dano(0.4f));

            if (!SegundoPoderDesbloqueado || !CadaN(disparos, 25)) return;
            Anunciar();
            foreach (var x in InimigosNoAlcance())
                Ferir(x, Dano(5f));
        }
    }
}
