using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Tusk: Evolui do Act 1 ao Act 4 a cada 10 abates: +25% de dano por Act. No Act 4, a rotação infinita deixa o alvo lento.
    /// </summary>
    public class PoderJohnnyJoestar : PoderPersonagem
    {
        private int _ato = 1;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (_ato > 1) Ferir(alvo, Dano(0.25f * (_ato - 1)));
            if (SegundoPoderDesbloqueado && _ato >= 4) Lentidao(alvo, 0.7f, 1f);
        }

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            int atoMaximo = SegundoPoderDesbloqueado ? 4 : 3;
            int novo = Mathf.Min(atoMaximo, 1 + abates / 10);
            if (novo == _ato) return;
            _ato = novo;
            CentralDeAvisos.AvisarPoderAtivado(torre, $"Tusk Act {_ato}");
        }
    }
}
