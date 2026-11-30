using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Combate;
using TowerDefense.Core;

namespace TowerDefense.Sistemas
{
    /// <summary>
    /// Gerencia todos os personagens (prefabs de Torres) disponíveis no projeto e quais estão equipados
    /// para serem levados à partida. Persiste entre recarregamentos de cena e publica OnEquipeAlterada.
    /// </summary>
    public static class GerenciadorDeEquipe
    {
        public const int MaxEquipados = 5;

        private static readonly List<Torre> _disponiveis = new List<Torre>();
        private static readonly List<Torre> _equipados = new List<Torre>();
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetarEstado()
        {
            _disponiveis.Clear();
            _equipados.Clear();
            _inicializado = false;
        }

        public static void GarantirInicializado()
        {
            if (_inicializado)
            {
                _disponiveis.RemoveAll(t => t == null);
                _equipados.RemoveAll(t => t == null);
                if (_disponiveis.Count > 0)
                    return;
            }

            _inicializado = true;
            _disponiveis.Clear();
            _equipados.Clear();

            Torre[] carregados = Resources.LoadAll<Torre>("Prefabs");
            if (carregados != null && carregados.Length > 0)
            {
                // Ordena para manter ordem consistente (TorreBasica primeiro)
                System.Array.Sort(carregados, (a, b) => string.CompareOrdinal(a.name, b.name));
                for (int i = 0; i < carregados.Length; i++)
                {
                    if (carregados[i] != null && !_disponiveis.Contains(carregados[i]))
                        _disponiveis.Add(carregados[i]);
                }
            }

            // Equipa o primeiro personagem por padrão para permitir clicar em "Jogar" direto
            if (_disponiveis.Count > 0)
                _equipados.Add(_disponiveis[0]);
        }

        public static bool EstaEquipado(Torre prefab)
        {
            GarantirInicializado();
            return prefab != null && _equipados.Contains(prefab);
        }

        public static bool Equipar(Torre prefab)
        {
            GarantirInicializado();
            if (prefab == null || _equipados.Contains(prefab) || _equipados.Count >= MaxEquipados)
                return false;

            _equipados.Add(prefab);
            CentralDeAvisos.AvisarEquipeAlterada();
            return true;
        }

        public static bool Desequipar(Torre prefab)
        {
            GarantirInicializado();
            if (prefab == null || !_equipados.Remove(prefab))
                return false;

            CentralDeAvisos.AvisarEquipeAlterada();
            return true;
        }

        public static bool AlternarEquipamento(Torre prefab)
        {
            if (EstaEquipado(prefab))
                return Desequipar(prefab);
            return Equipar(prefab);
        }
    }
}
