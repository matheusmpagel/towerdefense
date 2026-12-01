using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Ruoye: A cada 6 ataques, a faixa Ruoye amarra o alvo por 1s. A cada 12 abates, a bênção do príncipe cura 1 da base.
    /// </summary>
    public class PoderXieLian : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (CadaN(disparos, 6)) Parar(alvo, 1f);
        }

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (!SegundoPoderDesbloqueado || !CadaN(abates, 12)) return;
            Anunciar();
            CurarBase(1);
        }
    }
}
