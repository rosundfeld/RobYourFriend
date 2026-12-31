using Unity.Netcode;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>A seed do mapa é do servidor; cada máquina monta o mapa quando ela muda.</summary>
    public partial class MatchManager
    {
        [Tooltip("Vazio: a cena não sorteia mapa.")]
        [SerializeField] private MapGenerator map;

        private readonly NetworkVariable<int> mapSeed = new();

        public int MapSeed => mapSeed.Value;

        /// <summary>Do lado de fora do muro. Sem mapa sorteado, nada está fora.</summary>
        public bool IsOutsideMap(Vector3 point)
        {
            if (map == null || map.Layout == null) return false;
            float half = map.Settings.size * 0.5f;
            return Mathf.Abs(point.x) > half || Mathf.Abs(point.z) > half;
        }

        /// <summary>Perto da entrega o dono não arma nada e o cachorro dele não ataca.</summary>
        public bool IsNearDelivery(Vector3 point) => kombi != null
            && Vector3.ProjectOnPlane(point - kombi.transform.position, Vector3.up).magnitude < kombi.OwnerKeepOut;

        /// <summary>Servidor: quem saiu preso deixa de estar marcado quando a cela é aberta.</summary>
        public void ServerForgetJailed() => jailed.Clear();

        private void SpawnMap()
        {
            mapSeed.OnValueChanged += OnMapSeed;
            if (IsServer) ServerNewMap();
            else OnMapSeed(0, mapSeed.Value);
        }

        private void ServerNewMap()
        {
            if (map == null) return;
            mapSeed.Value = map.Settings.fixedSeed != 0 ? map.Settings.fixedSeed : Random.Range(1, int.MaxValue);
        }

        private void OnMapSeed(int previous, int seed)
        {
            if (map != null && seed != 0) map.Build(seed);
        }
    }
}
