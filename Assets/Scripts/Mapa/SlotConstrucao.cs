using UnityEngine;
using TowerDefense.Visual;

namespace TowerDefense.Mapa
{
    /// <summary>
    /// Espaço clicável ao longo do mapa onde o jogador pode construir uma torre.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class SlotConstrucao : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private bool _ocupado;

        private static readonly Color CorLivre = new Color(0.32f, 0.36f, 0.44f, 0.75f);
        private static readonly Color CorHoverValido = new Color(0.32f, 0.75f, 0.48f, 0.9f);
        private static readonly Color CorHoverSemOuro = new Color(0.82f, 0.28f, 0.28f, 0.9f);
        private static readonly Color CorOcupado = new Color(0.16f, 0.18f, 0.22f, 0.6f);

        public bool EstaOcupado => _ocupado;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _renderer.sprite = FabricaSprites.Quadrado;
            _renderer.color = CorLivre;
            _renderer.sortingOrder = 1;

            var col = GetComponent<BoxCollider2D>();
            col.size = Vector2.one;
            col.isTrigger = true;
        }

        public void MarcarOcupado()
        {
            _ocupado = true;
            if (_renderer != null)
                _renderer.color = CorOcupado;
        }

        public void Liberar()
        {
            _ocupado = false;
            if (_renderer != null)
                _renderer.color = CorLivre;
        }

        public void DefinirDestaque(bool destacado, bool podeComprar)
        {
            if (_ocupado || _renderer == null)
                return;

            if (!destacado)
                _renderer.color = CorLivre;
            else
                _renderer.color = podeComprar ? CorHoverValido : CorHoverSemOuro;
        }
    }
}
