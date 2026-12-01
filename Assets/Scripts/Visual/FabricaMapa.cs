using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Mapa;

namespace TowerDefense.Visual
{
    /// <summary>
    /// Gera em código o visual pixel art do mapa (sem assets externos):
    /// chão com trilha, portal de spawn, base e placas de pedra dos slots.
    /// O chão muda de tema conforme o elemento do mapa (Fogo = vulcão, Gelo = tundra...).
    /// Tudo é determinístico (mesma semente), então o mapa sai igual toda vez.
    /// </summary>
    public static class FabricaMapa
    {
        public const int PixelsPorUnidade = 16;

        // Área coberta pelo chão (a câmera mostra aprox. x -15.6..15.6, y -8.8..8.8)
        private const float MinX = -16f, MaxX = 16f, MinY = -9.5f, MaxY = 9.5f;

        private const float MeiaLarguraTrilha = 0.42f;
        private const float MeiaLarguraBorda = 0.52f;

        /// <summary>
        /// Paleta de um tema. Ordem das cores: chão (3 tons + destaque), trilha (3 tons + pedrinha),
        /// borda da trilha, decoração (flor A, flor B, flor C, miolo, arbusto, arbusto claro, pedra, pedra clara).
        /// </summary>
        public class Tema
        {
            public readonly string Nome;
            public readonly Color[] Cores;
            public Tema(string nome, Color[] cores) { Nome = nome; Cores = cores; }

            public Color Chao1 => Cores[0];
            public Color Chao2 => Cores[1];
            public Color Chao3 => Cores[2];
            public Color ChaoDestaque => Cores[3];
            public Color Trilha1 => Cores[4];
            public Color Trilha2 => Cores[5];
            public Color Trilha3 => Cores[6];
            public Color TrilhaPedrinha => Cores[7];
            public Color Borda => Cores[8];
            public Color FlorA => Cores[9];
            public Color FlorB => Cores[10];
            public Color FlorC => Cores[11];
            public Color Miolo => Cores[12];
            public Color Arbusto => Cores[13];
            public Color ArbustoClaro => Cores[14];
            public Color Pedra => Cores[15];
            public Color PedraClara => Cores[16];
        }

