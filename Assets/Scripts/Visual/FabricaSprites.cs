using UnityEngine;

namespace TowerDefense.Visual
{
    /// <summary>
    /// Gera e reutiliza sprites procedurais simples (quadrado, círculo e anel de alcance)
    /// em cache estático, evitando assets externos e alocações repetidas.
    /// </summary>
    public static class FabricaSprites
    {
        private static Sprite _quadrado;
        private static Sprite _circulo;
        private static Sprite _anelAlcance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetarCache()
        {
            _quadrado = null;
            _circulo = null;
            _anelAlcance = null;
        }

        public static Sprite Quadrado
        {
            get
            {
                if (_quadrado == null)
                    _quadrado = CriarQuadrado();
                return _quadrado;
            }
        }

        public static Sprite Circulo
        {
            get
            {
                if (_circulo == null)
                    _circulo = CriarCirculo(64);
                return _circulo;
            }
        }

        public static Sprite AnelAlcance
        {
            get
            {
                if (_anelAlcance == null)
                    _anelAlcance = CriarAnel(128, 0.92f, 0.08f);
                return _anelAlcance;
            }
        }

        private static Sprite CriarQuadrado()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var cores = new Color[16];
            for (int i = 0; i < cores.Length; i++)
                cores[i] = Color.white;
            tex.SetPixels(cores);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        private static Sprite CriarCirculo(int tamanho)
        {
            var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float centro = (tamanho - 1) * 0.5f;
            float raio = tamanho * 0.48f;
            var pixels = new Color[tamanho * tamanho];

            for (int y = 0; y < tamanho; y++)
            {
                for (int x = 0; x < tamanho; x++)
                {
                    float dx = x - centro;
                    float dy = y - centro;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((raio - dist) * 1.5f);
                    pixels[y * tamanho + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tamanho, tamanho), new Vector2(0.5f, 0.5f), tamanho);
        }

        private static Sprite CriarAnel(int tamanho, float raioInternoNormalizado, float opacidadePreenchimento)
        {
            var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float centro = (tamanho - 1) * 0.5f;
            float raioExterno = tamanho * 0.49f;
            float raioInterno = raioExterno * raioInternoNormalizado;
            var pixels = new Color[tamanho * tamanho];

            for (int y = 0; y < tamanho; y++)
            {
                for (int x = 0; x < tamanho; x++)
                {
                    float dx = x - centro;
                    float dy = y - centro;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    float alpha = 0f;
                    if (dist <= raioExterno)
                    {
                        if (dist >= raioInterno)
                            alpha = Mathf.Clamp01((raioExterno - dist) * 1.5f) * 0.75f;
                        else
                            alpha = opacidadePreenchimento;
                    }

                    pixels[y * tamanho + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            // pixelsPerUnit = tamanho / 2 para que um raio de 1 unidade corresponda a localScale = (raio, raio, 1)
            return Sprite.Create(tex, new Rect(0, 0, tamanho, tamanho), new Vector2(0.5f, 0.5f), tamanho * 0.5f);
        }
    }
}
