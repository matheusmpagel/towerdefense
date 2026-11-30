using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Fúria de Esparta: A fúria enche 10% por ataque e 25% quando a base é atingida. Cheia: 6s de modo berserker, dano 2,5x e as Lâminas do Caos acertam quem está em volta do alvo.
    /// </summary>
    public class PoderKratos : PoderPersonagem
    {
        private int _furia;
        private float _berserkerAte;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (Time.time < _berserkerAte)
            {
                Vector3 centro = alvo.transform.position;
                Ferir(alvo, Dano(1.5f));
                foreach (var x in Perto(centro, 1.2f))
                    if (x != alvo) Ferir(x, Dano(0.6f));
                return;
            }
            EncherFuria(10);
        }

        protected override void AoBaseAtingida(int dano) => EncherFuria(25);

        private void EncherFuria(int quantidade)
        {
            if (Time.time < _berserkerAte) return;
            _furia += quantidade;
            if (_furia < 100) return;
            _furia = 0;
            _berserkerAte = Time.time + 6f;
            Anunciar();
        }
    }
}
