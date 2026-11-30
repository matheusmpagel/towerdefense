using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Star Platinum: The World: A cada 10 ataques para o tempo: todos no alcance ficam parados por 2,5s enquanto o Star Platinum dá 10 socos seguidos.
    /// </summary>
    public class PoderJotaro : PoderPersonagem
    {
        protected override void AoDisparar(Inimigo alvo)
        {
            if (CadaN(disparos, 10)) StartCoroutine(TempoParado(alvo));
        }

        private IEnumerator TempoParado(Inimigo alvo)
        {
            Anunciar();
            foreach (var x in InimigosNoAlcance())
                Parar(x, 2.5f);

            var espera = new WaitForSeconds(0.1f);
            for (int k = 0; k < 10 && jogoAtivo; k++)
            {
                if (alvo == null || !alvo.EstaVivo)
                {
                    alvo = MaisAvancado(InimigosNoAlcance());
                    if (alvo == null) yield break;
                }
                Ferir(alvo, Dano(0.25f));
                yield return espera;
            }
        }
    }
}
