using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Rosto Visto: O primeiro inimigo que entra no alcance viu o rosto dele: todo ataque também acerta esse inimigo com +150% de dano até ele morrer, onde quer que esteja.
    /// </summary>
    public class PoderScp096 : PoderPersonagem
    {
        private Inimigo _observador;

        protected override void AoInimigoEntrouNoAlcance(Inimigo inimigo)
        {
            if (_observador != null && _observador.EstaVivo) return;
            _observador = inimigo;
            Anunciar();
        }

        protected override void AoDisparar(Inimigo alvo)
        {
            if (_observador != null && _observador.EstaVivo)
                Ferir(_observador, Dano(1.5f));
        }
    }
}
