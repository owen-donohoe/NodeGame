using System.Collections.Generic;
using UnityEngine;
using NodeWar.Simulation;

namespace NodeWar.Core
{
    public interface IDraftPresenter
    {
        void Initialize(NodeWar.UI.IDraftInteraction manager, int localPlayerID);

        // True while a networked draft waits for the opponent's ready handshake,
        // false once the reveal begins. Nothing else is on screen until SweepIn.
        void ShowWaiting(bool waiting);
        void ShowInitialReveal(BoardConfigData.InitialDistrictPlacement[] placements);
        void SweepIn(DraftState state, int localPlayerID);
        void SweepOut();
        void UpdateTimer(float remaining, float total);
        void OnTurnChanged(DraftState state, int localPlayerID);
        void OnPlacementConfirmed(DraftPlacement placement);

        // The world-space objects standing on the board when the draft ends.
        // MatchTransitionController takes them over and dissolves them as the
        // real nodes arrive, so they must outlive the presenter.
        List<GameObject> GetPersistentPlacements();

        // The placement the player has parked but not confirmed, if any.
        // False when nothing is parked - mid-drag does not count, because the
        // finger is still moving and nothing has been chosen yet.
        bool TryGetPendingPlacement(out int slotIndex, out int gridX, out int gridZ);
    }
}
