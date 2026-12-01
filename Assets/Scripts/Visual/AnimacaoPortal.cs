using System.Collections;
using UnityEngine;

namespace TowerDefense.Visual
{
    /// <summary>
    /// Anima o portal de spawn em todas as fases usando o spritesheet pixel-art
    /// em Assets/Resources/Sprites/PortalSpawnSheet.png (8 quadros horizontais).
    /// Sem Update(): alterna quadros em corrotina leve com cache estático de Sprites.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class AnimacaoPortal : MonoBehaviour
    {
        public const string CaminhoRecursoSheet = "Sprites/PortalSpawnSheet";

        [SerializeField] private float quadrosPorSegundo = 10f;

        private static Sprite[] _quadrosCache;
        private SpriteRenderer _renderer;
        private Coroutine _rotina;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetarCache()
        {
            _quadrosCache = null;
        }

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            GarantirQuadros();
            if (_quadrosCache != null && _quadrosCache.Length > 0)
            {
                _renderer.sprite = _quadrosCache[0];
                _renderer.color = Color.white;
                _rotina = StartCoroutine(Animar());
            }
        }

        private void OnDisable()
        {
            if (_rotina != null)
            {
                StopCoroutine(_rotina);
                _rotina = null;
            }
        }

        private static void GarantirQuadros()
        {
            if (_quadrosCache != null && _quadrosCache.Length > 0 && _quadrosCache[0] != null)
                return;

            var textura = Resources.Load<Texture2D>(CaminhoRecursoSheet);
            if (textura == null)
                return;

            textura.filterMode = FilterMode.Point;
            textura.wrapMode = TextureWrapMode.Clamp;

            int alturaQuadro = textura.height;
            int totalQuadros = alturaQuadro > 0 ? Mathf.Max(1, textura.width / alturaQuadro) : 1;
            int larguraQuadro = textura.width / totalQuadros;
            if (larguraQuadro <= 0 || alturaQuadro <= 0)
                return;

            _quadrosCache = new Sprite[totalQuadros];
            for (int i = 0; i < totalQuadros; i++)
            {
                var rect = new Rect(i * larguraQuadro, 0f, larguraQuadro, alturaQuadro);
                _quadrosCache[i] = Sprite.Create(textura, rect, new Vector2(0.5f, 0.5f), alturaQuadro);
            }
        }

        private IEnumerator Animar()
        {
            float intervalo = 1f / Mathf.Max(1f, quadrosPorSegundo);
            var espera = new WaitForSeconds(intervalo);
            int indice = 0;

            while (true)
            {
                if (_quadrosCache != null && _quadrosCache.Length > 0)
                {
                    _renderer.sprite = _quadrosCache[indice];
                    indice = (indice + 1) % _quadrosCache.Length;
                }
                yield return espera;
            }
        }
    }
}
