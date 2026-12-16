namespace GITC.Core
{
    // Esc during a mission or in the overworld. Everything behind it is frozen.
    internal class PauseMenu : MenuScreen
    {
        //TODO: localize
        protected override string title { get { return "PAUSED"; } }

        public PauseMenu(GITCGame currGame) : base(currGame)
        {
            GameState State() { return currGame.currGameState; }
            shade = 0.8f;
            items.Add(new MenuItem() { label = () => "RESUME", activate = () => State().Resume() });
            items.Add(new MenuItem() { label = () => "SETTINGS", activate = () => State().OpenSettings() });
            items.Add(new MenuItem() { label = () => "ABANDON CONTRACT", enabled = () => State().currMission != null, activate = () => State().AbandonMission() });
            items.Add(new MenuItem() { label = () => "MAIN MENU", activate = () => State().EnterMainMenu() });
            items.Add(new MenuItem() { label = () => "QUIT", activate = () => currGame.Exit() });
            onBack = () => State().Resume();
        }
    }
}