        private static readonly Dictionary<TemaMapa, Tema> Temas = new Dictionary<TemaMapa, Tema>
        {
            { TemaMapa.CamposVerdes, new Tema("Campos Verdes", new[] { Hex("3f7d3a"), Hex("4a8c41"), Hex("36703a"), Hex("6fae4f"), Hex("b08452"), Hex("a07446"), Hex("c4986a"), Hex("8a8a80"), Hex("6b4f2e"), Hex("e0483e"), Hex("f2d24a"), Hex("f4f0e6"), Hex("f2d24a"), Hex("2c5a2c"), Hex("3f7a36"), Hex("8a8a80"), Hex("a8a89e") }) },
            { TemaMapa.Vulcao, new Tema("Vulcão", new[] { Hex("3a2622"), Hex("452c26"), Hex("2e1e1b"), Hex("5a3328"), Hex("5a4a44"), Hex("4e403a"), Hex("66544c"), Hex("ff7a1a"), Hex("ff7a1a"), Hex("ff7a1a"), Hex("ffb43a"), Hex("ff3a1a"), Hex("fff0a0"), Hex("1a1414"), Hex("2a2020"), Hex("4a3a36"), Hex("5e4a44") }) },
            { TemaMapa.IlhasDoOceano, new Tema("Ilhas do Oceano", new[] { Hex("1f5fa8"), Hex("2a6fbc"), Hex("1a5296"), Hex("5fa8e8"), Hex("e6d29a"), Hex("dcc48a"), Hex("f0e0b0"), Hex("c8b080"), Hex("f4f0e0"), Hex("ffffff"), Hex("bfe8ff"), Hex("8fd0ff"), Hex("ffffff"), Hex("1a4a86"), Hex("2a6fbc"), Hex("2a5a7a"), Hex("4a7a9a") }) },
            { TemaMapa.TundraCongelada, new Tema("Tundra Congelada", new[] { Hex("e8f2f8"), Hex("dce8f0"), Hex("f4fafe"), Hex("b8d4e6"), Hex("8fc4e0"), Hex("a6d4ea"), Hex("7ab4d4"), Hex("ffffff"), Hex("5a8eb0"), Hex("bfeaff"), Hex("ffffff"), Hex("8fd8ff"), Hex("ffffff"), Hex("2a5a46"), Hex("3a7058"), Hex("9ab0c0"), Hex("c0d4e0") }) },
            { TemaMapa.PlanicieDaTempestade, new Tema("Planície da Tempestade", new[] { Hex("3a3a52"), Hex("42425e"), Hex("32324a"), Hex("5a5a7e"), Hex("5e5a6a"), Hex("6a6676"), Hex("524e5e"), Hex("f8e04a"), Hex("2a2838"), Hex("f8e04a"), Hex("fff6a0"), Hex("f8e04a"), Hex("ffffff"), Hex("24243a"), Hex("34344e"), Hex("6a6a80"), Hex("8a8aa0") }) },
            { TemaMapa.TemploCeleste, new Tema("Templo Celeste", new[] { Hex("f2ead6"), Hex("e8dec4"), Hex("faf4e6"), Hex("ffffff"), Hex("e0b44a"), Hex("d4a43a"), Hex("ecc66a"), Hex("fff0b0"), Hex("b88a2a"), Hex("fff3a0"), Hex("ffffff"), Hex("ffd86a"), Hex("ffffff"), Hex("c8b88a"), Hex("dccca0"), Hex("d0c8b8"), Hex("e8e0d0") }) },
            { TemaMapa.AbismoSombrio, new Tema("Abismo Sombrio", new[] { Hex("1e1628"), Hex("241a30"), Hex("181220"), Hex("34264a"), Hex("3a2e4a"), Hex("342840"), Hex("443656"), Hex("9b4dff"), Hex("9b4dff"), Hex("9b4dff"), Hex("c08cff"), Hex("6a2ab0"), Hex("f0dcff"), Hex("120e18"), Hex("22182e"), Hex("3a2e4a"), Hex("4e3e62") }) },
            { TemaMapa.CanionDoDeserto, new Tema("Cânion do Deserto", new[] { Hex("d89a5a"), Hex("cc8c4c"), Hex("e4aa6a"), Hex("f0c088"), Hex("8a5a34"), Hex("7a4e2c"), Hex("9a6640"), Hex("5a4030"), Hex("5a3a20"), Hex("3a8a3a"), Hex("4aa04a"), Hex("e0483e"), Hex("f2d24a"), Hex("2e6e2e"), Hex("4a9a4a"), Hex("a0704a"), Hex("b8885a") }) },
            { TemaMapa.PlanaltoDosVentos, new Tema("Planalto dos Ventos", new[] { Hex("7ac8a0"), Hex("88d4ac"), Hex("6ab890"), Hex("b4ecd0"), Hex("d8dcd0"), Hex("c8ccc0"), Hex("e6eae0"), Hex("a8aca0"), Hex("8a9a8a"), Hex("ffffff"), Hex("e6fff4"), Hex("b4ecd0"), Hex("ffffff"), Hex("4a9a74"), Hex("5aae86"), Hex("a0b0a8"), Hex("c0d0c8") }) },
            { TemaMapa.Espaco, new Tema("Abismo das Mentiras", new[] { Hex("000000"), Hex("020205"), Hex("000000"), Hex("07070f"), Hex("0b0b14"), Hex("10101d"), Hex("080810"), Hex("ffffff"), Hex("cfd8ec"), Hex("ffffff"), Hex("e4f0ff"), Hex("ffffff"), Hex("ffffff"), Hex("06060c"), Hex("0e0e18"), Hex("1c1c2c"), Hex("36364e") }) },
        };

        public static TemaMapa ElementoParaTema(Elemento elemento)
        {
            return elemento switch
            {
                Elemento.Fogo => TemaMapa.Vulcao,
                Elemento.Agua => TemaMapa.IlhasDoOceano,
                Elemento.Gelo => TemaMapa.TundraCongelada,
                Elemento.Raio => TemaMapa.PlanicieDaTempestade,
                Elemento.Luz => TemaMapa.TemploCeleste,
                Elemento.Escuridao => TemaMapa.AbismoSombrio,
                Elemento.Terra => TemaMapa.CanionDoDeserto,
                Elemento.Vento => TemaMapa.PlanaltoDosVentos,
                _ => TemaMapa.CamposVerdes
            };
        }

        public static Tema ObterTema(TemaMapa temaMapa)
        {
            return Temas.TryGetValue(temaMapa, out var tema) ? tema : Temas[TemaMapa.CamposVerdes];
        }

        public static Tema ObterTema(Elemento elemento)
        {
            return ObterTema(ElementoParaTema(elemento));
        }

        private static Sprite _portal;
        private static Sprite _base;
        private static Sprite _slot;
        private static readonly Dictionary<string, Sprite> _cacheChao = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetarCache()
        {
            _portal = null;
            _base = null;
            _slot = null;
            _cacheChao.Clear();
        }

