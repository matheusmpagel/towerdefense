using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Gear 5: Quando a base é atingida (e a cada 3 ondas) ativa o Gear 5 por 8s: dano dobrado e cada golpe deixa o inimigo de borracha, parado por 0,5s.
    /// </summary>
    public class PoderLuffy : PoderPersonagem
    {
        private float _gearAte;

        protected override void AoBaseAtingida(int dano) => Ativar();

        protected override void AoOndaIniciada(int numero, int total)
        {
            if (numero % 3 == 0) Ativar();
        }

        private void Ativar()
        {
            if (Time.time < _gearAte) return;
            _gearAte = Time.time + 8f;
            Anunciar();
        }

        protected override void AoDisparar(Inimigo alvo)
        {
            if (Time.time >= _gearAte) return;
            Ferir(alvo, Dano(1f));
            Parar(alvo, 0.5f);
        }
    }
}
