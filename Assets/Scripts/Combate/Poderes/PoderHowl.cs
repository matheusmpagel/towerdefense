using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Calcifer: Quanto mais inimigos no alcance, mais forte o fogo: +15% de dano por inimigo além do alvo.
    /// </summary>
    public class PoderHowl : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            int quantidade = InimigosNoAlcance().Count;
            if (quantidade > 1) Ferir(alvo, Dano(0.15f * (quantidade - 1)));
            if (quantidade >= 6 && CadaN(disparos, 6)) Anunciar();
        }
    }
}
