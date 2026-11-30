using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Ataque em Sequência: Cada golpe seguido no mesmo alvo soma +20% de dano (até +100%). Trocar de alvo zera a sequência.
    /// </summary>
    public class PoderKuga : PoderPersonagem
    {
        private Inimigo _ultimo;
        private int _sequencia;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (alvo == _ultimo)
            {
                _sequencia = Mathf.Min(5, _sequencia + 1);
                if (_sequencia == 5 && CadaN(disparos, 5)) Anunciar();
            }
            else
            {
                _ultimo = alvo;
                _sequencia = 0;
            }
            if (_sequencia > 0) Ferir(alvo, Dano(0.2f * _sequencia));
        }
    }
}
