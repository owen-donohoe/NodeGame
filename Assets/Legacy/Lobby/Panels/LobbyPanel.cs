using UnityEngine;

namespace NodeWar.Lobby
{
    public abstract class LobbyPanel : MonoBehaviour
    {
        protected LobbyManager lobbyManager;
        protected PlayerProfile Profile => lobbyManager.Profile;

        public void SetManager(LobbyManager manager)
        {
            lobbyManager = manager ?? throw new System.ArgumentNullException(nameof(manager));
        }

        public virtual void OnShow() { }

        public virtual void OnHide() { }
    }
}
