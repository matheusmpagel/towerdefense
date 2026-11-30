using System;
using UnityEngine;

namespace TowerDefense.Core
{
    using TowerDefense.Combate;

    /// <summary>
    /// Central de Avisos (Event Bus) do Tower Defense.
    /// Todos os sistemas publicam e escutam acontecimentos aqui via delegates e events,
    /// garantindo desacoplamento total e eliminando polling nas torres e gerenciadores.
    /// </summary>
    public static class CentralDeAvisos
    {
        // --- Delegates explícitos para cada tipo de acontecimento ---
        public delegate void InimigoHandler(Inimigo inimigo);
        public delegate void AlcanceTorreHandler(Torre torre, Inimigo inimigo);
        public delegate void DanoInimigoHandler(Inimigo inimigo, int dano, int vidaRestante);
        public delegate void InimigoMorreuHandler(Inimigo inimigo, int recompensaOuro);
        public delegate void InimigoNaBaseHandler(Inimigo inimigo, int danoNaBase);
        public delegate void TorreConstruidaHandler(Torre torre, int custo);
        public delegate void TorreAtualizadaHandler(Torre torre, int custoUpgrade, string atributoMelhorado);
        public delegate void TorreVendidaHandler(Torre torre, int valorReembolso);
        public delegate void TorreDisparouHandler(Torre torre, Inimigo alvo);
        public delegate void TorreSelecionadaHandler(Torre torreSelecionada);
        public delegate void PersonagemSelecionadoHandler(Torre prefabPersonagem);
        public delegate void EquipeAlteradaHandler();
        public delegate void OuroAlteradoHandler(int ouroAtual);
        public delegate void VidaBaseAlteradaHandler(int vidaAtual, int vidaMaxima);
        public delegate void OndaIniciadaHandler(int numeroOnda, int totalInimigos);
        public delegate void OndaConcluidaHandler(int numeroOnda);
        public delegate void JogoEncerradoHandler(bool vitoria);
        public delegate void AvisoLogadoHandler(string mensagem);

        // --- Eventos públicos ---
        public static event InimigoHandler OnInimigoSpawnado;
        public static event AlcanceTorreHandler OnInimigoEntrouNoAlcance;
        public static event AlcanceTorreHandler OnInimigoSaiuDoAlcance;
        public static event DanoInimigoHandler OnInimigoRecebeuDano;
        public static event InimigoMorreuHandler OnInimigoMorreu;
        public static event InimigoNaBaseHandler OnInimigoChegouNaBase;
        public static event TorreConstruidaHandler OnTorreConstruida;
        public static event TorreAtualizadaHandler OnTorreAtualizada;
        public static event TorreVendidaHandler OnTorreVendida;
        public static event TorreDisparouHandler OnTorreDisparou;
        public static event TorreSelecionadaHandler OnTorreSelecionada;
        public static event PersonagemSelecionadoHandler OnPersonagemSelecionado;
        public static event EquipeAlteradaHandler OnEquipeAlterada;
        public static event OuroAlteradoHandler OnOuroAlterado;
        public static event VidaBaseAlteradaHandler OnVidaBaseAlterada;
        public static event OndaIniciadaHandler OnOndaIniciada;
        public static event OndaConcluidaHandler OnOndaConcluida;
        public static event JogoEncerradoHandler OnJogoEncerrado;
        public static event AvisoLogadoHandler OnAvisoLogado;

        // --- Métodos de publicação ---

        public static void AvisarInimigoSpawnado(Inimigo inimigo)
        {
            OnInimigoSpawnado?.Invoke(inimigo);
        }

        public static void AvisarInimigoEntrouNoAlcance(Torre torre, Inimigo inimigo)
        {
            OnInimigoEntrouNoAlcance?.Invoke(torre, inimigo);
            PublicarLog($"[Sensor] Inimigo entrou no alcance de {torre.name}");
        }

        public static void AvisarInimigoSaiuDoAlcance(Torre torre, Inimigo inimigo)
        {
            OnInimigoSaiuDoAlcance?.Invoke(torre, inimigo);
        }

        public static void AvisarInimigoRecebeuDano(Inimigo inimigo, int dano, int vidaRestante)
        {
            OnInimigoRecebeuDano?.Invoke(inimigo, dano, vidaRestante);
        }

