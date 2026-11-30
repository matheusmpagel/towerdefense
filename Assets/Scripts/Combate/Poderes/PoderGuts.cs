using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Armadura Berserker: Quando a base é atingida (e a cada 5 ondas, no Eclipse) veste a armadura por 8s: dano dobrado e a Dragon Slayer acerta todos perto do alvo.
    /// </summary>
    public class PoderGuts : PoderPersonagem
    {
        private float _armaduraAte;

        protected override void AoBaseAtingida(int dano) => Vestir();

        protected override void AoOndaIniciada(int numero, int total)
        {
            if (numero % 5 == 0) Vestir();
        }

        private void Vestir()
        {
            if (Time.time < _armaduraAte) return;
            _armaduraAte = Time.time + 8f;
            Anunciar();
        }

        protected override void AoDisparar(Inimigo alvo)
        {
            if (Time.time >= _armaduraAte) return;
            Vector3 centro = alvo.transform.position;
            Ferir(alvo, Dano(1f));
            foreach (var x in Perto(centro, 1.5f))
                if (x != alvo) Ferir(x, Dano(0.8f));
        }
    }
}
