using UnityEngine;
using TowerDefense.Combate;

namespace TowerDefense.Mapa
{
    /// <summary>
    /// Dificuldade global escolhida no seletor de fases.
    /// Escala a vida de TODOS os inimigos (incluindo Elites, invocados e Chefes).
    /// </summary>
    public enum DificuldadeJogo
    {
        Facil = 0,
        Normal = 1,
        Dificil = 2
    }

    public static class DificuldadeJogoExtensions
    {
        public static string ObterNome(this DificuldadeJogo dificuldade)
        {
            return dificuldade switch
            {
                DificuldadeJogo.Facil => "Fácil",
                DificuldadeJogo.Normal => "Normal",
                DificuldadeJogo.Dificil => "Difícil",
                _ => "Normal"
            };
        }

        public static float ObterMultiplicadorVida(this DificuldadeJogo dificuldade)
        {
            return dificuldade switch
            {
                DificuldadeJogo.Facil => 0.5f,
                DificuldadeJogo.Normal => 1.0f,
                DificuldadeJogo.Dificil => 2.0f,
                _ => 1.0f
            };
        }

        public static string ObterResumoVida(this DificuldadeJogo dificuldade)
        {
            return dificuldade switch
            {
                DificuldadeJogo.Facil => "0,5x VIDA",
                DificuldadeJogo.Normal => "1x VIDA",
                DificuldadeJogo.Dificil => "2x VIDA",
                _ => "1x VIDA"
            };
        }

        public static Color ObterCor(this DificuldadeJogo dificuldade)
        {
            return dificuldade switch
            {
                DificuldadeJogo.Facil => new Color(0.24f, 0.84f, 0.44f, 1f),
                DificuldadeJogo.Normal => new Color(0.28f, 0.70f, 1.00f, 1f),
                DificuldadeJogo.Dificil => new Color(0.94f, 0.26f, 0.28f, 1f),
                _ => Color.white
            };
        }

        public static DificuldadeJogo Proxima(this DificuldadeJogo dificuldade)
        {
            return dificuldade switch
            {
                DificuldadeJogo.Facil => DificuldadeJogo.Normal,
                DificuldadeJogo.Normal => DificuldadeJogo.Dificil,
                _ => DificuldadeJogo.Facil
            };
        }
    }

    /// <summary>
    /// Temas visuais disponíveis na FabricaMapa (9 elementais + mapa secreto espacial).
    /// </summary>
    public enum TemaMapa
    {
        CamposVerdes,
        PlanaltoDosVentos,
        PlanicieDaTempestade,
        CanionDoDeserto,
        Vulcao,
        IlhasDoOceano,
        TundraCongelada,
        TemploCeleste,
        AbismoSombrio,
        Espaco
    }

    public readonly struct PesoElemento
    {
        public readonly Elemento? Elemento;
        public readonly float Peso;

        public PesoElemento(Elemento? elemento, float peso)
        {
            Elemento = elemento;
            Peso = peso;
        }
    }

    /// <summary>
    /// Regras de uma etapa (parte) de uma fase: visual, nome exibido, elementos, chances de modificador e Elites garantidos.
    /// </summary>
    public class ParteDaFase
    {
        public readonly string NomeExibido;
        public readonly Color CorTitulo;
        public readonly TemaMapa TemaVisual;
        public readonly PesoElemento[] PesosElementos;
        public readonly Elemento? ElementoBossFixo;
        public readonly bool BossElementoAleatorio;
        public readonly float ChanceModificador1;
        public readonly int ElitesGarantidosNoFinal;
        public readonly float ChanceModificadorElite;
        public readonly float MultiplicadorVidaParte;

        public ParteDaFase(
            string nomeExibido,
            Color corTitulo,
            TemaMapa temaVisual,
            PesoElemento[] pesosElementos,
            Elemento? elementoBossFixo,
            bool bossElementoAleatorio,
            float chanceModificador1,
            int elitesGarantidosNoFinal,
            float chanceModificadorElite,
            float multiplicadorVidaParte)
        {
            NomeExibido = nomeExibido;
            CorTitulo = corTitulo;
            TemaVisual = temaVisual;
            PesosElementos = pesosElementos;
            ElementoBossFixo = elementoBossFixo;
            BossElementoAleatorio = bossElementoAleatorio;
            ChanceModificador1 = Mathf.Clamp01(chanceModificador1);
            ElitesGarantidosNoFinal = Mathf.Max(0, elitesGarantidosNoFinal);
            ChanceModificadorElite = Mathf.Clamp01(chanceModificadorElite);
            MultiplicadorVidaParte = Mathf.Max(0.1f, multiplicadorVidaParte);
        }

