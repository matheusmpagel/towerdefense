using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Combate.Poderes
{
    /// <summary>
    /// Adaptação: Se adapta a cada tipo de inimigo: +5% de dano contra aquele tipo a cada golpe, até +100%.
    /// </summary>
    public class PoderMahoraga : PoderPersonagem
    {
        private readonly Dictionary<string, int> _adaptacao = new Dictionary<string, int>();

        protected override void AoDisparar(Inimigo alvo)
        {
            string tipo = alvo.NomeInimigo ?? "";
            _adaptacao.TryGetValue(tipo, out int nivel);
            if (nivel > 0) Ferir(alvo, Dano(0.05f * nivel));
            if (nivel >= 20) return;
            _adaptacao[tipo] = nivel + 1;
            if (nivel + 1 == 20) Anunciar();
        }
    }
}
