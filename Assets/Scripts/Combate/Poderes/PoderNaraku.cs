using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Miasma: Cada ataque espalha miasma em todos no alcance (dano pequeno). Absorve os primeiros 10 abates: +1 de dano cada.
    /// </summary>
    public class PoderNaraku : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            foreach (var x in InimigosNoAlcance())
                if (x != alvo) Ferir(x, Dano(0.1f));
        }

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (abates <= 10) torre.AumentarDano(1);
            if (CadaN(abates, 10)) Anunciar();
        }
    }
}
