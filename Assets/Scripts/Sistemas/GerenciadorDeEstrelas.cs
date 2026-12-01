using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Sistemas
{
    /// <summary>
    /// Gerencia a moeda persistente "Estrelas" (por fora das fases) e o estado de boas-vindas
    /// da loja de personagens. Persiste via PlayerPrefs entre partidas e sessões, e publica
    /// eventos pela CentralDeAvisos (sem Update()/polling).
    /// </summary>
    public static class GerenciadorDeEstrelas
    {
        public const int EstrelasPorOndaConcluida = 5;
        public const int CustoPersonagemLoja = 50;
        public const int QuantidadePersonagensIniciais = 2;

        private const string ChaveEstrelas = "TD_Meta_Estrelas";
        private const string ChaveAvisoIniciais = "TD_Meta_AvisoIniciaisVisto";

        private static int _estrelas;
        private static bool _avisoIniciaisExibido;
        private static bool _inicializado;

        public static int Estrelas
        {
            get
            {
                GarantirInicializado();
                return _estrelas;
            }
        }

        public static bool AvisoIniciaisExibido
        {
            get
            {
                GarantirInicializado();
                return _avisoIniciaisExibido;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetarCacheEmMemoria()
        {
            _estrelas = 0;
            _avisoIniciaisExibido = false;
            _inicializado = false;
        }

        public static void GarantirInicializado()
        {
            if (_inicializado)
                return;

            _inicializado = true;
            _estrelas = Mathf.Max(0, PlayerPrefs.GetInt(ChaveEstrelas, 0));
            _avisoIniciaisExibido = PlayerPrefs.GetInt(ChaveAvisoIniciais, 0) != 0;
        }

        public static void AdicionarEstrelas(int quantidade)
        {
            GarantirInicializado();
            if (quantidade <= 0)
                return;

            _estrelas += quantidade;
            Salvar();
            CentralDeAvisos.AvisarEstrelasAlteradas(_estrelas, quantidade);
        }

        public static bool TentarGastarEstrelas(int quantidade)
        {
            GarantirInicializado();
            if (quantidade <= 0)
                return true;
            if (_estrelas < quantidade)
                return false;

            _estrelas -= quantidade;
            Salvar();
            CentralDeAvisos.AvisarEstrelasAlteradas(_estrelas, -quantidade);
            return true;
        }

        public static void MarcarAvisoIniciaisExibido()
        {
            GarantirInicializado();
            if (_avisoIniciaisExibido)
                return;

            _avisoIniciaisExibido = true;
            Salvar();
        }

        public static void ResetarProgresso()
        {
            _inicializado = true;
            _estrelas = 0;
            _avisoIniciaisExibido = false;
            PlayerPrefs.DeleteKey(ChaveEstrelas);
            PlayerPrefs.DeleteKey(ChaveAvisoIniciais);
            PlayerPrefs.Save();
            CentralDeAvisos.AvisarEstrelasAlteradas(_estrelas, 0);
        }

        private static void Salvar()
        {
            PlayerPrefs.SetInt(ChaveEstrelas, _estrelas);
            PlayerPrefs.SetInt(ChaveAvisoIniciais, _avisoIniciaisExibido ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
