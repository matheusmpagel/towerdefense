using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Core;

namespace TowerDefense.Sistemas
{
    /// <summary>
    /// Gerencia os personagens disponíveis na loja, quais foram desbloqueados (2 escolhas iniciais gratuitas
    /// + compras por 50 Estrelas) e quais estão equipados no time (até 5).
    /// O jogador inicia sem personagens. Persiste via PlayerPrefs e publica OnEquipeAlterada.
    /// </summary>
    public static class GerenciadorDeEquipe
    {
        public const int MaxEquipados = 5;
        public const int MaxEscolhasIniciais = GerenciadorDeEstrelas.QuantidadePersonagensIniciais;
        public const int CustoDesbloqueio = GerenciadorDeEstrelas.CustoPersonagemLoja;

        private const string ChaveDesbloqueados = "TD_Meta_Desbloqueados";
        private const string ChaveEquipados = "TD_Meta_Equipados";
        private const string ChaveEscolhasIniciaisUsadas = "TD_Meta_EscolhasIniciaisUsadas";

        private static readonly List<Torre> _disponiveis = new List<Torre>();
        private static readonly HashSet<Torre> _desbloqueados = new HashSet<Torre>();
        private static readonly List<Torre> _equipados = new List<Torre>();
        private static int _escolhasIniciaisUsadas;
        private static bool _inicializado;

        public static IReadOnlyList<Torre> Disponiveis
        {
            get
            {
                GarantirInicializado();
                return _disponiveis;
            }
        }

        public static IReadOnlyList<Torre> Equipados
        {
            get
            {
                GarantirInicializado();
                return _equipados;
            }
        }

        public static int TotalDesbloqueados
        {
            get
            {
                GarantirInicializado();
                return _desbloqueados.Count;
            }
        }

        public static int EscolhasIniciaisRestantes
        {
            get
            {
                GarantirInicializado();
                return Mathf.Max(0, MaxEscolhasIniciais - _escolhasIniciaisUsadas);
            }
        }

        public static bool TemEscolhaInicialDisponivel => EscolhasIniciaisRestantes > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetarEstado()
        {
            _disponiveis.Clear();
            _desbloqueados.Clear();
            _equipados.Clear();
            _escolhasIniciaisUsadas = 0;
            _inicializado = false;
        }

        public static void GarantirInicializado()
        {
            if (_inicializado)
            {
                _disponiveis.RemoveAll(t => t == null);
                _desbloqueados.RemoveWhere(t => t == null);
                _equipados.RemoveAll(t => t == null);
                if (_disponiveis.Count > 0)
                    return;
            }

            _inicializado = true;
            _disponiveis.Clear();
            _desbloqueados.Clear();
            _equipados.Clear();

            GerenciadorDeEstrelas.GarantirInicializado();

            var porNome = new Dictionary<string, Torre>(System.StringComparer.Ordinal);
            Torre[] carregados = Resources.LoadAll<Torre>("Prefabs");
            if (carregados != null && carregados.Length > 0)
            {
                System.Array.Sort(carregados, (a, b) => string.CompareOrdinal(a.name, b.name));
                for (int i = 0; i < carregados.Length; i++)
                {
                    if (carregados[i] != null && !_disponiveis.Contains(carregados[i]))
                    {
                        _disponiveis.Add(carregados[i]);
                        porNome[carregados[i].name] = carregados[i];
                    }
                }
            }

            // Carrega progresso salvo (jogador novo começa com 0 personagens desbloqueados e 0 equipados)
            _escolhasIniciaisUsadas = Mathf.Clamp(
                PlayerPrefs.GetInt(ChaveEscolhasIniciaisUsadas, 0),
                0,
                MaxEscolhasIniciais);

            CarregarListaSalva(ChaveDesbloqueados, porNome, t => _desbloqueados.Add(t));
            CarregarListaSalva(ChaveEquipados, porNome, t =>
            {
                if (_desbloqueados.Contains(t) && !_equipados.Contains(t) && _equipados.Count < MaxEquipados)
                    _equipados.Add(t);
            });
        }

        public static bool EstaDesbloqueado(Torre prefab)
        {
            GarantirInicializado();
            return prefab != null && _desbloqueados.Contains(prefab);
        }

        public static bool EstaEquipado(Torre prefab)
        {
            GarantirInicializado();
            return prefab != null && _equipados.Contains(prefab);
        }

