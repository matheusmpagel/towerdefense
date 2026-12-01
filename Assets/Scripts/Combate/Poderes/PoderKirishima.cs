using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Red Riot Unbreakable: Quando a base é atingida, endurece e devolve a vida perdida (recarga de 30s). Depois disso, +50% de dano por 5s.
    /// </summary>
    public class PoderKirishima : PoderPersonagem
    {
        private float _prontoEm;
        private float _durezaAte;

        protected override void AoBaseAtingida(int dano)
        {
            if (Time.time < _prontoEm) return;
            _prontoEm = Time.time + 30f;
            _durezaAte = Time.time + 5f;
            Anunciar();
            if (SegundoPoderDesbloqueado)
                CurarBase(dano);
        }

        protected override void AoDisparar(Inimigo alvo)
        {
            if (Time.time < _durezaAte) Ferir(alvo, Dano(0.5f));
        }
    }
}
