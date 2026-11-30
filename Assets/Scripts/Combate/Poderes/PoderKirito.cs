using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Starburst Stream: A cada 8 ataques, combo de 16 golpes com as duas espadas; se o alvo cair, passa para o próximo.
    /// </summary>
    public class PoderKirito : PoderPersonagem
    {
        private bool _emCombo;

        protected override void AoDisparar(Inimigo alvo)
        {
            if (!_emCombo && CadaN(disparos, 8))
                StartCoroutine(Combo(alvo));
        }

        private IEnumerator Combo(Inimigo alvo)
        {
            _emCombo = true;
            Anunciar();
            var espera = new WaitForSeconds(0.05f);
            for (int k = 0; k < 16 && jogoAtivo; k++)
            {
                if (alvo == null || !alvo.EstaVivo)
                {
                    alvo = MaisAvancado(InimigosNoAlcance());
                    if (alvo == null) break;
                }
                Ferir(alvo, Dano(0.3f));
                yield return espera;
            }
            _emCombo = false;
        }
    }
}
