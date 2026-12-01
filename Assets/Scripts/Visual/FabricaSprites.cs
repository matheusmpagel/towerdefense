using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Combate;

namespace TowerDefense.Visual
{
    /// <summary>
    /// Gera e reutiliza sprites procedurais simples (quadrado, círculo, círculo bicolor, anel de alcance,
    /// corte de espada e símbolos elementais) em cache estático, evitando assets externos e alocações repetidas.
    /// </summary>
    public static class FabricaSprites
    {
        private static Sprite _quadrado;
        private static Sprite _circulo;
        private static Sprite _anelAlcance;
        private static Sprite _corteEspada;
        private static Sprite _iconeFiltro;
        private static Sprite _iconeEstrela;
        private static Sprite _iconeCadeado;
        private static Sprite _iconeReiniciar;
        private static Sprite _bordaAuraQuadrada;
        private static readonly Dictionary<string, Sprite> _circulosBicolores = new Dictionary<string, Sprite>();
        private static readonly Dictionary<Elemento, Sprite> _simbolosElementos = new Dictionary<Elemento, Sprite>();
        private static readonly Dictionary<string, Sprite> _simbolosDuplos = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetarCache()
        {
            _quadrado = null;
            _circulo = null;
            _anelAlcance = null;
            _corteEspada = null;
            _iconeFiltro = null;
            _iconeEstrela = null;
            _iconeCadeado = null;
            _iconeReiniciar = null;
            _bordaAuraQuadrada = null;
            _circulosBicolores.Clear();
            _simbolosElementos.Clear();
            _simbolosDuplos.Clear();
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

        public static Sprite IconeFiltro
        {
            get
            {
                if (_iconeFiltro == null)
                    _iconeFiltro = CriarIconeFiltro(48);
                return _iconeFiltro;
            }
        }

        public static Sprite IconeEstrela
        {
            get
            {
                if (_iconeEstrela == null)
                    _iconeEstrela = CriarIconeEstrela(48);
                return _iconeEstrela;
            }
        }

        public static Sprite IconeCadeado
        {
            get
            {
                if (_iconeCadeado == null)
                    _iconeCadeado = CriarIconeCadeado(48);
                return _iconeCadeado;
            }
        }

        /// <summary>
        /// Ícone padrão de reiniciar (círculo aberto com seta circular).
        /// </summary>
        public static Sprite IconeReiniciar
        {
            get
            {
                if (_iconeReiniciar == null)
                    _iconeReiniciar = CriarIconeReiniciar(48);
                return _iconeReiniciar;
            }
        }

        /// <summary>
        /// Moldura quadrada com brilho externo suave para a aura elemental ao redor dos Bosses.
        /// </summary>
        public static Sprite BordaAuraQuadrada
        {
            get
            {
                if (_bordaAuraQuadrada == null)
                    _bordaAuraQuadrada = CriarBordaAuraQuadrada(128);
                return _bordaAuraQuadrada;
            }
        }

        /// <summary>
        /// Gera (com cache) um símbolo composto lado a lado para personagens de elemento duplo (ex.: Luz + Escuridão do Sephiroth).
        /// </summary>
        public static Sprite ObterSimboloDuplo(Elemento esquerdo, Elemento direito)
        {
            string chave = $"{(int)esquerdo}_{(int)direito}";
            if (_simbolosDuplos.TryGetValue(chave, out Sprite existente) && existente != null)
                return existente;

            Sprite criado = CriarSimboloDuplo(64, esquerdo, direito);
            _simbolosDuplos[chave] = criado;
            return criado;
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

        /// <summary>
        /// Retorna (com cache) o símbolo branco com contorno escuro correspondente ao Elemento:
        /// Fogo (chama), Água (gota), Gelo (floco de neve), Raio (raio),
        /// Luz (sol), Escuridão (lua crescente), Terra (montanha), Vento (espiral) e Neutro (estrela de 4 pontas).
        /// </summary>
        public static Sprite ObterSimboloElemento(Elemento elemento)
        {
            if (_simbolosElementos.TryGetValue(elemento, out Sprite existente) && existente != null)
                return existente;

            Sprite criado = CriarSimboloElemento(64, elemento);
            _simbolosElementos[elemento] = criado;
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

        private static Sprite CriarSimboloElemento(int tamanho, Elemento elemento)
        {
            var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Vector2[] pontosEspiral = elemento == Elemento.Vento ? GerarPontosEspiral(48) : null;
            var pixels = new Color[tamanho * tamanho];
            float suavizacao = 2.4f / tamanho;
            const float espessuraContorno = 0.085f;
            var corContorno = new Color(0.05f, 0.07f, 0.11f, 0.96f);

            for (int y = 0; y < tamanho; y++)
            {
                float v = ((y + 0.5f) / tamanho) * 2f - 1f;
                for (int x = 0; x < tamanho; x++)
                {
                    float u = ((x + 0.5f) / tamanho) * 2f - 1f;
                    var p = new Vector2(u, v);

                    float d = CalcularDistanciaSimbolo(elemento, p, pontosEspiral);

                    float alphaPreenchimento = 1f - Smoothstep(-suavizacao, suavizacao, d);
                    float alphaTotal = 1f - Smoothstep(espessuraContorno - suavizacao, espessuraContorno + suavizacao, d);

                    if (alphaTotal <= 0.001f)
                    {
                        pixels[y * tamanho + x] = Color.clear;
                        continue;
                    }

                    Color cor = Color.Lerp(corContorno, Color.white, alphaPreenchimento);
                    cor.a = alphaTotal * Mathf.Lerp(corContorno.a, 1f, alphaPreenchimento);
                    pixels[y * tamanho + x] = cor;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tamanho, tamanho), new Vector2(0.5f, 0.5f), tamanho);
        }

        private static float CalcularDistanciaSimbolo(Elemento elemento, Vector2 p, Vector2[] pontosEspiral)
        {
            switch (elemento)
            {
                case Elemento.Fogo: return SdChama(p);
                case Elemento.Agua: return SdGota(p);
                case Elemento.Gelo: return SdFlocoDeNeve(p);
                case Elemento.Raio: return SdRaio(p);
                case Elemento.Luz: return SdSol(p);
                case Elemento.Escuridao: return SdLuaCrescente(p);
                case Elemento.Terra: return SdMontanha(p);
                case Elemento.Vento: return SdEspiral(p, pontosEspiral);
                case Elemento.Neutro: return SdEstrela4Pontas(p);
                default: return p.magnitude - 0.5f;
            }
        }

        // Fogo: chama com línguas laterais e núcleo vazado
        private static float SdChama(Vector2 p)
        {
            float baseCirculo = (p - new Vector2(0.0f, -0.24f)).magnitude - 0.46f;
            float topo = SdTriangulo(p, new Vector2(-0.41f, -0.02f), new Vector2(0.41f, -0.02f), new Vector2(0.04f, 0.76f));
            float linguaEsq = SdTriangulo(p, new Vector2(-0.44f, -0.30f), new Vector2(-0.14f, -0.08f), new Vector2(-0.56f, 0.24f));
            float linguaDir = SdTriangulo(p, new Vector2(0.14f, -0.12f), new Vector2(0.45f, -0.30f), new Vector2(0.55f, 0.16f));
            float externo = Mathf.Min(Mathf.Min(baseCirculo, topo), Mathf.Min(linguaEsq, linguaDir));

            float mioloCirc = (p - new Vector2(0.0f, -0.38f)).magnitude - 0.15f;
            float mioloTopo = SdTriangulo(p, new Vector2(-0.14f, -0.30f), new Vector2(0.14f, -0.30f), new Vector2(0.0f, 0.04f));
            float interno = Mathf.Min(mioloCirc, mioloTopo);

            return Mathf.Max(externo, -interno);
        }

        // Água: gota simétrica suave
        private static float SdGota(Vector2 p)
        {
            float baseCirculo = (p - new Vector2(0.0f, -0.22f)).magnitude - 0.48f;
            float cone = SdTriangulo(p, new Vector2(-0.418f, 0.015f), new Vector2(0.418f, 0.015f), new Vector2(0.0f, 0.76f));
            return Mathf.Min(baseCirculo, cone);
        }

        // Gelo: floco de neve de 6 pontas com ramificações em V
        private static float SdFlocoDeNeve(Vector2 p)
        {
            float d = p.magnitude - 0.14f;
            const float meiaEspEixo = 0.062f;
            const float meiaEspRamo = 0.052f;

            for (int i = 0; i < 6; i++)
            {
                float ang = i * Mathf.PI / 3f;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                var perp = new Vector2(-dir.y, dir.x);

                d = Mathf.Min(d, SdSegmento(p, Vector2.zero, dir * 0.74f) - meiaEspEixo);

                Vector2 origemRamo = dir * 0.42f;
                Vector2 pontaA = origemRamo + (dir * 0.70f + perp * 0.70f) * 0.25f;
                Vector2 pontaB = origemRamo + (dir * 0.70f - perp * 0.70f) * 0.25f;
                d = Mathf.Min(d, SdSegmento(p, origemRamo, pontaA) - meiaEspRamo);
                d = Mathf.Min(d, SdSegmento(p, origemRamo, pontaB) - meiaEspRamo);
            }

            return d;
        }

        // Raio: relâmpago em zigue-zague
        private static float SdRaio(Vector2 p)
        {
            float cima = SdTriangulo(p, new Vector2(0.24f, 0.78f), new Vector2(-0.42f, -0.02f), new Vector2(0.10f, -0.02f));
            float baixo = SdTriangulo(p, new Vector2(-0.10f, 0.06f), new Vector2(0.42f, 0.06f), new Vector2(-0.24f, -0.78f));
            return Mathf.Min(cima, baixo);
        }

        // Luz: disco solar central + 8 raios radiais
        private static float SdSol(Vector2 p)
        {
            float d = p.magnitude - 0.30f;
            for (int i = 0; i < 8; i++)
            {
                float ang = i * Mathf.PI * 0.25f;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                d = Mathf.Min(d, SdSegmento(p, dir * 0.48f, dir * 0.74f) - 0.062f);
            }
            return d;
        }

        // Escuridão: lua crescente
        private static float SdLuaCrescente(Vector2 p)
        {
            float externo = (p - new Vector2(-0.04f, 0.0f)).magnitude - 0.66f;
            float recorte = (p - new Vector2(0.26f, 0.14f)).magnitude - 0.56f;
            return Mathf.Max(externo, -recorte);
        }

        // Terra: montanha de dois picos
        private static float SdMontanha(Vector2 p)
        {
            float picoPrincipal = SdTriangulo(p, new Vector2(-0.74f, -0.52f), new Vector2(0.28f, -0.52f), new Vector2(-0.22f, 0.62f));
            float picoSecundario = SdTriangulo(p, new Vector2(-0.10f, -0.52f), new Vector2(0.74f, -0.52f), new Vector2(0.34f, 0.34f));
            return Mathf.Min(picoPrincipal, picoSecundario);
        }

        // Vento: espiral arquimediana de 1.75 voltas
        private static float SdEspiral(Vector2 p, Vector2[] pontos)
        {
            float d = 10f;
            for (int i = 0; i < pontos.Length - 1; i++)
                d = Mathf.Min(d, SdSegmento(p, pontos[i], pontos[i + 1]));
            return d - 0.068f;
        }

        // Neutro: estrela de 4 pontas simétrica (união de dois losangos alongados)
        private static float SdEstrela4Pontas(Vector2 p)
        {
            float cima = SdTriangulo(p, new Vector2(-0.23f, 0.0f), new Vector2(0.23f, 0.0f), new Vector2(0.0f, 0.78f));
            float baixo = SdTriangulo(p, new Vector2(0.23f, 0.0f), new Vector2(-0.23f, 0.0f), new Vector2(0.0f, -0.78f));
            float dir = SdTriangulo(p, new Vector2(0.0f, 0.23f), new Vector2(0.0f, -0.23f), new Vector2(0.78f, 0.0f));
            float esq = SdTriangulo(p, new Vector2(0.0f, -0.23f), new Vector2(0.0f, 0.23f), new Vector2(-0.78f, 0.0f));
            return Mathf.Min(Mathf.Min(cima, baixo), Mathf.Min(dir, esq));
        }

        private static Vector2[] GerarPontosEspiral(int quantidadeSegmentos)
        {
            var pontos = new Vector2[quantidadeSegmentos + 1];
            const float anguloMaximo = 3.5f * Mathf.PI;
            for (int i = 0; i <= quantidadeSegmentos; i++)
            {
                float t = i / (float)quantidadeSegmentos;
                float theta = t * anguloMaximo;
                float r = 0.04f + 0.68f * t;
                pontos[i] = new Vector2(Mathf.Cos(theta) * r, Mathf.Sin(theta) * r);
            }
            return pontos;
        }

        private static float SdSegmento(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.00001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        private static float SdTriangulo(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 e0 = b - a;
            Vector2 e1 = c - b;
            Vector2 e2 = a - c;
            Vector2 v0 = p - a;
            Vector2 v1 = p - b;
            Vector2 v2 = p - c;

            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Mathf.Max(0.00001f, Vector2.Dot(e0, e0)));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Mathf.Max(0.00001f, Vector2.Dot(e1, e1)));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Mathf.Max(0.00001f, Vector2.Dot(e2, e2)));

            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d = Vector2.Min(
                Vector2.Min(
                    new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                    new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        private static float Smoothstep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.00001f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// Gera um ícone branco nítido de funil (símbolo de filtro) para o botão de filtros na UI.
        /// </summary>
        private static Sprite CriarIconeFiltro(int tamanho)
        {
            var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[tamanho * tamanho];
            float suav = 2.2f / tamanho;

            for (int y = 0; y < tamanho; y++)
            {
                float v = ((y + 0.5f) / tamanho) * 2f - 1f;
                for (int x = 0; x < tamanho; x++)
                {
                    float u = ((x + 0.5f) / tamanho) * 2f - 1f;
                    var p = new Vector2(u, v);

                    // Copa superior do funil (trapézio invertido formado por 2 triângulos) + bico inferior chanfrado
                    float t1 = SdTriangulo(p, new Vector2(-0.76f, 0.72f), new Vector2(0.76f, 0.72f), new Vector2(0.18f, -0.02f));
                    float t2 = SdTriangulo(p, new Vector2(-0.76f, 0.72f), new Vector2(0.18f, -0.02f), new Vector2(-0.18f, -0.02f));
                    float bico1 = SdTriangulo(p, new Vector2(-0.18f, 0.02f), new Vector2(0.18f, 0.02f), new Vector2(0.18f, -0.56f));
                    float bico2 = SdTriangulo(p, new Vector2(-0.18f, 0.02f), new Vector2(0.18f, -0.56f), new Vector2(-0.18f, -0.76f));

                    float d = Mathf.Min(Mathf.Min(t1, t2), Mathf.Min(bico1, bico2));
                    float alpha = 1f - Smoothstep(-suav, suav, d);
                    pixels[y * tamanho + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tamanho, tamanho), new Vector2(0.5f, 0.5f), tamanho);
        }

        /// <summary>
        /// Gera um ícone branco nítido de estrela de 5 pontas (pode ser colorido via Image.color).
        /// </summary>
        private static Sprite CriarIconeEstrela(int tamanho)
        {
            var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var externas = new Vector2[5];
            var internas = new Vector2[5];
            for (int i = 0; i < 5; i++)
            {
                float angExt = Mathf.PI * 0.5f + i * Mathf.PI * 2f / 5f;
                float angInt = angExt + Mathf.PI / 5f;
                externas[i] = new Vector2(Mathf.Cos(angExt), Mathf.Sin(angExt)) * 0.86f;
                internas[i] = new Vector2(Mathf.Cos(angInt), Mathf.Sin(angInt)) * 0.36f;
            }

            var pixels = new Color[tamanho * tamanho];
            float suav = 2.2f / tamanho;

            for (int y = 0; y < tamanho; y++)
            {
                float v = ((y + 0.5f) / tamanho) * 2f - 1f;
                for (int x = 0; x < tamanho; x++)
                {
                    float u = ((x + 0.5f) / tamanho) * 2f - 1f;
                    var p = new Vector2(u, v);

                    float d = 10f;
                    for (int i = 0; i < 5; i++)
                    {
                        Vector2 intAnterior = internas[(i + 4) % 5];
                        d = Mathf.Min(d, SdTriangulo(p, Vector2.zero, externas[i], internas[i]));
                        d = Mathf.Min(d, SdTriangulo(p, Vector2.zero, intAnterior, externas[i]));
                    }

                    float alpha = 1f - Smoothstep(-suav, suav, d);
                    pixels[y * tamanho + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tamanho, tamanho), new Vector2(0.5f, 0.5f), tamanho);
        }

        /// <summary>
        /// Gera um ícone branco nítido de cadeado para personagens trancados na loja.
        /// </summary>
        private static Sprite CriarIconeCadeado(int tamanho)
        {
            var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[tamanho * tamanho];
            float suav = 2.2f / tamanho;

            for (int y = 0; y < tamanho; y++)
            {
                float v = ((y + 0.5f) / tamanho) * 2f - 1f;
                for (int x = 0; x < tamanho; x++)
                {
                    float u = ((x + 0.5f) / tamanho) * 2f - 1f;
                    var p = new Vector2(u, v);

                    // Corpo do cadeado (retângulo arredondado)
                    Vector2 qCorpo = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y + 0.36f)) - new Vector2(0.46f, 0.32f);
                    float corpo = new Vector2(Mathf.Max(qCorpo.x, 0f), Mathf.Max(qCorpo.y, 0f)).magnitude
                                  + Mathf.Min(Mathf.Max(qCorpo.x, qCorpo.y), 0f) - 0.10f;

                    // Arco superior do cadeado
                    Vector2 pArco = p - new Vector2(0f, 0.24f);
                    float arco = pArco.y >= 0f
                        ? Mathf.Abs(pArco.magnitude - 0.34f) - 0.10f
                        : 10f;
                    float hasteEsq = SdSegmento(p, new Vector2(-0.34f, -0.02f), new Vector2(-0.34f, 0.24f)) - 0.10f;
                    float hasteDir = SdSegmento(p, new Vector2(0.34f, -0.02f), new Vector2(0.34f, 0.24f)) - 0.10f;
                    float haste = Mathf.Min(arco, Mathf.Min(hasteEsq, hasteDir));

                    float cadeado = Mathf.Min(corpo, haste);

                    // Buraco da fechadura vazado
                    float furoTopo = (p - new Vector2(0f, -0.26f)).magnitude - 0.12f;
                    float furoBase = SdSegmento(p, new Vector2(0f, -0.28f), new Vector2(0f, -0.50f)) - 0.065f;
                    float fechadura = Mathf.Min(furoTopo, furoBase);

                    float d = Mathf.Max(cadeado, -fechadura);
                    float alpha = 1f - Smoothstep(-suav, suav, d);
                    pixels[y * tamanho + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tamanho, tamanho), new Vector2(0.5f, 0.5f), tamanho);
        }

        private static Sprite CriarBordaAuraQuadrada(int tamanho)
        {
            var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[tamanho * tamanho];
            for (int y = 0; y < tamanho; y++)
            {
                float v = ((y + 0.5f) / tamanho) * 2f - 1f;
                for (int x = 0; x < tamanho; x++)
                {
                    float u = ((x + 0.5f) / tamanho) * 2f - 1f;
                    float m = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));

                    float alpha;
                    if (m < 0.66f)
                    {
                        alpha = 0.25f;
                    }
                    else if (m <= 0.80f)
                    {
                        alpha = 0.96f;
                    }
                    else if (m <= 1.0f)
                    {
                        float t = 1f - Mathf.Clamp01((m - 0.80f) / 0.20f);
                        alpha = t * t * 0.92f;
                    }
                    else
                    {
                        alpha = 0f;
                    }

                    pixels[y * tamanho + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tamanho, tamanho), new Vector2(0.5f, 0.5f), tamanho);
        }

        private static Sprite CriarSimboloDuplo(int tamanho, Elemento esquerdo, Elemento direito)
        {
            var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pontosEspiral = new Vector2[25];
            for (int i = 0; i < pontosEspiral.Length; i++)
            {
                float t = i / (float)(pontosEspiral.Length - 1);
                float ang = t * 2.55f * Mathf.PI * 2f;
                float r = Mathf.Lerp(0.04f, 0.72f, t);
                pontosEspiral[i] = new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r);
            }

            var pixels = new Color[tamanho * tamanho];
            float suav = 3.0f / tamanho;
            int metade = tamanho / 2;

            for (int y = 0; y < tamanho; y++)
            {
                float v = ((y + 0.5f) / tamanho) * 2f - 1f;
                for (int x = 0; x < tamanho; x++)
                {
                    float u = ((x + 0.5f) / tamanho) * 2f - 1f;

                    float d;
                    if (x < metade)
                    {
                        // Mapeia metade esquerda para [-0.95..0.95] reduzido
                        var pEsq = new Vector2((u + 0.48f) * 1.95f, v * 1.65f);
                        d = CalcularDistanciaSimbolo(esquerdo, pEsq, pontosEspiral);
                    }
                    else
                    {
                        var pDir = new Vector2((u - 0.48f) * 1.95f, v * 1.65f);
                        d = CalcularDistanciaSimbolo(direito, pDir, pontosEspiral);
                    }

                    float alpha = 1f - Smoothstep(-suav, suav, d);
                    pixels[y * tamanho + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tamanho, tamanho), new Vector2(0.5f, 0.5f), tamanho);
        }

        /// <summary>
        /// Gera um ícone branco nítido de reiniciar (arco circular ~285° com seta na ponta).
        /// </summary>
        private static Sprite CriarIconeReiniciar(int tamanho)
        {
            var tex = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[tamanho * tamanho];
            float suav = 2.4f / tamanho;

            for (int y = 0; y < tamanho; y++)
            {
                float v = ((y + 0.5f) / tamanho) * 2f - 1f;
                for (int x = 0; x < tamanho; x++)
                {
                    float u = ((x + 0.5f) / tamanho) * 2f - 1f;
                    var p = new Vector2(u, v);

                    // Arco circular com abertura no quadrante superior direito (entre 10° e 80°)
                    float ang = Mathf.Atan2(v, u) * Mathf.Rad2Deg;
                    if (ang < 0f) ang += 360f;
                    bool naAbertura = ang > 12f && ang < 72f;

                    float distAnel = Mathf.Abs(p.magnitude - 0.58f) - 0.115f;
                    float dArco = naAbertura ? 10f : distAnel;

                    // Ponta de seta triangular apontando no sentido horário no topo direito (~72°)
                    float dSeta = SdTriangulo(p,
                        new Vector2(0.46f, 0.42f),
                        new Vector2(0.08f, 0.86f),
                        new Vector2(0.08f, 0.30f));

                    float d = Mathf.Min(dArco, dSeta);
                    float alpha = 1f - Smoothstep(-suav, suav, d);
                    pixels[y * tamanho + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tamanho, tamanho), new Vector2(0.5f, 0.5f), tamanho);
        }
    }
}
