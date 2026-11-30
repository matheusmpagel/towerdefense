using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Railgun: Carrega 10% por ataque e 30% por abate; em 100%, disparo perfurante de dano 3x em todos no alcance.
    /// </summary>
    public class PoderSojourn : PoderPersonagem
    {
        private int _carga;

        protected override void AoDisparar(Inimigo alvo) => Carregar(10);

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro) => Carregar(30);

        private void Carregar(int quantidade)
        {
            _carga += quantidade;
            if (_carga < 100) return;
            _carga = 0;
            Anunciar();
            foreach (var x in InimigosNoAlcance())
                Ferir(x, Dano(3f));
        }
    }
}
