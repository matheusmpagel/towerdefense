using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Super Dedução: Detetive: no início de cada onda revela quantos inimigos vêm. Quase não causa dano, mas cada inimigo que ele examina fica exposto e leva +50% de dano de TODAS as torres.
    /// </summary>
    public class PoderRanpo : PoderPersonagem
    {
        private readonly HashSet<Inimigo> _deduzidos = new HashSet<Inimigo>();
        private static bool _aplicandoBonus;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetarEstadoEstatico()
        {
            _aplicandoBonus = false;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _deduzidos.Clear();
        }

        protected override void AoOndaIniciada(int numero, int total)
        {
            CentralDeAvisos.PublicarLog($"[Poder] Ranpo deduziu: a onda {numero} terá {total} inimigos");
        }

        protected override void AoDisparar(Inimigo alvo)
        {
            if (!SegundoPoderDesbloqueado) return;
            if (_deduzidos.Add(alvo) && CadaN(_deduzidos.Count, 5)) Anunciar();
        }

        // Escuta o dano de qualquer torre: se o inimigo foi deduzido, soma +50% (neutro e sem cascata entre múltiplos Ranpos).
        protected override void AoQualquerDano(Inimigo inimigo, int dano, int vidaRestante)
        {
            if (vidaRestante <= 0)
            {
                _deduzidos.Remove(inimigo);
                return;
            }
            if (!SegundoPoderDesbloqueado || _aplicandoBonus || dano <= 0 || !_deduzidos.Contains(inimigo)) return;

            int bonus = Mathf.Max(1, Mathf.RoundToInt(dano * 0.5f));
            _aplicandoBonus = true;
            try
            {
                inimigo.ReceberDano(bonus);
            }
            finally
            {
                _aplicandoBonus = false;
            }
        }
    }
}
