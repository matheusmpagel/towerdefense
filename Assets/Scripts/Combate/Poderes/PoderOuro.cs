using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Rende ouro extra: a cada N abates publica OnOuroBonus; a economia escuta e soma.
    /// </summary>
    public class PoderOuro : PoderPersonagem
    {
        [SerializeField] private int cadaNAbates = 3;
        [SerializeField] private float multiplicadorRecompensa = 2f;

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (!CadaN(abates, cadaNAbates))
                return;

            Anunciar();
            int bonus = Mathf.Max(1, Mathf.RoundToInt(recompensaOuro * multiplicadorRecompensa));
            CentralDeAvisos.AvisarOuroBonus(torre, bonus);
        }
    }
}
