using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Ferida do Vento: A cada 5 ataques, golpe em todos no alcance. Contra Boss vira Bakuryuha: dano 2,5x.
    /// </summary>
    public class PoderInuyasha : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 5)) return;
            Anunciar();
            foreach (var x in InimigosNoAlcance())
                Ferir(x, Dano(x.EhBoss ? 2.5f : 1f));
        }
    }
}