        public Elemento? SortearElementoInimigo()
        {
            if (PesosElementos == null || PesosElementos.Length == 0)
                return null;

            float total = 0f;
            for (int i = 0; i < PesosElementos.Length; i++)
                total += Mathf.Max(0f, PesosElementos[i].Peso);

            if (total <= 0f)
                return PesosElementos[0].Elemento;

            float sorteio = Random.value * total;
            float acumulado = 0f;
            for (int i = 0; i < PesosElementos.Length; i++)
            {
                acumulado += Mathf.Max(0f, PesosElementos[i].Peso);
                if (sorteio <= acumulado)
                    return PesosElementos[i].Elemento;
            }

            return PesosElementos[PesosElementos.Length - 1].Elemento;
        }

        public Elemento? ObterElementoBoss()
        {
            if (BossElementoAleatorio)
                return SortearElementoInimigo();
            return ElementoBossFixo;
        }
    }

    /// <summary>
    /// Definição completa de uma das 5 fases sequenciais do jogo.
    /// </summary>
    public class DefinicaoFase
    {
        public readonly int Numero;
        public readonly int OndasBase;
        public readonly int OndasComSecreto;
        public readonly int OndaInicioParte2;
        public readonly bool TemParteSecretaPosOnda15;
        public readonly ParteDaFase Parte1;
        public readonly ParteDaFase Parte2;
        public readonly ParteDaFase ParteSecreta;
        public readonly string ResumoElementosCard;
        public readonly string ResumoDetalhesCard;
        public readonly Color CorDestaqueCard;

        public DefinicaoFase(
            int numero,
            int ondasBase,
            int ondasComSecreto,
            int ondaInicioParte2,
            bool temParteSecretaPosOnda15,
            ParteDaFase parte1,
            ParteDaFase parte2,
            ParteDaFase parteSecreta,
            string resumoElementosCard,
            string resumoDetalhesCard,
            Color corDestaqueCard)
        {
            Numero = numero;
            OndasBase = ondasBase;
            OndasComSecreto = ondasComSecreto;
            OndaInicioParte2 = ondaInicioParte2;
            TemParteSecretaPosOnda15 = temParteSecretaPosOnda15;
            Parte1 = parte1;
            Parte2 = parte2;
            ParteSecreta = parteSecreta;
            ResumoElementosCard = resumoElementosCard;
            ResumoDetalhesCard = resumoDetalhesCard;
            CorDestaqueCard = corDestaqueCard;
        }
    }

    /// <summary>
    /// Catálogo central das 5 fases sequenciais com progressão de dificuldade, transições e fase secreta.
    /// </summary>
    public static class ConfiguracaoDeFases
    {
        public const int TotalFases = 5;
        public const float ChanceSegundaRolagemModificador = 0.10f;

        private static readonly PesoElemento[] TodosElementos =
        {
            new PesoElemento(Elemento.Fogo, 1f),
            new PesoElemento(Elemento.Agua, 1f),
            new PesoElemento(Elemento.Gelo, 1f),
            new PesoElemento(Elemento.Raio, 1f),
            new PesoElemento(Elemento.Luz, 1f),
            new PesoElemento(Elemento.Escuridao, 1f),
            new PesoElemento(Elemento.Terra, 1f),
            new PesoElemento(Elemento.Vento, 1f),
            new PesoElemento(Elemento.Neutro, 1f)
        };

