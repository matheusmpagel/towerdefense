using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Black Flash: 12% de chance por golpe de acertar um Black Flash (dano 2,5x). Depois de um, entra na zona por 5s e a chance sobe para 35%.
    /// </summary>
    public class PoderItadori : PoderPersonagem
    {
        private float _zonaAte;

        protected override void AoDisparar(Inimigo alvo)
        {
            float chance = Time.time < _zonaAte ? 0.35f : 0.12f;
            if (Random.value > chance) return;
            Anunciar();
            Ferir(alvo, Dano(2.5f));
            _zonaAte = Time.time + 5f;
        }
    }
}
