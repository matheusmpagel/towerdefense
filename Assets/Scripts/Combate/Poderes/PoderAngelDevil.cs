using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Toque da Vida: Rouba anos de vida: cada abate guarda o ouro do inimigo como anos; com 60 anos, cura 1 da base. A cada 10 ataques, o toque deixa o alvo lento.
    /// </summary>
    public class PoderAngelDevil : PoderPersonagem
    {
        private int _anos;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (CadaN(disparos, 10)) Lentidao(alvo, 0.4f, 2f);
        }

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (!SegundoPoderDesbloqueado) return;
            _anos += Mathf.Max(1, recompensaOuro);
            if (_anos < 60) return;
            _anos -= 60;
            Anunciar();
            CurarBase(1);
        }
    }
}
