using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Bala Teleguiada: Cada tiro faz curva e também acerta o inimigo com mais vida no alcance. A cada 8 tiros, disparo certeiro de dano 2x nele.
    /// </summary>
    public class PoderLadyNagant : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            var forte = MaisForte(InimigosNoAlcance());
            if (forte == null) return;
            if (forte != alvo) Ferir(forte, Dano(0.8f));
            if (!SegundoPoderDesbloqueado || !CadaN(disparos, 8)) return;
            Anunciar();
            Ferir(forte, Dano(2f));
        }
    }
}
