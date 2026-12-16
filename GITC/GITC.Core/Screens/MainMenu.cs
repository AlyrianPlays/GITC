namespace GITC.Core
{
    // The first screen: New / Continue / Settings / Quit. Starting over asks twice when there is progress to lose.
    internal class MainMenu : MenuScreen
    {
        private bool confirmingNew { get; set; }

        //TODO: localize
        protected override string title { get { return "GUY IN THE CHAIR"; } }
        protected override string footer { get { return confirmingNew ? "The old save is kept as " + SaveManager.SAVEFILE + SaveManager.PREVIOUSSUFFIX : "Up/Down: choose    Enter: select"; } }

        public MainMenu(GITCGame currGame) : base(currGame)
        {
            SaveManager Saves() { return currGame.currGameState.saveManager; }
            titleScale = 6f;
            items.Add(new MenuItem() { label = () => "CONTINUE", enabled = () => Saves().hasProgress, activate = () => currGame.currGameState.EnterOverworld() });
            items.Add(new MenuItem()
            {
                label = () => confirmingNew ? "ERASE YOUR PROGRESS? ENTER AGAIN TO CONFIRM" : "NEW GAME",
                activate = () =>
                {
                    if (Saves().hasProgress && !confirmingNew)
                    {
                        confirmingNew = true;
                        return;
                    }
                    currGame.currGameState.NewGame();
                }
            });
            items.Add(new MenuItem() { label = () => "SETTINGS", activate = () => currGame.currGameState.OpenSettings() });
            items.Add(new MenuItem() { label = () => "QUIT", activate = () => currGame.Exit() });
        }

        public override void Open()
        {
            base.Open();
            confirmingNew = false;
        }

        public override void Update(Microsoft.Xna.Framework.GameTime gameTime, InputManager input)
        {
            int before = selectedIndex;
            base.Update(gameTime, input);
            // Moving away from the row takes the question back
            if (selectedIndex != before)
                confirmingNew = false;
        }
    }
}
