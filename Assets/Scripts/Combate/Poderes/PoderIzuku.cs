using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Detroit Smash 100%: O One For All sobe 5% a cada ataque e dá esse tanto de dano extra. Em 100%, Detroit Smash: dano 5x no alvo e 1,5x em volta, e volta para 20%.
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
                Ferir(alvo, Dano(5f));
                foreach (var x in Perto(centro, 1.5f))
                    if (x != alvo) Ferir(x, Dano(1.5f));
                _porcento = 20;
                return;
            }
            Ferir(alvo, Dano(_porcento / 100f));
            _porcento = Mathf.Min(100, _porcento + 5);
        }
    }
}
