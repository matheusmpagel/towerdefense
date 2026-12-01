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
        public delegate void InimigoRemovidoSemDanoHandler(Inimigo inimigo);
        public delegate void ExplosaoInimigoHandler(Vector3 centro, float raio, float duracaoStun);
        public delegate void ClonesSolicitadosHandler(Inimigo clonador, int quantidade, int vidaPorClone, int indicePontoAtual, float distanciaPercorrida);
        public delegate void InvocacaoBossHandler(Inimigo boss, int quantidadeFrente, int quantidadeBase);
        public delegate void CriaturaForteBossHandler(Inimigo boss);
        public delegate void RaioAtordoarTorreHandler(Inimigo boss, Torre torreAlvo, float duracaoStun);
        public delegate void TorreDestruidaPorBossHandler(Inimigo boss, Torre torreAlvo);
        public delegate void QteIniciadoHandler(Inimigo boss, char[] letras, float duracaoSegundos);
        public delegate void QteOrbesIniciadoHandler(Inimigo boss, int quantidadeOrbes, float duracaoSegundos);
        public delegate void QteSolicitadoHandler(DadosQteBoss dados);
        public delegate void QteConcluidoHandler(Inimigo boss, bool sucesso);
        public delegate void AlertaBossHandler(TipoBoss tipoBoss, Action aoSpawnar);
        public delegate void BossDerrotadoHandler(TipoBoss tipoBoss);
        public delegate void TorreLentidaoCadenciaHandler(Torre torre, float reducaoFracao, float duracaoSegundos);
        public delegate void TorreCorrupcaoCuraHandler(Torre torre, Inimigo bossAlvo, float duracaoSegundos);
        public delegate void InimigosEspeciaisBossHandler(Inimigo boss, Vector3 origem, int quantidade, ModificadorInimigo modForcado, bool garantirModificadoresAleatorios);
        public delegate void TorreConstruidaHandler(Torre torre, int custo);
        public delegate void TorreAtualizadaHandler(Torre torre, int custoUpgrade);
        public delegate void TorreVendidaHandler(Torre torre, int valorReembolso);
        public delegate void TorreDisparouHandler(Torre torre, Inimigo alvo);
        public delegate void TorreSelecionadaHandler(Torre torreSelecionada);
        public delegate void PersonagemSelecionadoHandler(Torre prefabPersonagem);
        public delegate void EquipeAlteradaHandler();
        public delegate void EstrelasAlteradasHandler(int estrelasAtuais, int variacao);
        public delegate void OuroAlteradoHandler(int ouroAtual);
        public delegate void VidaBaseAlteradaHandler(int vidaAtual, int vidaMaxima);
        public delegate void OndaIniciadaHandler(int numeroOnda, int totalInimigos);
        public delegate void OndaConcluidaHandler(int numeroOnda);
        public delegate void CountdownOndaHandler(int proximaOnda, int segundosRestantes);
        public delegate void JogoEncerradoHandler(bool vitoria);
        public delegate void VelocidadeJogoAlteradaHandler(float multiplicador);
        public delegate void AvisoLogadoHandler(string mensagem);
        public delegate void PoderAtivadoHandler(Torre torre, string nomePoder);
        public delegate void OuroBonusHandler(Torre torre, int quantidade);
        public delegate void BaseCuradaHandler(int quantidade);
        public delegate void PoderAtingiuHandler(Torre torre, Inimigo inimigo);
        public delegate void BannerFaseHandler(string nomeFase, Color corTitulo);
        public delegate void TransicaoFaseHandler(string nomeFase, Color corTitulo, Action aoNoPicoBranco, Action aoConcluir);
        public delegate void TotalOndasAlteradoHandler(int ondaAtual, int novoTotalOndas);

        // --- Eventos públicos ---
        public static event InimigoHandler OnInimigoSpawnado;
        public static event AlcanceTorreHandler OnInimigoEntrouNoAlcance;
        public static event AlcanceTorreHandler OnInimigoSaiuDoAlcance;
        public static event DanoInimigoHandler OnInimigoRecebeuDano;
        public static event InimigoMorreuHandler OnInimigoMorreu;
        public static event InimigoNaBaseHandler OnInimigoChegouNaBase;
        public static event Action OnPosInimigoChegouNaBase;
        public static event InimigoRemovidoSemDanoHandler OnInimigoRemovidoSemDano;
        public static event ExplosaoInimigoHandler OnExplosaoInimigo;
        public static event ClonesSolicitadosHandler OnClonesSolicitados;
        public static event InvocacaoBossHandler OnInvocacaoBoss;
        public static event CriaturaForteBossHandler OnCriaturaForteBoss;
        public static event RaioAtordoarTorreHandler OnRaioAtordoarTorre;
        public static event TorreDestruidaPorBossHandler OnTorreDestruidaPorBoss;
        public static event QteIniciadoHandler OnQteIniciado;
        public static event QteOrbesIniciadoHandler OnQteOrbesIniciado;
        public static event QteSolicitadoHandler OnQteSolicitado;
        public static event QteConcluidoHandler OnQteConcluido;
        public static event AlertaBossHandler OnAlertaBossSolicitado;
        public static event BossDerrotadoHandler OnBossDerrotado;
        public static event TorreLentidaoCadenciaHandler OnTorreLentidaoCadencia;
        public static event TorreCorrupcaoCuraHandler OnTorreCorrompidaCuraBoss;
        public static event Action OnTorresDescongeladas;
        public static event InimigosEspeciaisBossHandler OnInimigosEspeciaisBossSolicitados;
        public static event TorreConstruidaHandler OnTorreConstruida;
        public static event TorreAtualizadaHandler OnTorreAtualizada;
        public static event TorreVendidaHandler OnTorreVendida;
        public static event TorreDisparouHandler OnTorreDisparou;
        public static event TorreSelecionadaHandler OnTorreSelecionada;
        public static event PersonagemSelecionadoHandler OnPersonagemSelecionado;
        public static event EquipeAlteradaHandler OnEquipeAlterada;
        public static event EstrelasAlteradasHandler OnEstrelasAlteradas;
        public static event OuroAlteradoHandler OnOuroAlterado;
        public static event VidaBaseAlteradaHandler OnVidaBaseAlterada;
        public static event OndaIniciadaHandler OnOndaIniciada;
        public static event OndaConcluidaHandler OnOndaConcluida;
        public static event CountdownOndaHandler OnCountdownOnda;
        public static event JogoEncerradoHandler OnJogoEncerrado;
        public static event VelocidadeJogoAlteradaHandler OnVelocidadeJogoAlterada;
        public static event AvisoLogadoHandler OnAvisoLogado;
        public static event PoderAtivadoHandler OnPoderAtivado;
        public static event OuroBonusHandler OnOuroBonus;
        public static event BaseCuradaHandler OnBaseCurada;
        public static event PoderAtingiuHandler OnPoderAtingiu;
        public static event BannerFaseHandler OnBannerFase;
        public static event TransicaoFaseHandler OnTransicaoFaseSolicitada;
        public static event TotalOndasAlteradoHandler OnTotalOndasAlterado;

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
            if (inimigo != null && inimigo.DerrotaImediataNaBase)
            {
                string nomeAlvo = inimigo.EhBoss
                    ? $"Boss {inimigo.TipoBossAtual.ObterNome()}"
                    : "Criatura Suprema do Boss";
                PublicarLog($"[ALERTA CRÍTICO] {nomeAlvo} atingiu a base! Derrota imediata!");
            }
            else
            {
                PublicarLog($"[Alerta] Inimigo atingiu a base (-{danoNaBase} vida)");
            }

            OnInimigoChegouNaBase?.Invoke(inimigo, danoNaBase);
            OnPosInimigoChegouNaBase?.Invoke();
        }

        public static void AvisarExplosaoInimigo(Vector3 centro, float raio, float duracaoStun)
        {
            OnExplosaoInimigo?.Invoke(centro, raio, duracaoStun);
            PublicarLog($"[Explosivo] Explosão! Torres no alcance atordoadas por {duracaoStun:0.#}s.");
        }

        public static void AvisarClonesSolicitados(Inimigo clonador, int quantidade, int vidaPorClone, int indicePontoAtual, float distanciaPercorrida)
        {
            OnClonesSolicitados?.Invoke(clonador, quantidade, vidaPorClone, indicePontoAtual, distanciaPercorrida);
            PublicarLog($"[Clonador] {clonador.name} se dividiu em {quantidade} inimigos!");
        }

        public static void AvisarInimigoRemovidoSemDano(Inimigo inimigo, string motivoLog = null)
        {
            OnInimigoRemovidoSemDano?.Invoke(inimigo);
            if (!string.IsNullOrEmpty(motivoLog))
                PublicarLog(motivoLog);
        }

        public static void AvisarInvocacaoBoss(Inimigo boss, int quantidadeFrente, int quantidadeBase)
        {
            OnInvocacaoBoss?.Invoke(boss, quantidadeFrente, quantidadeBase);
            PublicarLog($"[Boss Invocador] Invocou {quantidadeFrente + quantidadeBase} inimigos ({quantidadeFrente} à frente, {quantidadeBase} da base)!");
        }

        public static void AvisarCriaturaForteBoss(Inimigo boss)
        {
            OnCriaturaForteBoss?.Invoke(boss);
            PublicarLog("[Suguru Geto] QTE falhou! Invocou uma criatura forte (75x vida — metade da vida do Boss)!");
        }

        public static void AvisarRaioAtordoarTorre(Inimigo boss, Torre torreAlvo, float duracaoStun)
        {
            OnRaioAtordoarTorre?.Invoke(boss, torreAlvo, duracaoStun);
            if (torreAlvo != null)
                PublicarLog($"[Boss Mago] Raio atordoou {torreAlvo.NomePersonagem} por {duracaoStun:0.#}s!");
        }

        public static void AvisarTorreDestruidaPorBoss(Inimigo boss, Torre torreAlvo)
        {
            OnTorreDestruidaPorBoss?.Invoke(boss, torreAlvo);
            if (torreAlvo != null)
                PublicarLog($"[Boss Mago] Raio destruidor deletou {torreAlvo.NomePersonagem}!");
        }

        public static void AvisarQteIniciado(Inimigo boss, char[] letras, float duracaoSegundos)
        {
            OnQteIniciado?.Invoke(boss, letras, duracaoSegundos);
            PublicarLog($"[ALERTA BOSS] Carregando ataque mortal! Pressione as {letras.Length} letras em {duracaoSegundos:0.#}s!");
        }

        public static void AvisarQteOrbesIniciado(Inimigo boss, int quantidadeOrbes, float duracaoSegundos)
        {
            OnQteOrbesIniciado?.Invoke(boss, quantidadeOrbes, duracaoSegundos);
            PublicarLog($"[ALERTA BOSS] Invocador carregando criatura suprema! Clique nos {quantidadeOrbes} orbes verdes em {duracaoSegundos:0.#}s!");
        }

        public static void AvisarQteSolicitado(DadosQteBoss dados)
        {
            if (dados == null) return;
            OnQteSolicitado?.Invoke(dados);
            PublicarLog($"[ALERTA BOSS] {dados.Titulo} — {dados.Subtitulo}");
        }

        public static void AvisarQteConcluido(Inimigo boss, bool sucesso)
        {
            OnQteConcluido?.Invoke(boss, sucesso);
        }

        public static void AvisarAlertaBoss(TipoBoss tipoBoss, Action aoSpawnar)
        {
            PublicarLog($"[ALERTA DE CHEFE] {tipoBoss.ObterNome().ToUpperInvariant()} está chegando!");
            if (OnAlertaBossSolicitado != null)
                OnAlertaBossSolicitado.Invoke(tipoBoss, aoSpawnar);
            else
                aoSpawnar?.Invoke();
        }

        public static void AvisarBossDerrotado(TipoBoss tipoBoss)
        {
            if (tipoBoss == TipoBoss.Nenhum) return;
            OnBossDerrotado?.Invoke(tipoBoss);
            PublicarLog($"[CHEFE DERROTADO] VOCÊ DERROTOU {tipoBoss.ObterNome().ToUpperInvariant()}, AGORA ELE ESTÁ LIBERADO NA LOJA!");
        }

        public static void AvisarTorreLentidaoCadencia(Torre torre, float reducaoFracao, float duracaoSegundos)
        {
            if (torre == null || duracaoSegundos <= 0f) return;
            OnTorreLentidaoCadencia?.Invoke(torre, reducaoFracao, duracaoSegundos);
        }

        public static void AvisarTorreCorrompidaCuraBoss(Torre torre, Inimigo bossAlvo, float duracaoSegundos)
        {
            if (torre == null || bossAlvo == null || duracaoSegundos <= 0f) return;
            OnTorreCorrompidaCuraBoss?.Invoke(torre, bossAlvo, duracaoSegundos);
        }

        public static void AvisarTorresDescongeladas()
        {
            OnTorresDescongeladas?.Invoke();
        }

        public static void AvisarInimigosEspeciaisBoss(Inimigo boss, Vector3 origem, int quantidade,
            ModificadorInimigo modForcado = ModificadorInimigo.Nenhum, bool garantirModificadoresAleatorios = false)
        {
            if (quantidade <= 0) return;
            OnInimigosEspeciaisBossSolicitados?.Invoke(boss, origem, quantidade, modForcado, garantirModificadoresAleatorios);
        }

        public static void AvisarTorreConstruida(Torre torre, int custo)
        {
            OnTorreConstruida?.Invoke(torre, custo);
            PublicarLog($"[Construção] {torre.name} construída (-{custo} ouro)");
        }

        public static void AvisarTorreAtualizada(Torre torre, int custoUpgrade)
        {
            OnTorreAtualizada?.Invoke(torre, custoUpgrade);
            PublicarLog($"[Upgrade] {torre.NomePersonagem} Nv.{torre.UpgradesFeitos}: atributos +20% / cadência -20% (-{custoUpgrade} ouro)");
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

        public static void AvisarEstrelasAlteradas(int estrelasAtuais, int variacao = 0)
        {
            OnEstrelasAlteradas?.Invoke(estrelasAtuais, variacao);
            if (variacao > 0)
                PublicarLog($"[Estrelas] +{variacao} estrelas! (Total: {estrelasAtuais})");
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

        public static void AvisarCountdownOnda(int proximaOnda, int segundosRestantes)
        {
            OnCountdownOnda?.Invoke(proximaOnda, segundosRestantes);
        }

        public static void AvisarJogoEncerrado(bool vitoria)
        {
            OnJogoEncerrado?.Invoke(vitoria);
            PublicarLog(vitoria ? "[Fim] VITÓRIA! Todas as ondas foram defendidas." : "[Fim] DERROTA! A base foi destruída.");
        }

        public static void AvisarVelocidadeJogoAlterada(float multiplicador)
        {
            OnVelocidadeJogoAlterada?.Invoke(multiplicador);
            PublicarLog($"[Velocidade] Partida em {multiplicador:0.#}x");
        }

        public static void AvisarPoderAtivado(Torre torre, string nomePoder)
        {
            OnPoderAtivado?.Invoke(torre, nomePoder);
            PublicarLog($"[Poder] {torre.NomePersonagem}: {nomePoder}!");
        }

        public static void AvisarOuroBonus(Torre torre, int quantidade)
        {
            OnOuroBonus?.Invoke(torre, quantidade);
            PublicarLog($"[Poder] {torre.NomePersonagem} rendeu +{quantidade} ouro");
        }

        /// <summary>Dano causado por um poder (sem log, para não poluir a HUD; usado pelos efeitos visuais).</summary>
        public static void AvisarPoderAtingiu(Torre torre, Inimigo inimigo)
        {
            OnPoderAtingiu?.Invoke(torre, inimigo);
        }

        public static void AvisarBaseCurada(int quantidade)
        {
            OnBaseCurada?.Invoke(quantidade);
            PublicarLog($"[Poder] Base curada em +{quantidade}");
        }

        public static void AvisarBannerFase(string nomeFase, Color corTitulo)
        {
            OnBannerFase?.Invoke(nomeFase, corTitulo);
        }

        public static void AvisarTransicaoFase(string nomeFase, Color corTitulo, Action aoNoPicoBranco, Action aoConcluir)
        {
            PublicarLog($"[Transição] Entrando em {nomeFase}!");
            if (OnTransicaoFaseSolicitada != null)
            {
                OnTransicaoFaseSolicitada.Invoke(nomeFase, corTitulo, aoNoPicoBranco, aoConcluir);
            }
            else
            {
                aoNoPicoBranco?.Invoke();
                aoConcluir?.Invoke();
            }
        }

        public static void AvisarTotalOndasAlterado(int ondaAtual, int novoTotalOndas)
        {
            OnTotalOndasAlterado?.Invoke(ondaAtual, novoTotalOndas);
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
            OnPosInimigoChegouNaBase = null;
            OnInimigoRemovidoSemDano = null;
            OnExplosaoInimigo = null;
            OnClonesSolicitados = null;
            OnInvocacaoBoss = null;
            OnCriaturaForteBoss = null;
            OnRaioAtordoarTorre = null;
            OnTorreDestruidaPorBoss = null;
            OnQteIniciado = null;
            OnQteOrbesIniciado = null;
            OnQteSolicitado = null;
            OnQteConcluido = null;
            OnAlertaBossSolicitado = null;
            OnBossDerrotado = null;
            OnTorreLentidaoCadencia = null;
            OnTorreCorrompidaCuraBoss = null;
            OnTorresDescongeladas = null;
            OnInimigosEspeciaisBossSolicitados = null;
            OnTorreConstruida = null;
            OnTorreAtualizada = null;
            OnTorreVendida = null;
            OnTorreDisparou = null;
            OnTorreSelecionada = null;
            OnPersonagemSelecionado = null;
            OnEquipeAlterada = null;
            OnEstrelasAlteradas = null;
            OnOuroAlterado = null;
            OnVidaBaseAlterada = null;
            OnOndaIniciada = null;
            OnOndaConcluida = null;
            OnCountdownOnda = null;
            OnJogoEncerrado = null;
            OnVelocidadeJogoAlterada = null;
            OnAvisoLogado = null;
            OnPoderAtivado = null;
            OnOuroBonus = null;
            OnBaseCurada = null;
            OnPoderAtingiu = null;
            OnBannerFase = null;
            OnTransicaoFaseSolicitada = null;
            OnTotalOndasAlterado = null;
        }
    }
}
