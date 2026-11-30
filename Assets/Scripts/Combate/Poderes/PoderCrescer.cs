using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Fica mais forte a cada abate (dano permanente, com teto).
    /// </summary>
    public class PoderCrescer : PoderPersonagem
    {
        [SerializeField] private int danoPorAbate = 1;
        [SerializeField] private int bonusMaximo = 30;
        [SerializeField] private int anunciarCadaNAbates = 5;

        private int _bonusAcumulado;

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (_bonusAcumulado >= bonusMaximo)
                return;

            int ganho = Mathf.Min(danoPorAbate, bonusMaximo - _bonusAcumulado);
            _bonusAcumulado += ganho;
            torre.AumentarDano(ganho);

            if (CadaN(abates, anunciarCadaNAbates))
                Anunciar();
        }
    }
}