        /// <summary>Centro do sprite do chão, para posicionar o GameObject.</summary>
        public static Vector3 CentroDoChao => new Vector3((MinX + MaxX) * 0.5f, (MinY + MaxY) * 0.5f, 0f);

        /// <summary>Chão inteiro do mapa com a trilha desenhada seguindo os pontos do caminho.</summary>
        public static Sprite CriarChao(IReadOnlyList<Vector3> pontos, TemaMapa temaMapa)
        {
            return CriarChao(pontos, temaMapa, PixelsPorUnidade);
        }

        public static Sprite CriarChao(IReadOnlyList<Vector3> pontos, Elemento elemento = Elemento.Neutro)
        {
            return CriarChao(pontos, ElementoParaTema(elemento), PixelsPorUnidade);
        }

        public static Sprite CriarChao(IReadOnlyList<Vector3> pontos, Elemento elemento, int pixelsPorUnidade)
        {
            return CriarChao(pontos, ElementoParaTema(elemento), pixelsPorUnidade);
        }

        /// <summary>Versão com resolução escolhida: valores baixos geram miniaturas rápidas para o menu (com cache).</summary>
        public static Sprite CriarChao(IReadOnlyList<Vector3> pontos, TemaMapa temaMapa, int pixelsPorUnidade)
        {
            string chave = $"T{(int)temaMapa}_{pixelsPorUnidade}_{CalcularHashPontos(pontos)}";
            if (_cacheChao.TryGetValue(chave, out Sprite existente) && existente != null)
                return existente;

            Tema tema = ObterTema(temaMapa);
            int largura = Mathf.RoundToInt((MaxX - MinX) * pixelsPorUnidade);
            int altura = Mathf.RoundToInt((MaxY - MinY) * pixelsPorUnidade);
            var pixels = new Color[largura * altura];

            bool ehEspaco = temaMapa == TemaMapa.Espaco;

            for (int py = 0; py < altura; py++)
            {
                for (int px = 0; px < largura; px++)
                {
                    float wx = MinX + (px + 0.5f) / pixelsPorUnidade;
                    float wy = MinY + (py + 0.5f) / pixelsPorUnidade;
                    float d = DistanciaAoCaminho(pontos, wx, wy);
                    uint hash = Hash(px, py);
                    int r = (int)(hash % 100u);

                    Color cor;
                    if (ehEspaco)
                    {
                        if (d <= MeiaLarguraTrilha)
                        {
                            cor = r < 70 ? tema.Trilha1 : tema.Trilha2;
                            if (hash % 240u == 0u) cor = Color.white;
                        }
                        else if (d <= MeiaLarguraBorda)
                        {
                            // Borda fina brilhante para manter o trajeto legível no espaço preto
                            cor = r < 65 ? new Color(0.75f, 0.84f, 0.96f, 1f) : Color.white;
                        }
                        else
                        {
                            cor = Color.black;
                            uint estrela = hash % 380u;
                            if (estrela == 0u) cor = Color.white;
                            else if (estrela <= 2u) cor = new Color(0.84f, 0.90f, 1.0f, 1f);
                            else if (estrela <= 5u) cor = new Color(0.55f, 0.62f, 0.78f, 1f);
                        }
                    }
                    else
                    {
                        if (d <= MeiaLarguraTrilha)
                        {
                            cor = r < 50 ? tema.Trilha1 : r < 85 ? tema.Trilha2 : tema.Trilha3;
                            if (r >= 97) cor = tema.TrilhaPedrinha;
                        }
                        else if (d <= MeiaLarguraBorda)
                        {
                            cor = tema.Borda;
                        }
                        else
                        {
                            cor = r < 55 ? tema.Chao1 : r < 85 ? tema.Chao2 : tema.Chao3;
                            if (r >= 96) cor = tema.ChaoDestaque;
                        }
                    }
                    pixels[py * largura + px] = cor;
                }
            }

            if (ehEspaco)
                DesenharEstrelasEspaco(pixels, largura, altura, pontos, pixelsPorUnidade);
            else
                DesenharDecoracoes(pixels, largura, altura, pontos, tema, pixelsPorUnidade);

            var tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels(pixels);
            tex.Apply();
            Sprite criado = Sprite.Create(tex, new Rect(0, 0, largura, altura), new Vector2(0.5f, 0.5f), pixelsPorUnidade);
            _cacheChao[chave] = criado;
            return criado;
        }

