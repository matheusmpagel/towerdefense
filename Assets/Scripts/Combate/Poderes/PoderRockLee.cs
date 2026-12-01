using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Oito Portões: A cada 8 abates abre um portão (+10% de dano cada). No oitavo, Portão da Morte: dano 3x por 10s e depois os portões se fecham.
    /// </summary>
    public class PoderRockLee : PoderPersonagem
    {
        private int _portoes;
        private float _morteAte;

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            int maxPortoes = SegundoPoderDesbloqueado ? 8 : 7;
            if (_portoes >= maxPortoes || !CadaN(abates, 8)) return;
            _portoes++;
            CentralDeAvisos.AvisarPoderAtivado(torre, $"Portão {_portoes} aberto");
            if (_portoes == 8)
            {
                _morteAte = Time.time + 10f;
                Anunciar();
            }
        }

        protected override void AoDisparar(Inimigo alvo)
        {
            if (_portoes == 8 && Time.time >= _morteAte)
            {
                _portoes = 0;
                return;
            }
            float extra = _portoes == 8 ? 2f : 0.1f * _portoes;
            if (extra > 0f) Ferir(alvo, Dano(extra));
        }
    }
}
