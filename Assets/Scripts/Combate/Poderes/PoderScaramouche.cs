using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Kyougen: Cinco Cerimônias: A cada 4 ataques, 5 rajadas de vento caem em inimigos aleatórios do alcance e os deixam lentos.
    /// </summary>
    public class PoderScaramouche : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 4)) return;
            Anunciar();
            var inimigos = InimigosNoAlcance();
            for (int k = 0; k < 5 && inimigos.Count > 0; k++)
            {
                var x = Aleatorio(inimigos);
                Ferir(x, Dano(0.3f));
                Lentidao(x, 0.7f, 1.5f);
            }
        }
    }
}