        private static void DesenharEstrelasEspaco(Color[] pixels, int largura, int altura, IReadOnlyList<Vector3> pontos, int pixelsPorUnidade)
        {
            var rng = new System.Random(5555);
            int brilhos = Mathf.Max(24, (largura * altura) / 700);
            var brilhoForte = Color.white;
            var brilhoSuave = new Color(0.74f, 0.86f, 1.0f, 1f);
            var haloFraco = new Color(0.32f, 0.40f, 0.56f, 1f);

            for (int i = 0; i < brilhos; i++)
            {
                int px = rng.Next(2, largura - 3);
                int py = rng.Next(2, altura - 3);
                float wx = MinX + (px + 0.5f) / pixelsPorUnidade;
                float wy = MinY + (py + 0.5f) / pixelsPorUnidade;
                if (DistanciaAoCaminho(pontos, wx, wy) < MeiaLarguraBorda + 0.15f)
                    continue;

                int tipo = rng.Next(0, 10);
                if (tipo < 6)
                {
                    // Estrela em cruz 3x3
                    Pintar(pixels, largura, altura, px, py, brilhoForte);
                    Pintar(pixels, largura, altura, px - 1, py, brilhoSuave);
                    Pintar(pixels, largura, altura, px + 1, py, brilhoSuave);
                    Pintar(pixels, largura, altura, px, py - 1, brilhoSuave);
                    Pintar(pixels, largura, altura, px, py + 1, brilhoSuave);
                }
                else if (tipo < 9)
                {
                    // Brilho estelar grande 5x5
                    Pintar(pixels, largura, altura, px, py, brilhoForte);
                    Pintar(pixels, largura, altura, px - 1, py, brilhoForte);
                    Pintar(pixels, largura, altura, px + 1, py, brilhoForte);
                    Pintar(pixels, largura, altura, px, py - 1, brilhoForte);
                    Pintar(pixels, largura, altura, px, py + 1, brilhoForte);
                    Pintar(pixels, largura, altura, px - 2, py, haloFraco);
                    Pintar(pixels, largura, altura, px + 2, py, haloFraco);
                    Pintar(pixels, largura, altura, px, py - 2, haloFraco);
                    Pintar(pixels, largura, altura, px, py + 2, haloFraco);
                }
                else
                {
                    // Ponto duplo cintilante
                    Pintar(pixels, largura, altura, px, py, brilhoForte);
                    Pintar(pixels, largura, altura, px + 1, py, brilhoSuave);
                }
            }
        }

        private static int CalcularHashPontos(IReadOnlyList<Vector3> pontos)
        {
            if (pontos == null) return 0;
            unchecked
            {
                int h = 17;
                for (int i = 0; i < pontos.Count; i++)
                {
                    h = h * 31 + Mathf.RoundToInt(pontos[i].x * 100f);
                    h = h * 31 + Mathf.RoundToInt(pontos[i].y * 100f);
                }
                return h;
            }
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

        private static void DesenharDecoracoes(Color[] pixels, int largura, int altura, IReadOnlyList<Vector3> pontos, Tema tema, int pixelsPorUnidade)
        {
            var rng = new System.Random(1234);
            int quantidade = (largura * altura) / 900;

            for (int i = 0; i < quantidade; i++)
            {
                int px = rng.Next(2, largura - 3);
                int py = rng.Next(2, altura - 3);
                float wx = MinX + (px + 0.5f) / pixelsPorUnidade;
                float wy = MinY + (py + 0.5f) / pixelsPorUnidade;
                if (DistanciaAoCaminho(pontos, wx, wy) < MeiaLarguraBorda + 0.35f)
                    continue;

                int tipo = rng.Next(0, 10);
                if (tipo < 6)
                {
                    // Florzinha em cruz
                    Color petala = tipo < 2 ? tema.FlorA : tipo < 4 ? tema.FlorB : tema.FlorC;
                    Pintar(pixels, largura, altura, px, py + 1, petala);
                    Pintar(pixels, largura, altura, px - 1, py, petala);
                    Pintar(pixels, largura, altura, px + 1, py, petala);
                    Pintar(pixels, largura, altura, px, py - 1, petala);
                    Pintar(pixels, largura, altura, px, py, tema.Miolo);
                }
                else if (tipo < 9)
                {
                    // Arbustinho 3x2
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        Pintar(pixels, largura, altura, px + dx, py, tema.Arbusto);
                        Pintar(pixels, largura, altura, px + dx, py + 1, dx == 0 ? tema.ArbustoClaro : tema.Arbusto);
                    }
                }
                else
                {
                    // Pedra 2x2
                    Pintar(pixels, largura, altura, px, py, tema.Pedra);
                    Pintar(pixels, largura, altura, px + 1, py, tema.Pedra);
                    Pintar(pixels, largura, altura, px, py + 1, tema.PedraClara);
                    Pintar(pixels, largura, altura, px + 1, py + 1, tema.Pedra);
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