        private static readonly DefinicaoFase[] Fases =
        {
            // FASE 1 — Colinas Uivantes (Campos Verdes): sem elementos, sem modificadores
            new DefinicaoFase(
                numero: 1,
                ondasBase: 15,
                ondasComSecreto: 15,
                ondaInicioParte2: 0,
                temParteSecretaPosOnda15: false,
                parte1: new ParteDaFase(
                    nomeExibido: "Colinas Uivantes",
                    corTitulo: new Color(0.42f, 0.92f, 0.46f, 1f),
                    temaVisual: TemaMapa.CamposVerdes,
                    pesosElementos: null,
                    elementoBossFixo: null,
                    bossElementoAleatorio: false,
                    chanceModificador1: 0f,
                    elitesGarantidosNoFinal: 0,
                    chanceModificadorElite: 0f,
                    multiplicadorVidaParte: 1.00f),
                parte2: null,
                parteSecreta: null,
                resumoElementosCard: "SEM ELEMENTO",
                resumoDetalhesCard: "15 ONDAS • SEM MODIFICADORES",
                corDestaqueCard: new Color(0.42f, 0.90f, 0.46f, 1f)),

            // FASE 2 — Planalto dos Ventos -> Planalto Tempestuoso (Onda 10)
            new DefinicaoFase(
                numero: 2,
                ondasBase: 15,
                ondasComSecreto: 15,
                ondaInicioParte2: 10,
                temParteSecretaPosOnda15: false,
                parte1: new ParteDaFase(
                    nomeExibido: "Planalto dos Ventos",
                    corTitulo: new Color(0.46f, 0.94f, 0.78f, 1f),
                    temaVisual: TemaMapa.PlanaltoDosVentos,
                    pesosElementos: new[]
                    {
                        new PesoElemento(Elemento.Vento, 50f),
                        new PesoElemento(Elemento.Neutro, 50f)
                    },
                    elementoBossFixo: Elemento.Vento,
                    bossElementoAleatorio: false,
                    chanceModificador1: 0.10f,
                    elitesGarantidosNoFinal: 0,
                    chanceModificadorElite: 0f,
                    multiplicadorVidaParte: 1.20f),
                parte2: new ParteDaFase(
                    nomeExibido: "Planalto Tempestuoso",
                    corTitulo: new Color(1.00f, 0.88f, 0.24f, 1f),
                    temaVisual: TemaMapa.PlanicieDaTempestade,
                    pesosElementos: new[]
                    {
                        new PesoElemento(Elemento.Raio, 50f),
                        new PesoElemento(Elemento.Vento, 25f),
                        new PesoElemento(Elemento.Neutro, 25f)
                    },
                    elementoBossFixo: Elemento.Raio,
                    bossElementoAleatorio: false,
                    chanceModificador1: 0.25f,
                    elitesGarantidosNoFinal: 1,
                    chanceModificadorElite: 0f,
                    multiplicadorVidaParte: 1.32f),
                parteSecreta: null,
                resumoElementosCard: "VENTO / NEUTRO → RAIO",
                resumoDetalhesCard: "15 ONDAS • MODS 10%→25% • 1 ELITE (10+)",
                corDestaqueCard: new Color(0.32f, 0.88f, 0.74f, 1f)),

            // FASE 3 — Deserto Árido -> Deserto Escaldante (Onda 10)
            new DefinicaoFase(
                numero: 3,
                ondasBase: 15,
                ondasComSecreto: 15,
                ondaInicioParte2: 10,
                temParteSecretaPosOnda15: false,
                parte1: new ParteDaFase(
                    nomeExibido: "Deserto Árido",
                    corTitulo: new Color(0.96f, 0.70f, 0.36f, 1f),
                    temaVisual: TemaMapa.CanionDoDeserto,
                    pesosElementos: new[]
                    {
                        new PesoElemento(Elemento.Terra, 50f),
                        new PesoElemento(Elemento.Vento, 25f),
                        new PesoElemento(Elemento.Neutro, 25f)
                    },
                    elementoBossFixo: Elemento.Terra,
                    bossElementoAleatorio: false,
                    chanceModificador1: 0.15f,
                    elitesGarantidosNoFinal: 0,
                    chanceModificadorElite: 0f,
                    multiplicadorVidaParte: 1.45f),
                parte2: new ParteDaFase(
                    nomeExibido: "Deserto Escaldante",
                    corTitulo: new Color(1.00f, 0.36f, 0.16f, 1f),
                    temaVisual: TemaMapa.Vulcao,
                    pesosElementos: new[]
                    {
                        new PesoElemento(Elemento.Fogo, 50f),
                        new PesoElemento(Elemento.Terra, 25f),
                        new PesoElemento(Elemento.Neutro, 25f)
                    },
                    elementoBossFixo: Elemento.Fogo,
                    bossElementoAleatorio: false,
                    chanceModificador1: 0.40f,
                    elitesGarantidosNoFinal: 2,
                    chanceModificadorElite: 0f,
                    multiplicadorVidaParte: 1.62f),
                parteSecreta: null,
                resumoElementosCard: "TERRA / VENTO → FOGO",
                resumoDetalhesCard: "15 ONDAS • MODS 15%→40% • 2 ELITES (10+)",
                corDestaqueCard: new Color(0.95f, 0.56f, 0.24f, 1f)),

            // FASE 4 — Corrente Oceânica -> Zero Absoluto (Onda 10)
            new DefinicaoFase(
                numero: 4,
                ondasBase: 15,
                ondasComSecreto: 15,
                ondaInicioParte2: 10,
                temParteSecretaPosOnda15: false,
                parte1: new ParteDaFase(
                    nomeExibido: "Corrente Oceânica",
                    corTitulo: new Color(0.32f, 0.72f, 1.00f, 1f),
                    temaVisual: TemaMapa.IlhasDoOceano,
                    pesosElementos: new[]
                    {
                        new PesoElemento(Elemento.Agua, 75f),
                        new PesoElemento(Elemento.Neutro, 25f)
                    },
                    elementoBossFixo: Elemento.Agua,
                    bossElementoAleatorio: false,
                    chanceModificador1: 0.25f,
                    elitesGarantidosNoFinal: 0,
                    chanceModificadorElite: 0f,
                    multiplicadorVidaParte: 1.78f),
                parte2: new ParteDaFase(
                    nomeExibido: "Zero Absoluto",
                    corTitulo: new Color(0.68f, 0.94f, 1.00f, 1f),
                    temaVisual: TemaMapa.TundraCongelada,
                    pesosElementos: new[]
                    {
                        new PesoElemento(Elemento.Gelo, 50f),
                        new PesoElemento(Elemento.Agua, 25f),
                        new PesoElemento(Elemento.Vento, 25f)
                    },
                    elementoBossFixo: Elemento.Gelo,
                    bossElementoAleatorio: false,
                    chanceModificador1: 0.75f,
                    elitesGarantidosNoFinal: 2,
                    chanceModificadorElite: 0.10f,
                    multiplicadorVidaParte: 1.98f),
                parteSecreta: null,
                resumoElementosCard: "ÁGUA / NEUTRO → GELO",
                resumoDetalhesCard: "15 ONDAS • MODS 25%→75% • 2 ELITES (10+)",
                corDestaqueCard: new Color(0.34f, 0.78f, 1.00f, 1f)),

            // FASE 5 — Templo Celeste -> Ruína Abissal (Onda 10) -> Abismo das Mentiras (Secreta: 15->25)
            new DefinicaoFase(
                numero: 5,
                ondasBase: 15,
                ondasComSecreto: 25,
                ondaInicioParte2: 10,
                temParteSecretaPosOnda15: true,
                parte1: new ParteDaFase(
                    nomeExibido: "Templo Celeste",
                    corTitulo: new Color(1.00f, 0.94f, 0.62f, 1f),
                    temaVisual: TemaMapa.TemploCeleste,
                    pesosElementos: new[]
                    {
                        new PesoElemento(Elemento.Luz, 100f)
                    },
                    elementoBossFixo: Elemento.Luz,
                    bossElementoAleatorio: false,
                    chanceModificador1: 0.50f,
                    elitesGarantidosNoFinal: 0,
                    chanceModificadorElite: 0f,
                    multiplicadorVidaParte: 2.15f),
                parte2: new ParteDaFase(
                    nomeExibido: "Ruína Abissal",
                    corTitulo: new Color(0.76f, 0.44f, 1.00f, 1f),
                    temaVisual: TemaMapa.AbismoSombrio,
                    pesosElementos: new[]
                    {
                        new PesoElemento(Elemento.Escuridao, 100f)
                    },
                    elementoBossFixo: Elemento.Escuridao,
                    bossElementoAleatorio: false,
                    chanceModificador1: 0.75f,
                    elitesGarantidosNoFinal: 2,
                    chanceModificadorElite: 0.50f,
                    multiplicadorVidaParte: 2.40f),
                parteSecreta: new ParteDaFase(
                    nomeExibido: "Abismo das Mentiras",
                    corTitulo: new Color(0.96f, 0.98f, 1.00f, 1f),
                    temaVisual: TemaMapa.Espaco,
                    pesosElementos: TodosElementos,
                    elementoBossFixo: null,
                    bossElementoAleatorio: true,
                    chanceModificador1: 1.00f,
                    elitesGarantidosNoFinal: 3,
                    chanceModificadorElite: 1.00f,
                    multiplicadorVidaParte: 2.75f),
                resumoElementosCard: "LUZ → ESCURIDÃO → ???",
                resumoDetalhesCard: "15 ONDAS • MODS 50%→75% • 2 ELITES (10+)",
                corDestaqueCard: new Color(0.96f, 0.84f, 0.46f, 1f))
        };

        public static DefinicaoFase ObterFase(int numeroFase)
        {
            int idx = Mathf.Clamp(numeroFase - 1, 0, Fases.Length - 1);
            return Fases[idx];
        }

        public static DefinicaoFase[] ObterTodas() => Fases;
    }
}
