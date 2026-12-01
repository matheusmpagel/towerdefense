using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Canção da Lua: A cada 10 ataques canta: todos no alcance ficam bem lentos por 3s. A cada 15 abates, cura 1 da base.
    /// </summary>
    public class PoderColumbina : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (!CadaN(disparos, 10)) return;
            Anunciar();
            foreach (var x in InimigosNoAlcance())
                Lentidao(x, 0.3f, 3f);
        }

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (SegundoPoderDesbloqueado && CadaN(abates, 15)) CurarBase(1);
        }
    }
}
