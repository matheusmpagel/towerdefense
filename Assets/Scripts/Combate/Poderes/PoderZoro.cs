using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Santoryu: Três espadas: cada ataque também corta mais 2 inimigos. A cada 15 ataques, Asura: três cortes em todos no alcance.
    /// </summary>
    public class PoderZoro : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            int extras = 2;
            foreach (var x in InimigosNoAlcance())
            {
                if (extras == 0) break;
                if (x == alvo) continue;
                Ferir(x, Dano(0.5f));
                extras--;
            }

            if (!SegundoPoderDesbloqueado || !CadaN(disparos, 15)) return;
            CentralDeAvisos.AvisarPoderAtivado(torre, "Asura");
            foreach (var x in InimigosNoAlcance())
                for (int k = 0; k < 3; k++)
                    Ferir(x, Dano(0.8f));
        }
    }
}
