using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Decadência: Inimigo atingido começa a se desfazer: quando morre, a decadência pula para o inimigo mais próximo, em cadeia.
    /// </summary>
    public class PoderShigaraki : PoderPersonagem
    {
        private readonly HashSet<Inimigo> _decaindo = new HashSet<Inimigo>();

        protected override void AoDisparar(Inimigo alvo)
        {
            _decaindo.Add(alvo);
        }

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            if (inimigo == null || !_decaindo.Remove(inimigo)) return;

            Vector3 posicao = inimigo.transform.position;
            Inimigo proximo = null;
            float melhor = 1.8f;
            foreach (var x in InimigosNoAlcance())
            {
                float d = Vector2.Distance(x.transform.position, posicao);
                if (d < melhor) { melhor = d; proximo = x; }
            }
            if (proximo == null) return;

            if (CadaN(abates, 5)) Anunciar();
            _decaindo.Add(proximo);
            Ferir(proximo, Dano(1f));
        }
    }
}
