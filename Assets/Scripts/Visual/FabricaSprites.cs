using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Visual
{
    /// <summary>
    /// Gera e reutiliza sprites procedurais simples (quadrado, círculo, círculo bicolor, anel de alcance e corte)
    /// em cache estático, evitando assets externos e alocações repetidas.
    /// </summary>
    public static class FabricaSprites
    {
        private static Sprite _quadrado;
        private static Sprite _circulo;
        private static Sprite _anelAlcance;
        private static Sprite _corteEspada;
        private static readonly Dictionary<string, Sprite> _circulosBicolores = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetarCache()
        {
            _quadrado = null;
            _circulo = null;
            _anelAlcance = null;
            _corteEspada = null;
            _circulosBicolores.Clear();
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

        public static Sprite CorteEspada
        {
            get
            {
                if (_corteEspada == null)
                    _corteEspada = CriarCorteEspada(32);
                return _corteEspada;
            }
        }

        /// <summary>
        /// Retorna (com cache) um círculo dividido ao meio verticalmente entre corEsquerda e corDireita.
        /// </summary>
        public static Sprite ObterCirculoBicolor(Color corEsquerda, Color corDireita)
        {
            string chave = $"{ColorUtility.ToHtmlStringRGBA(corEsquerda)}_{ColorUtility.ToHtmlStringRGBA(corDireita)}";
            if (_circulosBicolores.TryGetValue(chave, out Sprite existente) && existente != null)
                return existente;

            Sprite criado = CriarCirculoBicolor(64, corEsquerda, corDireita);
            _circulosBicolores[chave] = criado;
            return criado;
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

        private static Sprite CriarCirculoBicolor(int tamanho, Color corEsquerda, Color corDireita)
        {
            var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float centro = (tamanho - 1) * 0.5f;
            float raio = tamanho * 0.48f;
            int metade = tamanho / 2;
            var pixels = new Color[tamanho * tamanho];

            for (int y = 0; y < tamanho; y++)
            {
                for (int x = 0; x < tamanho; x++)
                {
                    float dx = x - centro;
                    float dy = y - centro;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((raio - dist) * 1.5f);
                    Color baseCor = x < metade ? corEsquerda : corDireita;
                    pixels[y * tamanho + x] = new Color(baseCor.r, baseCor.g, baseCor.b, baseCor.a * alpha);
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

        /// <summary>
        /// Gera um arco/meia-lua cortante em pixel art (estilo Blade Beam) voltado para a direita (+X).
        /// </summary>
        private static Sprite CriarCorteEspada(int tamanho)
        {
            var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[tamanho * tamanho];
            float metade = (tamanho - 1) * 0.5f;

            float centroExternoX = metade - tamanho * 0.10f;
            float raioExterno = tamanho * 0.46f;
            float centroInternoX = metade - tamanho * 0.28f;
            float raioInterno = tamanho * 0.43f;

            for (int y = 0; y < tamanho; y++)
            {
                for (int x = 0; x < tamanho; x++)
                {
                    float dy = y - metade;
                    float dxExt = x - centroExternoX;
                    float dxInt = x - centroInternoX;

                    float distExt = Mathf.Sqrt(dxExt * dxExt + dy * dy);
                    float distInt = Mathf.Sqrt(dxInt * dxInt + dy * dy);

                    bool dentroMeiaLua = distExt <= raioExterno && distInt >= raioInterno && x >= metade - tamanho * 0.14f;
                    if (!dentroMeiaLua)
                    {
                        pixels[y * tamanho + x] = Color.clear;
                        continue;
                    }

                    float brilhoFrente = Mathf.Clamp01((distInt - raioInterno) / (tamanho * 0.14f));
                    float alpha = Mathf.Lerp(0.55f, 1.0f, brilhoFrente);
                    pixels[y * tamanho + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tamanho, tamanho), new Vector2(0.5f, 0.5f), tamanho);
        }
    }
}
