using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Restrição Nível Zero: Quando a base é atingida, libera o selo por 8s: dispara as duas pistolas (dano dobrado) e cada abate absorve a alma (+1 de dano permanente).
    /// </summary>
    public class PoderAlucard : PoderPersonagem
    {
        private float _liberadoAte;

        private bool Liberado => Time.time < _liberadoAte;

        protected override void AoBaseAtingida(int dano)
        {
            _liberadoAte = Time.time + 8f;
            Anunciar();
        }

        protected override void AoDisparar(Inimigo alvo)
        {
            if (Liberado) Ferir(alvo, Dano(1f));
        }

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (SegundoPoderDesbloqueado && Liberado) torre.AumentarDano(1);
        }
    }
}
