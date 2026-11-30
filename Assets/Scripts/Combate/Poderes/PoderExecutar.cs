using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Elimina na hora inimigos fracos: abaixo do limiar de vida e não Boss, morre.
    /// </summary>
    public class PoderExecutar : PoderPersonagem
    {
        [SerializeField, Range(0f, 1f)] private float limiarVida = 0.25f;
        [SerializeField] private bool afetaBoss = false;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (!alvo.EstaVivo || (alvo.EhBoss && !afetaBoss))
                return;

            float fracao = alvo.VidaMaximaEfetiva > 0 ? (float)alvo.VidaAtual / alvo.VidaMaximaEfetiva : 1f;
            if (fracao > limiarVida)
                return;

            Anunciar();
            Ferir(alvo, alvo.VidaAtual * 10 + 1);
        }
    }
}