        public static void AvisarInimigoMorreu(Inimigo inimigo, int recompensaOuro)
        {
            OnInimigoMorreu?.Invoke(inimigo, recompensaOuro);
            PublicarLog($"[Combate] Inimigo derrotado (+{recompensaOuro} ouro)");
        }

        public static void AvisarInimigoChegouNaBase(Inimigo inimigo, int danoNaBase)
        {
            OnInimigoChegouNaBase?.Invoke(inimigo, danoNaBase);
            PublicarLog($"[Alerta] Inimigo atingiu a base (-{danoNaBase} vida)");
        }

        public static void AvisarTorreConstruida(Torre torre, int custo)
        {
            OnTorreConstruida?.Invoke(torre, custo);
            PublicarLog($"[Construção] {torre.name} construída (-{custo} ouro)");
        }

        public static void AvisarTorreAtualizada(Torre torre, int custoUpgrade, string atributoMelhorado)
        {
            OnTorreAtualizada?.Invoke(torre, custoUpgrade, atributoMelhorado);
            PublicarLog($"[Upgrade] {torre.NomePersonagem}: {atributoMelhorado} +20% (-{custoUpgrade} ouro)");
        }

        public static void AvisarTorreVendida(Torre torre, int valorReembolso)
        {
            OnTorreVendida?.Invoke(torre, valorReembolso);
            PublicarLog($"[Venda] {torre.NomePersonagem} vendida (+{valorReembolso} ouro)");
        }

        public static void AvisarTorreDisparou(Torre torre, Inimigo alvo)
        {
            OnTorreDisparou?.Invoke(torre, alvo);
        }

        public static void AvisarTorreSelecionada(Torre torreSelecionada)
        {
            OnTorreSelecionada?.Invoke(torreSelecionada);
        }

        public static void AvisarPersonagemSelecionado(Torre prefabPersonagem)
        {
            OnPersonagemSelecionado?.Invoke(prefabPersonagem);
        }

        public static void AvisarEquipeAlterada()
        {
            OnEquipeAlterada?.Invoke();
        }

        public static void AvisarOuroAlterado(int ouroAtual)
        {
            OnOuroAlterado?.Invoke(ouroAtual);
        }

        public static void AvisarVidaBaseAlterada(int vidaAtual, int vidaMaxima)
        {
            OnVidaBaseAlterada?.Invoke(vidaAtual, vidaMaxima);
        }

        public static void AvisarOndaIniciada(int numeroOnda, int totalInimigos)
        {
            OnOndaIniciada?.Invoke(numeroOnda, totalInimigos);
            PublicarLog($"[Onda {numeroOnda}] Iniciada ({totalInimigos} inimigos)");
        }

        public static void AvisarOndaConcluida(int numeroOnda)
        {
            OnOndaConcluida?.Invoke(numeroOnda);
            PublicarLog($"[Onda {numeroOnda}] Concluída!");
        }

        public static void AvisarJogoEncerrado(bool vitoria)
        {
            OnJogoEncerrado?.Invoke(vitoria);
            PublicarLog(vitoria ? "[Fim] VITÓRIA! Todas as ondas foram defendidas." : "[Fim] DERROTA! A base foi destruída.");
        }

        public static void PublicarLog(string mensagem)
        {
            OnAvisoLogado?.Invoke(mensagem);
        }

        /// <summary>
        /// Limpa eventuais inscritos remanescentes (útil ao reiniciar a cena ou com Domain Reload desativado).
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void LimparTodosOsEventos()
        {
            OnInimigoSpawnado = null;
            OnInimigoEntrouNoAlcance = null;
            OnInimigoSaiuDoAlcance = null;
            OnInimigoRecebeuDano = null;
            OnInimigoMorreu = null;
            OnInimigoChegouNaBase = null;
            OnTorreConstruida = null;
            OnTorreAtualizada = null;
            OnTorreVendida = null;
            OnTorreDisparou = null;
            OnTorreSelecionada = null;
            OnPersonagemSelecionado = null;
            OnEquipeAlterada = null;
            OnOuroAlterado = null;
            OnVidaBaseAlterada = null;
            OnOndaIniciada = null;
            OnOndaConcluida = null;
            OnJogoEncerrado = null;
            OnAvisoLogado = null;
        }
    }
}
