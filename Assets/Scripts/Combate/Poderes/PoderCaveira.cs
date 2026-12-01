using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Interrogatório: Passos Silenciosos: o primeiro ataque em cada inimigo causa dano dobrado. A cada 3 abates interroga: ouro triplo e o próximo inimigo a surgir entra lento.
    /// </summary>
    public class PoderCaveira : PoderPersonagem
    {
        private readonly HashSet<Inimigo> _jaAtacados = new HashSet<Inimigo>();
        private bool _marcarProximo;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (_jaAtacados.Add(alvo))
                Ferir(alvo, Dano(1f));
        }

        protected override void AoAbaterInimigo(Inimigo inimigo, int recompensaOuro)
        {
            _jaAtacados.Remove(inimigo);
            if (!SegundoPoderDesbloqueado || !CadaN(abates, 3)) return;
            Anunciar();
            GanharOuro(recompensaOuro * 3);
            _marcarProximo = true;
        }

        protected override void AoInimigoSpawnado(Inimigo inimigo)
        {
            if (!_marcarProximo) return;
            _marcarProximo = false;
            Lentidao(inimigo, 0.5f, 4f);
        }
    }
}
