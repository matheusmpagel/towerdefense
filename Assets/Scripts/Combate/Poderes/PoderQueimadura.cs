using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Fogo que continua queimando: cada tiro deixa o alvo queimando por alguns segundos
    /// e respinga em quem está perto dele.
    /// </summary>
    public class PoderQueimadura : PoderPersonagem
    {
        [SerializeField] private int ticks = 3;
        [SerializeField] private float intervaloTick = 0.5f;
        [SerializeField] private float multiplicadorTick = 0.2f;
        [SerializeField] private float raioRespingo = 1.0f;
        [SerializeField] private float multiplicadorRespingo = 0.5f;
        [SerializeField] private int anunciarCadaNDisparos = 10;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (CadaN(disparos, anunciarCadaNDisparos))
                Anunciar();

            foreach (var inimigo in InimigosNoAlcance())
            {
                if (inimigo != alvo &&
                    Vector2.Distance(inimigo.transform.position, alvo.transform.position) <= raioRespingo)
                {
                    Ferir(inimigo, Dano(multiplicadorRespingo));
                }
            }

            StartCoroutine(RotinaQueimar(alvo));
        }

        private IEnumerator RotinaQueimar(Inimigo alvo)
        {
            var espera = new WaitForSeconds(intervaloTick);
            for (int i = 0; i < ticks && jogoAtivo; i++)
            {
                yield return espera;
                if (alvo == null || !alvo.EstaVivo) yield break;
                Ferir(alvo, Dano(multiplicadorTick));
            }
        }
    }
}
