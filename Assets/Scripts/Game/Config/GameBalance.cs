using UnityEngine;
using NodeWar.Simulation;

namespace NodeWar.Config
{
    [CreateAssetMenu(fileName = "GameBalance", menuName = "NodeWar/Game Balance")]
    public class GameBalance : ScriptableObject
    {
        /// <summary>Resources asset name, allowing the lobby to hash balance before Gameplay loads.</summary>
        public const string SharedResourceName = "DefaultGameBalance";

        [SerializeField] private GameBalanceData data = GameBalanceData.Default();

        public GameBalanceData Data => data;

        /// <summary>The balance every match is played with. Null only if the asset has gone missing.</summary>
        public static GameBalance LoadShared()
        {
            return Resources.Load<GameBalance>(SharedResourceName);
        }
    }
}
