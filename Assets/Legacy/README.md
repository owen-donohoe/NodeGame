# Legacy lobby

`Lobby/` contains the compiling uGUI fallback selected when
`LobbyManager.useUIToolkitLobby` is off. `Assets/UI/` contains the Toolkit stack;
see `docs/systems/lobby-ui.md` for ownership and interfaces. Scene selection and
serialized references require a connected Editor to verify.

Legacy panels cover Home, loadout selection, profile, shop, mode/networking and
rename flows. `Prefabs/Lobby/` supplies their uGUI assets. Shared profile/loadout
data, `LobbyManager` and `TrophyBarLogic` remain under `Assets/Scripts/Lobby/`.
`GamemodePanel.cs` declares `GameModePanel`.

The in-match HUD and `NodePanelManager` belong to `match-ui`, not this fallback.
Suppressing a visual stack does not remove its runtime collaborators.

Keep scripts with their `.meta` files when an authorized move is required;
Unity references assets by GUID. Never hand-edit scenes, prefabs or `.meta` files.
Deleting the fallback requires removing code references and serialized attachments
through the appropriate owners and a connected Editor.

Wave 0 foundation attaches `Assets/Legacy/Lobby/` to `NodeWar.Lobby` through an
asmref; stream C owns its runtime code. See `docs/restructure.md` for the split.
