using System;
using NodeWar.Backend;
using NodeWar.UI;
using UnityEngine;

namespace NodeWar.Core
{
    internal sealed class MatchPresentationData : MonoBehaviour
    {
        private void Awake() => RefreshArena();
        private void Update() => RefreshArena();

        private static void RefreshArena()
        {
            PlayerState state = BackendServices.LastKnownState;
            ResourceVisibility.SetLocalArena(state?.Rank?.Arena ?? 0);
        }

        internal static void ShowHold(GameplayHUDController hud, HoldStatus status)
        {
            if (status == null) throw new ArgumentNullException(nameof(status));
            hud.ShowHold(status.Title, status.Line, status.Action);
        }

        internal static void ShowRankedResult(GameplayHUDController hud, RankedResultStatus status)
        {
            if (status == null) throw new ArgumentNullException(nameof(status));
            bool gain = status.Phase == RankedResultPhase.Settled && (status.Result?.rrDelta ?? 0) > 0;
            hud.ShowRankedResult(status.Headline, status.Detail, gain);
        }

    }
}
