using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Para o tempo dos inimigos no alcance: onda sem dano com lentidão total.
    /// </summary>
    public class PoderPararTempo : PoderOnda
    {
        protected override void Awake()
        {
            base.Awake();
            cadaNDisparos = 10;
            multiplicadorDano = 0f;
            fatorLentidao = 0f;
            duracaoLentidao = 2.5f;
        }
    }
}
