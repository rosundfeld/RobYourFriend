using System;
using UnityEngine;

namespace RobYourFriend
{
    /// <summary>Chance relativa de um saque nascer em cada região.</summary>
    [Serializable]
    public struct RegionWeights
    {
        [Min(0f)] public float house;
        [Min(0f)] public float garage;
        [Min(0f)] public float barn;
        [Min(0f)] public float yard;

        public float this[MapRegion region] => region switch
        {
            MapRegion.House => house,
            MapRegion.Garage => garage,
            MapRegion.Barn => barn,
            _ => yard,
        };
    }

    /// <summary>Estrutura extra do mapa e quantas cabem em densidade 1.</summary>
    [Serializable]
    public struct StructureEntry
    {
        public MapBuilding prefab;
        [Min(0)] public int count;
    }

    [CreateAssetMenu(menuName = "Rob Your Friend/Map Settings")]
    public class MapSettingsSO : ScriptableObject
    {
        [Header("Seed")]
        [Tooltip("0 sorteia um mapa por partida. Outro número repete sempre o mesmo.")]
        public int fixedSeed;

        [Header("Tamanho e posições fixas (metros; 1 célula = 1 m)")]
        [Tooltip("Lado do mapa. Depois de mudar, use 'Ajustar cena ao tamanho' no objeto Map e salve a cena.")]
        [Min(60)] public int size = 100;
        [Tooltip("Centro da propriedade: a casa (com a cela no porão) nasce perto daqui.")]
        public Vector3 center;
        public Vector3 thiefStart = new(30f, 0f, -44f);
        [Tooltip("Onde a Kombi estaciona.")]
        public Vector3 vanStart = new(38f, 0f, -42f);
        [Tooltip("Onde o saque é entregue, ao lado da Kombi.")]
        public Vector3 dropZone = new(38f, 0f, -38f);
        [Tooltip("Portão de fuga, no muro norte.")]
        public float gateX = 38f;

        [Header("Espaçamento")]
        [Tooltip("Vão mínimo entre as paredes de duas construções.")]
        public float buildingGap = 12f;
        [Tooltip("Quanto a casa pode se afastar do centro.")]
        public float houseRing = 6f;
        [Tooltip("Distância das outras construções até o centro (mínima e máxima).")]
        public Vector2 ringFromCenter = new(16f, 37f);
        [Tooltip("Distância máxima até a casa: o dono carrega o ladrão até o porão.")]
        public float maxFromHouse = 40f;
        [Tooltip("Lado do pátio livre para manobrar a Kombi.")]
        public float yardSize = 20f;
        [Tooltip("Faixa da pista até o portão, sem obstáculos.")]
        public float roadWidth = 8f;

        [Header("Distância da entrega (em linha reta; a pé é sempre igual ou maior)")]
        public float minLootDistance = 32f;
        [Tooltip("Casa e garagem, onde vão os itens valiosos.")]
        public float minValuableDistance = 48f;

        [Header("Construções obrigatórias")]
        public MapBuilding house;
        public MapBuilding garage;
        public MapBuilding barn;

        [Header("Estruturas extras (espalhadas pelo mapa inteiro)")]
        [Tooltip("Multiplica as quantidades abaixo e a cobertura. 0 deixa só a casa, a garagem e o celeiro.")]
        [Range(0f, 2f)] public float density = 1f;
        public StructureEntry[] structures;
        [Tooltip("Vão mínimo entre uma estrutura extra e qualquer outra coisa sólida.")]
        [Min(2f)] public float structureGap = 4f;
        [Tooltip("O mapa é dividido nesta grade e cada quadrado recebe uma estrutura antes de repetir: evita vazios.")]
        [Min(1)] public int structureGrid = 5;

        [Header("Cobertura")]
        [Tooltip("Sólida: bloqueia passagem e tiro.")]
        public GameObject crates;
        public int crateCount = 30;
        [Tooltip("Sólida: tronco bloqueia, copa não.")]
        public GameObject tree;
        public int treeCount = 30;
        [Tooltip("Sem colisor: só esconde, e deita quando a Kombi passa.")]
        public GameObject cornPatch;
        public int cornCount = 45;
        [Tooltip("Caminho de terra de 1 m de comprimento (eixo Z), sem colisor.")]
        public GameObject path;

        [Header("Saque por tamanho")]
        public RegionWeights small = new() { house = 4f, garage = 2f, barn = 2f, yard = 2f };
        public RegionWeights medium = new() { house = 3f, garage = 3f, barn = 3f, yard = 1f };
        public RegionWeights large = new() { house = 3f, garage = 6f, barn = 1f, yard = 0f };

        public RegionWeights Weights(LootSize lootSize) => lootSize switch
        {
            LootSize.Large => large,
            LootSize.Medium => medium,
            _ => small,
        };
    }
}
