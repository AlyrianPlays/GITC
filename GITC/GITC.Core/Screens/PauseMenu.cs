namespace GITC.Core
{
    // Esc during a mission or in the overworld. Everything behind it is frozen.
    internal class PauseMenu : MenuScreen
    {
        protected override string title { get { return Loc.Get("Menu_Paused"); } }

        public PauseMenu(GITCGame currGame) : base(currGame)
        {
            GameState State() { return currGame.currGameState; }
            shade = 0.8f;
            items.Add(new MenuItem() { label = () => Loc.Get("Menu_Resume"), activate = () => State().Resume() });
            items.Add(new MenuItem() { label = () => Loc.Get("Menu_Settings"), activate = () => State().OpenSettings() });
            items.Add(new MenuItem() { label = () => Loc.Get("Menu_Abandon"), enabled = () => State().currMission != null, activate = () => State().AbandonMission() });
            items.Add(new MenuItem() { label = () => Loc.Get("Menu_MainMenu"), activate = () => State().EnterMainMenu() });
            items.Add(new MenuItem() { label = () => Loc.Get("Menu_Quit"), activate = () => currGame.Exit() });
            onBack = () => State().Resume();
        }
    }
}
