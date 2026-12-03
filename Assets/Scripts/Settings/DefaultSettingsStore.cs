namespace NodeWar.Settings
{
    public sealed class DefaultSettingsStore : IGameSettingsStore
    {
        public GameSettingsData Settings { get; private set; } = GameSettingsData.CreateDefault();

        public void SetSettings(GameSettingsData settings) => Settings = settings;
    }
}
