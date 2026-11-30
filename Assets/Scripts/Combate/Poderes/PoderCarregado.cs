using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Ataque carregado. Cada disparo carrega a barra; cheia, o tiro causa dano enorme
    /// no alvo e dano menor em todos no alcance.
    /// </summary>
    public class PoderCarregado : PoderPersonagem
    {
        [SerializeField] private int cargaPorDisparo = 20;
        [SerializeField] private float multiplicadorAlvo = 4f;
        [SerializeField] private float multiplicadorArea = 1.5f;

        private int _carga;

        protected override void AoDisparar(Inimigo alvo)
        {
            _carga += cargaPorDisparo;
            if (_carga < 100)
                return;

            _carga = 0;
            Anunciar();
            Ferir(alvo, Dano(multiplicadorAlvo));

            foreach (var inimigo in InimigosNoAlcance())
            {
                if (inimigo != alvo)
                    Ferir(inimigo, Dano(multiplicadorArea));
            }
        }
    }
}
