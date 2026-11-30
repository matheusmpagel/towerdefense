using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Cura a base: a cada N abates publica OnBaseCurada; o gerenciador da base escuta.
    /// </summary>
    public class PoderCuraBase : PoderPersonagem
    {
        [SerializeField] private int cadaNAbates = 8;
        [SerializeField] private int cura = 1;

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (!CadaN(abates, cadaNAbates))
                return;

            Anunciar();
            CentralDeAvisos.AvisarBaseCurada(cura);
        }
    }
}