        public static bool PodeDesbloquear(Torre prefab)
        {
            GarantirInicializado();
            if (prefab == null || _desbloqueados.Contains(prefab) || !_disponiveis.Contains(prefab))
                return false;

            return TemEscolhaInicialDisponivel || GerenciadorDeEstrelas.Estrelas >= CustoDesbloqueio;
        }

        /// <summary>
        /// Desbloqueia um personagem da loja: grátis nas 2 escolhas iniciais (já equipando no time
        /// se houver vaga) ou custando 50 Estrelas após as escolhas iniciais.
        /// </summary>
        public static bool TentarDesbloquear(Torre prefab, out bool foiEscolhaInicial)
        {
            GarantirInicializado();
            foiEscolhaInicial = false;

            if (prefab == null || _desbloqueados.Contains(prefab) || !_disponiveis.Contains(prefab))
                return false;

            if (TemEscolhaInicialDisponivel)
            {
                _escolhasIniciaisUsadas++;
                _desbloqueados.Add(prefab);
                foiEscolhaInicial = true;

                // Facilita o início: equipa automaticamente o personagem inicial se houver slot livre
                if (_equipados.Count < MaxEquipados && !_equipados.Contains(prefab))
                    _equipados.Add(prefab);
            }
            else
            {
                if (!GerenciadorDeEstrelas.TentarGastarEstrelas(CustoDesbloqueio))
                    return false;

                _desbloqueados.Add(prefab);
            }

            SalvarProgresso();
            CentralDeAvisos.AvisarEquipeAlterada();
            return true;
        }

        public static bool Equipar(Torre prefab)
        {
            GarantirInicializado();
            if (prefab == null || !_desbloqueados.Contains(prefab)
                || _equipados.Contains(prefab) || _equipados.Count >= MaxEquipados)
                return false;

            _equipados.Add(prefab);
            SalvarProgresso();
            CentralDeAvisos.AvisarEquipeAlterada();
            return true;
        }

        public static bool Desequipar(Torre prefab)
        {
            GarantirInicializado();
            if (prefab == null || !_equipados.Remove(prefab))
                return false;

            SalvarProgresso();
            CentralDeAvisos.AvisarEquipeAlterada();
            return true;
        }

        public static bool AlternarEquipamento(Torre prefab)
        {
            if (EstaEquipado(prefab))
                return Desequipar(prefab);
            return Equipar(prefab);
        }

        public static void ResetarProgresso()
        {
            GarantirInicializado();
            _desbloqueados.Clear();
            _equipados.Clear();
            _escolhasIniciaisUsadas = 0;

            PlayerPrefs.DeleteKey(ChaveDesbloqueados);
            PlayerPrefs.DeleteKey(ChaveEquipados);
            PlayerPrefs.DeleteKey(ChaveEscolhasIniciaisUsadas);
            PlayerPrefs.Save();

            GerenciadorDeEstrelas.ResetarProgresso();
            CentralDeAvisos.AvisarEquipeAlterada();
        }

        private static void CarregarListaSalva(string chave, Dictionary<string, Torre> porNome, System.Action<Torre> adicionar)
        {
            string salvo = PlayerPrefs.GetString(chave, "");
            if (string.IsNullOrEmpty(salvo))
                return;

            string[] nomes = salvo.Split('|');
            for (int i = 0; i < nomes.Length; i++)
            {
                string nome = nomes[i];
                if (!string.IsNullOrEmpty(nome) && porNome.TryGetValue(nome, out Torre torre) && torre != null)
                    adicionar(torre);
            }
        }

        private static void SalvarProgresso()
        {
            var nomesDesbloqueados = new List<string>(_desbloqueados.Count);
            foreach (Torre t in _desbloqueados)
            {
                if (t != null)
                    nomesDesbloqueados.Add(t.name);
            }

            var nomesEquipados = new List<string>(_equipados.Count);
            for (int i = 0; i < _equipados.Count; i++)
            {
                if (_equipados[i] != null)
                    nomesEquipados.Add(_equipados[i].name);
            }

            PlayerPrefs.SetString(ChaveDesbloqueados, string.Join("|", nomesDesbloqueados));
            PlayerPrefs.SetString(ChaveEquipados, string.Join("|", nomesEquipados));
            PlayerPrefs.SetInt(ChaveEscolhasIniciaisUsadas, _escolhasIniciaisUsadas);
            PlayerPrefs.Save();
        }
    }
}
