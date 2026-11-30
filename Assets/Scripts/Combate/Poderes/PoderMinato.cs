using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Hiraishin: Cada ataque crava uma kunai no alvo. A cada 6 ataques, teleporta entre todas as kunais e golpeia cada inimigo marcado.
    /// </summary>
    public class PoderMinato : PoderPersonagem
    {
        private readonly List<Inimigo> _kunais = new List<Inimigo>();

        protected override void AoDisparar(Inimigo alvo)
        {
            if (!_kunais.Contains(alvo)) _kunais.Add(alvo);
            if (!CadaN(disparos, 6)) return;

            Anunciar();
            var marcados = new List<Inimigo>(_kunais);
            _kunais.Clear();
            foreach (var x in marcados)
                Ferir(x, Dano(1.2f));
        }
    }
}
