using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Visual
{
    /// <summary>
    /// Gera em código o visual pixel art do mapa (sem assets externos):
    /// chão de grama com trilha de terra, portal de spawn, base e placas de pedra dos slots.
    /// Tudo é determinístico (mesma semente), então o mapa sai igual toda vez.
    /// </summary>
    public static class FabricaMapa
    {
        public const int PixelsPorUnidade = 16;

        // Área coberta pelo chão (a câmera mostra aprox. x -15.6..15.6, y -8.8..8.8)
        private const float MinX = -16f, MaxX = 16f, MinY = -9.5f, MaxY = 9.5f;

        private const float MeiaLarguraTrilha = 0.42f;
        private const float MeiaLarguraBorda = 0.52f;

        private static readonly Color Grama1 = Hex("3f7d3a");
        private static readonly Color Grama2 = Hex("4a8c41");
        private static readonly Color Grama3 = Hex("36703a");
        private static readonly Color GramaClara = Hex("6fae4f");
        private static readonly Color Terra1 = Hex("b08452");
        private static readonly Color Terra2 = Hex("a07446");
        private static readonly Color Terra3 = Hex("c4986a");
        private static readonly Color Borda = Hex("6b4f2e");
        private static readonly Color Pedrinha = Hex("8a8a80");
        private static readonly Color PedrinhaClara = Hex("a8a89e");
        private static readonly Color FlorVermelha = Hex("e0483e");
        private static readonly Color FlorAmarela = Hex("f2d24a");
        private static readonly Color FlorBranca = Hex("f4f0e6");
        private static readonly Color Arbusto = Hex("2c5a2c");
        private static readonly Color ArbustoClaro = Hex("3f7a36");

        private static Sprite _portal;
        private static Sprite _base;
        private static Sprite _slot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetarCache()
        {
            _portal = null;
            _base = null;
            _slot = null;
        }

        /// <summary>Centro do sprite do chão, para posicionar o GameObject.</summary>
        public static Vector3 CentroDoChao => new Vector3((MinX + MaxX) * 0.5f, (MinY + MaxY) * 0.5f, 0f);

        /// <summary>Chão inteiro do mapa com a trilha desenhada seguindo os pontos do caminho.</summary>
        public static Sprite CriarChao(IReadOnlyList<Vector3> pontos)
        {
            int largura = Mathf.RoundToInt((MaxX - MinX) * PixelsPorUnidade);
            int altura = Mathf.RoundToInt((MaxY - MinY) * PixelsPorUnidade);
            var pixels = new Color[largura * altura];

            for (int py = 0; py < altura; py++)
            {
                for (int px = 0; px < largura; px++)
                {
                    float wx = MinX + (px + 0.5f) / PixelsPorUnidade;
                    float wy = MinY + (py + 0.5f) / PixelsPorUnidade;
                    float d = DistanciaAoCaminho(pontos, wx, wy);
                    int r = (int)(Hash(px, py) % 100u);

                    Color cor;
                    if (d <= MeiaLarguraTrilha)
                    {
                        cor = r < 50 ? Terra1 : r < 85 ? Terra2 : Terra3;
                        if (r >= 97) cor = Pedrinha;
                    }
                    else if (d <= MeiaLarguraBorda)
                    {
                        cor = Borda;
                    }
                    else
                    {
                        cor = r < 55 ? Grama1 : r < 85 ? Grama2 : Grama3;
                        if (r >= 96) cor = GramaClara;
                    }
                    pixels[py * largura + px] = cor;
                }
            }

            DesenharDecoracoes(pixels, largura, altura, pontos);

            var tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, largura, altura), new Vector2(0.5f, 0.5f), PixelsPorUnidade);
        }

        /// <summary>Portal roxo em espiral (spawn dos inimigos).</summary>
        public static Sprite Portal
        {
            get
            {
                if (_portal == null)
                {
                    _portal = SpriteDeGrade(new[]
                    {
                        "....OOOOOOOO....",
                        "..OOppppppppOO..",
                        ".OppPPPPPPPPppO.",
                        ".OpPPkkkkkkPPpO.",
                        "OpPPkkLLLLkkPPpO",
                        "OpPkkLLwwLLkkPpO",
                        "OpPkLLwkkwLLkPpO",
                        "OpPkLwkkkkwLkPpO",
                        "OpPkLwkkkkwLkPpO",
                        "OpPkLLwkkwLLkPpO",
                        "OpPkkLLwwLLkkPpO",
                        "OpPPkkLLLLkkPPpO",
                        ".OpPPkkkkkkPPpO.",
                        ".OppPPPPPPPPppO.",
                        "..OOppppppppOO..",
                        "....OOOOOOOO....",
                    }, new Dictionary<char, Color>
                    {
                        { 'O', Hex("1e1030") }, { 'p', Hex("5a2a8a") }, { 'P', Hex("8a44c8") },
                        { 'k', Hex("2a1446") }, { 'L', Hex("c27cff") }, { 'w', Hex("f0dcff") },
                    });
                }
                return _portal;
            }
        }

        /// <summary>Base a ser defendida: pequeno forte de pedra com bandeira.</summary>
        public static Sprite Base
        {
            get
            {
                if (_base == null)
                {
                    _base = SpriteDeGrade(new[]
                    {
                        ".......OBBB.....",
                        ".......OBBBB....",
                        ".......OBB......",
                        ".......O........",
                        ".OO.OO.O.OO.OO..",
                        ".OSOSO.O.OSOSO..",
                        ".OSSSSSSSSSSSO..",
                        ".OSsSSSsSSSsSO..",
                        ".OSSSSSSSSSSSO..",
                        ".OSSSOOOOOSSSO..",
                        ".OSsSOddddOSsO..",
                        ".OSSSOddddOSSO..",
                        ".OSSSOddddOSSO..",
                        ".OSsSOddddOSsO..",
                        ".OSSSOddddOSSO..",
                        ".OOOOOOOOOOOOO..",
                    }, new Dictionary<char, Color>
                    {
                        { 'O', Hex("2a2a30") }, { 'S', Hex("b8b8c0") }, { 's', Hex("8e8e98") },
                        { 'd', Hex("5a3a20") }, { 'B', Hex("3ad080") },
                    });
                }
                return _base;
            }
        }

        /// <summary>
        /// Placa de pedra dos slots. Clara e quase sem cor, para continuar aceitando o tint
        /// que o SlotConstrucao aplica (livre, hover verde, hover vermelho, ocupado).
        /// </summary>
        public static Sprite Slot
        {
            get
            {
                if (_slot == null)
                {
                    _slot = SpriteDeGrade(new[]
                    {
                        "OOOOOOOOOOOOOOOO",
                        "OLLLLLLLLLLLLLLO",
                        "OLWWWWWWWWWWWWsO",
                        "OLWWWWWWWWWWWWsO",
                        "OLWWsWWWWWWWWWsO",
                        "OLWWWWWWWWWsWWsO",
                        "OLWWWWWWWWWWWWsO",
                        "OLWWWWWWsWWWWWsO",
                        "OLWWWWWWWWWWWWsO",
                        "OLWsWWWWWWWWWWsO",
                        "OLWWWWWWWWWWWWsO",
                        "OLWWWWWWWWsWWWsO",
                        "OLWWWWWWWWWWWWsO",
                        "OLWWWWWWWWWWWWsO",
                        "OLssssssssssssSO",
                        "OOOOOOOOOOOOOOOO",
                    }, new Dictionary<char, Color>
                    {
                        { 'O', Hex("5a5a5a") }, { 'L', Hex("ffffff") }, { 'W', Hex("e6e6e6") },
                        { 's', Hex("bdbdbd") }, { 'S', Hex("a0a0a0") },
                    });
                }
                return _slot;
            }
        }

        // ---------------------------------------------------------------

        private static void DesenharDecoracoes(Color[] pixels, int largura, int altura, IReadOnlyList<Vector3> pontos)
        {
            var rng = new System.Random(1234);
            int quantidade = (largura * altura) / 900;

            for (int i = 0; i < quantidade; i++)
            {
                int px = rng.Next(2, largura - 3);
                int py = rng.Next(2, altura - 3);
                float wx = MinX + (px + 0.5f) / PixelsPorUnidade;
                float wy = MinY + (py + 0.5f) / PixelsPorUnidade;
                if (DistanciaAoCaminho(pontos, wx, wy) < MeiaLarguraBorda + 0.35f)
                    continue;

                int tipo = rng.Next(0, 10);
                if (tipo < 6)
                {
                    // Florzinha em cruz
                    Color petala = tipo < 2 ? FlorVermelha : tipo < 4 ? FlorAmarela : FlorBranca;
                    Pintar(pixels, largura, altura, px, py + 1, petala);
                    Pintar(pixels, largura, altura, px - 1, py, petala);
                    Pintar(pixels, largura, altura, px + 1, py, petala);
                    Pintar(pixels, largura, altura, px, py - 1, petala);
                    Pintar(pixels, largura, altura, px, py, FlorAmarela);
                }
                else if (tipo < 9)
                {
                    // Arbustinho 3x2
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        Pintar(pixels, largura, altura, px + dx, py, Arbusto);
                        Pintar(pixels, largura, altura, px + dx, py + 1, dx == 0 ? ArbustoClaro : Arbusto);
                    }
                }
                else
                {
                    // Pedra 2x2
                    Pintar(pixels, largura, altura, px, py, Pedrinha);
                    Pintar(pixels, largura, altura, px + 1, py, Pedrinha);
                    Pintar(pixels, largura, altura, px, py + 1, PedrinhaClara);
                    Pintar(pixels, largura, altura, px + 1, py + 1, Pedrinha);
                }
            }
        }

        private static void Pintar(Color[] pixels, int largura, int altura, int x, int y, Color cor)
        {
            if (x >= 0 && x < largura && y >= 0 && y < altura)
                pixels[y * largura + x] = cor;
        }

        private static float DistanciaAoCaminho(IReadOnlyList<Vector3> pontos, float x, float y)
        {
            float melhor = float.MaxValue;
            var p = new Vector2(x, y);
            for (int i = 0; i < pontos.Count - 1; i++)
            {
                Vector2 a = pontos[i];
                Vector2 b = pontos[i + 1];
                Vector2 ab = b - a;
                float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                float d = Vector2.Distance(p, a + ab * t);
                if (d < melhor) melhor = d;
            }
            return melhor;
        }

        private static uint Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }

        /// <summary>Linhas de cima para baixo; '.' = transparente. O sprite ocupa 1 unidade.</summary>
        private static Sprite SpriteDeGrade(string[] linhas, Dictionary<char, Color> paleta)
        {
            int altura = linhas.Length;
            int largura = linhas[0].Length;
            var tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[largura * altura];
            for (int y = 0; y < altura; y++)
            {
                string linha = linhas[altura - 1 - y];
                for (int x = 0; x < largura; x++)
                {
                    char ch = x < linha.Length ? linha[x] : '.';
                    pixels[y * largura + x] = paleta.TryGetValue(ch, out var cor) ? cor : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, largura, altura), new Vector2(0.5f, 0.5f), largura);
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var cor);
            return cor;
        }
    }
}
