using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Super Dedução: Detetive: no início de cada onda revela quantos inimigos vêm. Quase não causa dano, mas cada inimigo que ele examina fica exposto e leva +40% de dano de TODAS as torres (com mais de um Ranpo, o bônus não soma).
    /// </summary>
    public class PoderRanpo : PoderPersonagem
    {
        // Compartilhado entre todos os Ranpo: o bônus não soma com dois no mapa.
        private static readonly HashSet<Inimigo> _deduzidos = new HashSet<Inimigo>();
        private static bool _aplicandoBonus;
        private static PoderRanpo _principal;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Resetar()
        {
            _deduzidos.Clear();
            _aplicandoBonus = false;
            _principal = null;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (_principal == null) _principal = this;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (_principal == this) _principal = null;
        }

        protected override void AoOndaIniciada(int numero, int total)
        {
            if (_principal != this) return;
            CentralDeAvisos.PublicarLog($"[Poder] Ranpo deduziu: a onda {numero} terá {total} inimigos");
        }

        protected override void AoDisparar(Inimigo alvo)
        {
            if (_deduzidos.Add(alvo) && CadaN(_deduzidos.Count, 5)) Anunciar();
        }

        // Escuta o dano de qualquer torre: se o inimigo foi deduzido, soma +40%.
        protected override void AoQualquerDano(Inimigo inimigo, int dano, int vidaRestante)
        {
            if (_principal != this) return;
            if (vidaRestante <= 0)
            {
                _deduzidos.Remove(inimigo);
                return;
            }
            if (_aplicandoBonus || !_deduzidos.Contains(inimigo)) return;

            _aplicandoBonus = true;
            Ferir(inimigo, Mathf.Max(1, dano * 2 / 5));
            _aplicandoBonus = false;
        }
    }
}
