using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Modo berserker. Entra em fúria quando a base é atingida ou a cada N disparos.
    /// Durante a fúria, cada tiro causa dano extra.
    /// </summary>
    public class PoderFuria : PoderPersonagem
    {
        [SerializeField] private int cadaNDisparos = 8;
        [SerializeField] private bool ativaQuandoBaseAtingida = true;
        [SerializeField] private float duracao = 5f;
        [SerializeField] private float multiplicadorDano = 2f;

        private float _furiaAte;

        private bool EmFuria => Time.time < _furiaAte;

        protected override void AoBaseAtingida(int dano)
        {
            if (ativaQuandoBaseAtingida)
                EntrarEmFuria();
        }

        protected override void AoDisparar(Inimigo alvo)
        {
            if (!EmFuria && CadaN(disparos, cadaNDisparos))
                EntrarEmFuria();

            if (EmFuria)
                Ferir(alvo, Dano(multiplicadorDano - 1f));
        }

        private void EntrarEmFuria()
        {
            if (EmFuria) return;
            _furiaAte = Time.time + duracao;
            Anunciar();
        }
    }
}
