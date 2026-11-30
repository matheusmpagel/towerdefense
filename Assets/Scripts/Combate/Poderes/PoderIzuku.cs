using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Detroit Smash 100%: O One For All sobe 5% a cada ataque e dá metade disso de dano extra. Em 100%, Detroit Smash: dano 4x no alvo e 1x em volta, e volta para 20%.
    /// </summary>
    public class PoderIzuku : PoderPersonagem
    {
        private int _porcento = 5;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (_porcento >= 100)
            {
                Anunciar();
                Vector3 centro = alvo.transform.position;
                Ferir(alvo, Dano(4f));
                foreach (var x in Perto(centro, 1.5f))
                    if (x != alvo) Ferir(x, Dano(1f));
                _porcento = 20;
                return;
            }
            Ferir(alvo, Dano(_porcento / 200f));
            _porcento = Mathf.Min(100, _porcento + 5);
        }
    }
}
