namespace NodeWar.Settings
{
    public interface IGameSettingsStore
    {
        GameSettingsData Settings { get; }
        void SetSettings(GameSettingsData settings);
    }
}
