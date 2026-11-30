using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Restrição Nível Zero: Quando a base é atingida (8s) ou a cada 15 ataques (4s), libera o selo: dispara as duas pistolas (dano dobrado) e cada abate absorve a alma (+1 de dano permanente, até +10).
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

        private int _almas;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (!Liberado && CadaN(disparos, 15))
            {
                _liberadoAte = Time.time + 4f;
                Anunciar();
            }
            if (Liberado) Ferir(alvo, Dano(1f));
        }

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (!Liberado || _almas >= 10) return;
            _almas++;
            torre.AumentarDano(1);
        }
    }
}
