using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Ataca vários inimigos ao mesmo tempo: cada disparo também atinge outros no alcance.
    /// </summary>
    public class PoderAlvosExtras : PoderPersonagem
    {
        [SerializeField] private int alvosExtras = 2;
        [SerializeField] private float multiplicadorDano = 0.7f;
        [SerializeField] private int anunciarCadaNDisparos = 10;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (CadaN(disparos, anunciarCadaNDisparos))
                Anunciar();

            int restantes = alvosExtras;
            foreach (var inimigo in InimigosNoAlcance())
            {
                if (restantes <= 0) break;
                if (inimigo == alvo) continue;
                Ferir(inimigo, Dano(multiplicadorDano));
                restantes--;
            }
        }
    }
}
