using UnityEngine;
using NodeWar.Simulation;

namespace NodeWar.View
{
    /// <summary>Authored board and UI art for one district.</summary>
    [CreateAssetMenu(fileName = "DistrictVisual", menuName = "NodeWar/District Visual")]
    public sealed class DistrictVisual : ScriptableObject
    {
        [Tooltip("Which district this describes. One asset per DistrictType; " +
                 "DistrictVisualTable rejects duplicates.")]
        public DistrictType district;

        [Header("Board")]
        [Tooltip("The node prefab variant placed on the board, under " +
                 "Assets/Prefabs/Game/RevisedNodes/. Null means this district " +
                 "has no board art at all -- true today for Forge, Village and " +
                 "Watchtower.")]
        public GameObject boardPrefab;

        [Tooltip("Quick tuning for how this district's art sits on the board, applied ON TOP of the " +
                 "prefab's own layout (the prefab stays the main place for layout). Moves the art, not " +
                 "the node: the node's ground, collider and position stay put. Offset is in the node's " +
                 "local space, so Y raises or sinks the art. Leave at zero / 1 to change nothing.")]
        public Vector3 boardOffset = Vector3.zero;

        [Tooltip("Extra rotation of the art in degrees, on top of the prefab's. Zero changes nothing.")]
        public Vector3 boardEuler = Vector3.zero;

        [Tooltip("Uniform scale of the art about the node's centre, on top of the prefab's. 1 changes nothing.")]
        public float boardScale = 1f;

        [Header("Flat art")]
        [Tooltip("The small UI icon: Workshop grid, node sheet, anywhere the " +
                 "district is named rather than stood on.")]
        public Sprite icon;

        [Tooltip("The draft board piece. Larger and squarer than the icon, and " +
                 "read at arm's length rather than in a row of text. Falls back " +
                 "to the icon when unset, so one drawing can serve both until " +
                 "they are worth separating.")]
        public Sprite sticker;

        [Header("Identity")]
        [Tooltip("The district's own colour, for chips, borders and effect " +
                 "tints. Not a player colour -- ownership is PlayerColors, and " +
                 "these two must never be confused on screen.")]
        public Color accent = Color.white;

        public Sprite StickerOrIcon => sticker != null ? sticker : icon;

        /// <summary>True when any board tuning is set. With none, spawned nodes are left exactly as the prefab made them.</summary>
        public bool HasBoardTuning => !BoardArtRules.IsIdentity(boardOffset.x, boardOffset.y, boardOffset.z,
            boardEuler.x, boardEuler.y, boardEuler.z, BoardArtRules.SafeScale(boardScale));

        public bool IsUnillustrated => boardPrefab == null && icon == null && sticker == null;
    }
}
