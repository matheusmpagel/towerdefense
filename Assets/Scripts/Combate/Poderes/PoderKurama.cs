using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Leque do Tengu: A cada 5 ataques, uma ventania atinge todos no alcance e os prende no lugar por 1s.
    /// </summary>
    public class PoderKurama : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 5)) return;
            Anunciar();
            foreach (var x in InimigosNoAlcance())
            {
                Ferir(x, Dano(0.4f));
                Parar(x, 1f);
            }
        }
    }
}
