using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Borboletas Prateadas: Cada abate solta 2 borboletas que atacam inimigos aleatórios no alcance (no máximo uma revoada por segundo).
    /// </summary>
    public class PoderHuaCheng : PoderPersonagem
    {
        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (Time.time < _proximaRevoada) return;
            var inimigos = InimigosNoAlcance();
            if (inimigos.Count == 0) return;
            _proximaRevoada = Time.time + 1f;
            if (CadaN(abates, 5)) Anunciar();
            for (int k = 0; k < 2; k++)
                Ferir(Aleatorio(inimigos), Dano(0.4f));
        }
    }
}
