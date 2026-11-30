using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Borboletas Prateadas: Cada abate solta 3 borboletas que atacam inimigos aleatórios no alcance (e podem abater outros, soltando mais borboletas).
    /// </summary>
    public class PoderHuaCheng : PoderPersonagem
    {
        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            var inimigos = InimigosNoAlcance();
            if (inimigos.Count == 0) return;
            if (CadaN(abates, 5)) Anunciar();
            for (int k = 0; k < 3; k++)
                Ferir(Aleatorio(inimigos), Dano(0.5f));
        }
    }
}
