using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Shine Aqua Illusion: Cada ataque congela o alvo por 0,4s (o mesmo inimigo só pode ser congelado de novo depois de 3s).
    /// </summary>
    public class PoderSailorMercury : PoderPersonagem
    {
        private readonly Dictionary<Inimigo, float> _imuneAte = new Dictionary<Inimigo, float>();

        protected override void AoDisparar(Inimigo alvo)
        {
            if (_imuneAte.TryGetValue(alvo, out float ate) && Time.time < ate) return;
            Parar(alvo, 0.4f);
            _imuneAte[alvo] = Time.time + 3f;
            if (CadaN(disparos, 10)) Anunciar();
        }

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            _imuneAte.Remove(inimigo);
        }
    }
}
