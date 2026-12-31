using UnityEngine;

namespace RobYourFriend
{
    public enum MapRegion
    {
        House,
        Garage,
        Barn,
        Yard,
    }

    /// <summary>Uma construção do mapa sorteado. O visual é o que estiver no prefab.</summary>
    public class MapBuilding : MonoBehaviour
    {
        [SerializeField] private MapRegion region;
        [Tooltip("Espaço ocupado no chão (X, Z), em metros, centrado no objeto.")]
        [SerializeField] private Vector2 size = new(8f, 8f);
        [Tooltip("Vãos de entrada, na parede. Pelo menos dois: ninguém fica sem rota.")]
        [SerializeField] private Transform[] doors;
        [Tooltip("Onde o saque desta região pode nascer.")]
        [SerializeField] private Transform[] lootSpots;

        [Header("Porão (só a casa)")]
        [Tooltip("Recortes no terreno, em metros relativos à construção: X, Z, largura, comprimento.")]
        [SerializeField] private Rect[] groundHoles;
        [Tooltip("Onde a cela fica, com a mesma rotação da casa.")]
        [SerializeField] private Transform cellAnchor;

        public MapRegion Region => region;
        public Vector2 Size => size;
        public Transform[] Doors => doors;
        public Transform[] LootSpots => lootSpots;
        public Rect[] GroundHoles => groundHoles ?? System.Array.Empty<Rect>();
        public Transform CellAnchor => cellAnchor;

        /// <summary>Espaço ocupado, contando a entrada externa do porão.</summary>
        public Rect LocalFootprint
        {
            get
            {
                var area = new Rect(-size.x * 0.5f, -size.y * 0.5f, size.x, size.y);
                foreach (Rect hole in GroundHoles)
                    area = Rect.MinMaxRect(Mathf.Min(area.xMin, hole.xMin), Mathf.Min(area.yMin, hole.yMin),
                        Mathf.Max(area.xMax, hole.xMax), Mathf.Max(area.yMax, hole.yMax));
                return area;
            }
        }
    }
}
