using UnityEngine;
using UnityEngine.SceneManagement;
using NodeWar.Simulation;
using NodeWar.Config;
using NodeWar.UI;
using NodeWar.View;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;

namespace NodeWar.Core
{
    public class MatchTransitionController : MonoBehaviour
    {
        [Header("Placeholder Removal")]
        [Tooltip("How far up placeholders fly before being destroyed.")]
        [SerializeField] private float placeholderFlyUpDistance = 10f;
        [Tooltip("Duration of each placeholder's fly-up animation.")]
        [SerializeField] private float placeholderFlyDuration = 0.8f;
        [Tooltip("Delay between each successive placeholder starting its fly-up.")]
        [SerializeField] private float placeholderStaggerDelay = 0.12f;

        [Tooltip("How long the squash before launch takes.")]
        [SerializeField] private float placeholderSquashDuration = 0.14f;
        [Tooltip("Scale multiplier at the bottom of the squash. Wider and shorter " +
                 "than 1 reads as gathering to jump.")]
        [SerializeField] private Vector3 placeholderSquashScale = new Vector3(1.18f, 0.72f, 1.18f);
        [Tooltip("Scale multiplier at the top of the launch. Thinner and taller " +
                 "than 1 reads as speed.")]
        [SerializeField] private Vector3 placeholderLaunchScale = new Vector3(0.55f, 1.5f, 0.55f);

        [Header("Post-Removal Timing")]
        [Tooltip("Seconds to wait after all placeholders begin removal before starting node startup.")]
        [SerializeField] private float delayAfterPlaceholderRemoval = 1.5f;
        [Tooltip("Seconds to wait after node startup wave begins before showing countdown.")]
        [SerializeField] private float delayAfterNodeStartup = 1.0f;

        [Header("Node Startup Wave")]
        [Tooltip("Delay per manhattan-distance unit from grid center. Controls wave speed.")]
        [SerializeField] private float nodeStartupDelayPerGridDistance = 0.14f;

        [Header("Node Breakdown Wave (Game Over)")]
        [Tooltip("Delay per world-unit distance from the losing core. Controls collapse wave speed.")]
        [SerializeField] private float nodeBreakdownDelayPerWorldUnit = 0.04f;

        [Header("Countdown")]
        [Tooltip("Prefab with CountdownUI component. Screen-space overlay canvas.")]
        [SerializeField] private GameObject countdownPrefab;

        // Set by GameManager when the UI Toolkit HUD is on, so the countdown is
        // drawn by whichever stack is live rather than by both.
        private ICountdownPresenter countdownPresenter;
        public void SetCountdownPresenter(ICountdownPresenter presenter)
        {
            countdownPresenter = presenter;
        }
        public System.Action<int> OnRequestPlayerSideSwitch;
        public System.Action OnStartupTransitionComplete;
        public void PlayPostDraftTransition(int localPlayerID,
            List<GameObject> placeholdersToRemove,
            NodePresentation[] nodePresentations,
            SimulationState state, BoardConfig boardConfig)
        {
            StartCoroutine(PostDraftSequence(
                localPlayerID, placeholdersToRemove, nodePresentations, state, boardConfig));
        }
        public void PlayNodeStartupWave(NodePresentation[] nodePresentations,
            SimulationState state, BoardConfig boardConfig)
        {
            if (nodePresentations == null) return;

            float centerX = (boardConfig.Data.gridCols - 1) * 0.5f;
            float centerZ = (boardConfig.Data.gridRows - 1) * 0.5f;

            for (int i = 0; i < nodePresentations.Length; i++)
            {
                if (nodePresentations[i] == null) continue;

                NodeData node = state.nodes[i];
                float dist = Mathf.Abs(node.gridX - centerX) + Mathf.Abs(node.gridZ - centerZ);
                float delay = dist * nodeStartupDelayPerGridDistance;

                nodePresentations[i].SetHidden();
                nodePresentations[i].PlayStartup(delay);
            }
        }
        public void PlayNodeBreakdownWave(NodePresentation[] nodePresentations,
            SimulationState state)
        {
            if (nodePresentations == null) return;

            int loserID = state.winnerID == 0 ? 1 : 0;
            int originNode = state.players[loserID].coreNodeID;
            Vector3 origin = nodePresentations[originNode] != null
                ? nodePresentations[originNode].transform.position
                : Vector3.zero;

            for (int i = 0; i < nodePresentations.Length; i++)
            {
                if (nodePresentations[i] == null) continue;

                float dist = Vector3.Distance(nodePresentations[i].transform.position, origin);
                float delay = dist * nodeBreakdownDelayPerWorldUnit;

                nodePresentations[i].PlayBreakdown(delay);
            }
        }

        private IEnumerator PostDraftSequence(int localPlayerID,
            List<GameObject> placeholders,
            NodePresentation[] nodePresentations,
            SimulationState state, BoardConfig boardConfig)
        {
            OnRequestPlayerSideSwitch?.Invoke(localPlayerID);
            AnimatePlaceholdersAway(placeholders);
            yield return new WaitForSeconds(delayAfterPlaceholderRemoval);
            PlayNodeStartupWave(nodePresentations, state, boardConfig);
            yield return new WaitForSeconds(delayAfterNodeStartup);
            ICountdownPresenter presenter = countdownPresenter;
            if (presenter == null && countdownPrefab != null)
            {
                GameObject countdownGO = Instantiate(countdownPrefab);
                presenter = countdownGO.GetComponent<CountdownUI>();
                if (presenter == null)
                    throw new System.InvalidOperationException("The countdown prefab requires CountdownUI.");
            }
            if (presenter != null)
            {
                bool finished = false;
                presenter.PlayCountdown(() => finished = true);
                while (!finished) yield return null;
            }
            OnStartupTransitionComplete?.Invoke();
        }

        private void AnimatePlaceholdersAway(List<GameObject> placeholders)
        {
            if (placeholders == null || placeholders.Count == 0) return;

            for (int i = 0; i < placeholders.Count; i++)
            {
                if (placeholders[i] == null) continue;

                GameObject obj = placeholders[i];
                Transform t = obj.transform;
                float delay = i * placeholderStaggerDelay;

                // DraftUI ends every placement with a punch scale. A piece
                // placed on the last turn can still be inside it when this
                // runs, and two tweens writing one scale is how a box ends up
                // inside out.
                t.DOKill();

                Vector3 baseScale = t.localScale;

                // Squash, then launch. The position tween starts only after the
                // squash, and nothing in either leg moves downward.
                Sequence seq = DOTween.Sequence();

                seq.AppendInterval(delay);

                seq.Append(t.DOScale(Vector3.Scale(baseScale, placeholderSquashScale),
                                     placeholderSquashDuration)
                            .SetEase(Ease.OutQuad));

                seq.Append(t.DOMove(t.position + Vector3.up * placeholderFlyUpDistance,
                                    placeholderFlyDuration)
                            .SetEase(Ease.InQuad));

                seq.Join(t.DOScale(Vector3.Scale(baseScale, placeholderLaunchScale),
                                   placeholderFlyDuration)
                          .SetEase(Ease.InQuad));

                seq.OnComplete(() => { if (obj != null) Destroy(obj); });
            }
        }
    }
}