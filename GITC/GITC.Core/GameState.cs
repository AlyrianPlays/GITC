using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.CodeDom;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.Serialization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GITC.Core
{
    internal class GameState
    {
        //Deprecated: never used here; sprites belong to the modules now (AnimatedSprite, T-13.1)
        //public Sprite mainChar { get; set; }
        //public List<Sprite> activeSprites { get; set; }
        //public List<Sprite> elementSprites { get; set; }
        public GameStates currentGameState { get; set; }
        public InputManager input { get; set; }
        public Mission currMission { get; set; }
        // Colours the module borders and logo; follows the mission, the overworld sets its own
        public CompanyTheme currentTheme { get; set; }
        // The running mission's modules (null outside a mission)
        public ModuleManager moduleManager { get { return currMission?.moduleManager; } }
        public SaveManager saveManager { get; set; }
        // True once the end of currMission has been recorded in the save
        private bool missionReported { get; set; }
        // Missions the last win opened for the first time (shown in the overworld)
        private List<string> openedMissions { get; set; }
        public MissionResultScreen resultScreen { get; set; }
        public Overworld overworld { get; set; }
        public SceneRunner sceneRunner { get; set; }
        public MainMenu mainMenu { get; set; }
        public PauseMenu pauseMenu { get; set; }
        public SettingsScreen settingsScreen { get; set; }
        // What the pause menu is covering, and what the settings screen goes back to
        private GameStates pausedState { get; set; }
        private GameStates settingsReturnState { get; set; }
        private KeyboardState lastDebugKeys { get; set; }
        //TESTING: F12
        public DebugOverlay debugOverlay { get; set; }
        private bool wasWindowActive { get; set; }
        // Pass-throughs to InputManager, kept so existing callers keep working
        public MouseState currMouseState { get { return input.currMouseState; } }
        public MouseState lastMouseState { get { return input.lastMouseState; } }
        public List<bool> currKeyStates { get { return input.currKeyStates; } }
        public List<bool> lastKeyStates { get { return input.lastKeyStates; } }
        public double currGameTime { get; set; }
        public double lastGameTime { get; set; }
        public GITCGame currGame { get; set; }
        //Deprecated: the console moved into TIMModule (T-5.1)
        //public StringBuilder userText { get; set; }
        //public String consoleToken { get; set;  }
        //public String[] consoleHistory { get; set; }
        //public const int CONSOLEHISTORY_SIZE = 27;
        //public const int CONSOLEWRITELINE_SIZE = 102-11;
        //public const int CONSOLEMAXHEIGHT = 63*8;
        //public const int CONSOLEMINWIDTH = 11*8;
        //public const int CONSOLEMAXWIDTH = 102*8;
        public GameState(GITCGame currGame)
        {
            this.currGame = currGame;
            input = new InputManager(currGame);
            currentTheme = CompanyTheme.neutral;
            saveManager = new SaveManager();
            saveManager.Load();
            saveManager.ApplySettings(currGame.currUserInfo);
            Localization.LocalizationManager.SetCulture(Localization.LocalizationManager.ChooseLanguage(saveManager.current.language));
            overworld = new Overworld(currGame);
            sceneRunner = new SceneRunner(currGame);
            resultScreen = new MissionResultScreen(currGame);
            mainMenu = new MainMenu(currGame);
            pauseMenu = new PauseMenu(currGame);
            settingsScreen = new SettingsScreen(currGame);
            debugOverlay = new DebugOverlay(currGame);
            //Deprecated: console state moved into TIMModule (T-5.1)
        //    consoleToken = "USER:> ";
        //    consoleHistory = new String[CONSOLEHISTORY_SIZE];
        //    userText = new StringBuilder(consoleToken);
        //    // Subscribe to the text input event
        //    currGame.Window.TextInput += OnTextInput;
            //testing
            //mainChar = new Sprite();
            //Deprecated: the game started straight in the debug mission before the main menu existed (T-11.6)
            //currentGameState = GameStates.play;
            currentGameState = GameStates.mainmenu;
            mainMenu.selectedIndex = saveManager.hasProgress ? 0 : 1;
            currGameTime = 0;
            lastGameTime = 0;
            if (WantsDebugMission())
                StartDebugMission();
        }

        //TESTING, REMOVE AFTER: any of the mission test switches skips the menu and starts the debug mission
        private static bool WantsDebugMission()
        {
            foreach (string name in new[] { "GITC_DEBUGMISSION", "GITC_DEBUGSECONDS", "GITC_DEBUGCHALLENGE", "GITC_DEBUGMAZE", "GITC_DEVFAV", "GITC_DEVLIDAR", "GITC_DEVVITALS", "GITC_DEVSCROLL" })
                if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(name)))
                    return true;
            return false;
        }

        public void EnterMainMenu()
        {
            if (saveManager.isDirty)
                saveManager.Save();
            currMission = null;
            currentTheme = CompanyTheme.neutral;
            currentGameState = GameStates.mainmenu;
            mainMenu.Open();
        }

        public void EnterOverworld()
        {
            overworld.ApplyTheme();
            currentGameState = GameStates.overworld;
        }

        public void NewGame()
        {
            saveManager.NewGame();
            overworld = new Overworld(currGame);
            EnterOverworld();
        }

        // From a running mission or the overworld
        public void Pause()
        {
            pausedState = currentGameState;
            currentGameState = GameStates.pause;
            pauseMenu.Open();
        }

        public void Resume()
        {
            currentGameState = pausedState;
        }

        // Leaves the mission without a result: nothing is recorded, nothing is lost
        public void AbandonMission()
        {
            currMission = null;
            EnterOverworld();
        }

        public void OpenSettings()
        {
            settingsReturnState = currentGameState;
            currentGameState = GameStates.settings;
            settingsScreen.Open();
        }

        // Everything drawn looks its text up each frame. Lines already printed in a console stay as they were, except the
        // overworld's greeting when the language is chosen from the main menu.
        public void LanguageChanged(string code)
        {
            saveManager.current.language = code;
            if (settingsReturnState == GameStates.mainmenu)
                overworld = new Overworld(currGame);
        }

        public void CloseSettings()
        {
            currentGameState = settingsReturnState;
        }

        //TESTING, REMOVE AFTER: a bare mission with every module on (the missions in companies/debug.json are more useful)
        private void StartDebugMission()
        {
            MissionDef debugDef = new MissionDef() { id = "debug_mission", companyId = "swiftail", name = "Debug mission", durationSeconds = 60, startingOps = 30 };
            //TESTING: env var GITC_DEBUGSECONDS shortens the mission so the end screens can be reached without keys
            if (int.TryParse(Environment.GetEnvironmentVariable("GITC_DEBUGSECONDS"), out int debugSeconds))
                debugDef.durationSeconds = debugSeconds;
            StartMission(debugDef);
            //TESTING: env var GITC_DEBUGCHALLENGE=1 raises a 30 s command challenge at the start so the banner can be seen without keys
            if (Environment.GetEnvironmentVariable("GITC_DEBUGCHALLENGE") == "1")
                currMission.moduleManager.Raise(new ModuleEvent(ModuleEventTypes.command_required, ModuleTypes.fav, 30, "unlock barrier"));
            //TESTING: env var GITC_DEBUGMAZE=1 raises a 60 s maze request at the start
            if (Environment.GetEnvironmentVariable("GITC_DEBUGMAZE") == "1")
                currMission.moduleManager.Raise(new ModuleEvent(ModuleEventTypes.maze_required, ModuleTypes.pm, 60));
        }

        // Plays a scene in the colours of a company, then carries on with whatever comes next
        public void PlayScene(string sceneId, string companyId, Action next)
        {
            currentTheme = CompanyTheme.FromCompany(companyId);
            currentGameState = GameStates.scene;
            sceneRunner.Play(sceneId, next);
        }

        // Starts a mission, after its intro scene if it has one and has not been won yet
        public void StartMission(MissionDef def)
        {
            if (!string.IsNullOrEmpty(def.introSceneId) && !saveManager.IsMissionCompleted(def.id))
                PlayScene(def.introSceneId, def.companyId, () => BeginMission(def));
            else
                BeginMission(def);
        }

        // Replaces whatever is running with a fresh run of a mission
        private void BeginMission(MissionDef def)
        {
            currMission = new Mission(currGame, def);
            missionReported = false;
            openedMissions = new List<string>();
            currentTheme = currMission.theme;
            currentGameState = GameStates.play;
        }

        private void ReturnToOverworld()
        {
            overworld.MissionEnded(currMission, openedMissions);
            currMission = null;
            EnterOverworld();
        }

        public void Update(GameTime gameTime)
        {
            if (currGameTime != 0)
                lastGameTime = currGameTime;
            currGameTime = gameTime.TotalGameTime.TotalMilliseconds;

            // Set key states
            DevTools.Update(currGame, gameTime, input);
            input.Update();
            debugOverlay.Update(input);

            //TESTING, REMOVE AFTER: confirm Pressed fires once per key press
            foreach (KeyBinds kb in Enum.GetValues(typeof(KeyBinds)))
                if (input.Pressed(kb))
                    System.Diagnostics.Debug.WriteLine("Pressed " + kb);

            //TESTING, REMOVE AFTER: F7 = HIM takeover, F8 = command challenge 'unlock barrier' (8 s), F9 = -10 OP, F10 = +10 OP, F11 = jump to 5 seconds left
            KeyboardState debugKeys = input.currKeyboard;
            if (currMission != null && currentGameState == GameStates.play)
            {
                if (debugKeys.IsKeyDown(Keys.F9) && !lastDebugKeys.IsKeyDown(Keys.F9))
                    currMission.moduleManager.Raise(new ModuleEvent(ModuleEventTypes.op_penalty, ModuleTypes.pm, 10));
                if (debugKeys.IsKeyDown(Keys.F10) && !lastDebugKeys.IsKeyDown(Keys.F10))
                    currMission.moduleManager.Raise(new ModuleEvent(ModuleEventTypes.op_gain, ModuleTypes.pm, 10));
                if (debugKeys.IsKeyDown(Keys.F7) && !lastDebugKeys.IsKeyDown(Keys.F7))
                    currMission.moduleManager.Raise(new ModuleEvent(ModuleEventTypes.him_started, ModuleTypes.pm));
                if (debugKeys.IsKeyDown(Keys.F8) && !lastDebugKeys.IsKeyDown(Keys.F8))
                    currMission.moduleManager.Raise(new ModuleEvent(ModuleEventTypes.command_required, ModuleTypes.fav, 8, "unlock barrier"));
                if (debugKeys.IsKeyDown(Keys.F11) && !lastDebugKeys.IsKeyDown(Keys.F11))
                    currMission.timeRemaining = Math.Min(currMission.timeRemaining, 5f);
            }
            lastDebugKeys = debugKeys;

            // Switching to another window pauses a running mission; it stays paused until the player resumes it
            bool windowActive = DevTools.IsWindowActive(currGame);
            bool focusLost = wasWindowActive && !windowActive;
            wasWindowActive = windowActive;
            if (focusLost && currentGameState == GameStates.play && currMission?.status == MissionStatus.running)
            {
                Pause();
                return;
            }

            // Esc opens the pause menu (the menus handle their own Esc). Not over a finished mission: Enter is the way on from there.
            bool missionOver = currentGameState == GameStates.play && currMission?.status != MissionStatus.running;
            if (input.Pressed(KeyBinds.settings) && !missionOver && (currentGameState == GameStates.play || currentGameState == GameStates.overworld))
            {
                Pause();
                return;
            }

            // Update game state logic here
            switch (currentGameState)
            {
                case GameStates.settings:
                    settingsScreen.Update(gameTime, input);
                    break;
                case GameStates.inventory:
                    break;
                case GameStates.play:
                    PlayHandler(gameTime);
                    break;
                case GameStates.mainmenu:
                    mainMenu.Update(gameTime, input);
                    break;
                case GameStates.overworld:
                    //Deprecated: Enter restarted the debug mission until the real overworld existed (T-11.1); `mission` does that now
                    //if (input.Pressed(KeyBinds.confirm))
                    //    StartDebugMission();
                    overworld.Update(gameTime, input);
                    break;
                case GameStates.interact:
                    break;
                case GameStates.scene:
                    sceneRunner.Update(gameTime, input);
                    break;
                case GameStates.pause:
                    // Modules are frozen while paused
                    //Deprecated: Q quit from the pause stub, the pause menu has a Quit row now (T-11.6)
                    //if (input.KeyPressed(Keys.Q))
                    //    currGame.Exit();
                    pauseMenu.Update(gameTime, input);
                    break;
                default:
                    break;
            }

            // Flags and secrets found in the overworld are written straight away (a mission saves when it ends)
            if (saveManager.isDirty && currentGameState == GameStates.overworld)
                saveManager.Save();

            UpdateMusic();

            // TIMModule drains the typed queue while it is focused; whatever is left is dropped here
            input.ClearTyped();
        }

        //Deprecated: the console moved into TIMModule (T-5.1)
        //internal void OnTextInput(object sender, TextInputEventArgs e)
        //{
        //    // Typing only reaches the console while the TIM is focused (D2); T-5.1 moves the console into TIMModule
        //    if (currentGameState != GameStates.play || currMission == null || currMission.status != MissionStatus.running
        //        || moduleManager.focusedModule != ModuleTypes.tim)
        //        return;

        //    // Handle Backspace
        //    if (e.Key == Microsoft.Xna.Framework.Input.Keys.Back)
        //    {
        //        if (userText.Length > consoleToken.Length)
        //        {
        //            if (userText.ToString().EndsWith(Environment.NewLine))
        //            {
        //                userText.Remove(userText.Length - Environment.NewLine.Length, Environment.NewLine.Length);
        //            }
        //            if (userText.ToString().Replace(Environment.NewLine, "").Length > consoleToken.Length) 
        //            {
        //                userText.Remove(userText.Length - 1, 1);
        //            }
        //        }
        //    }
        //    // Handle Enter/Return if you want to submit text
        //    else if (e.Key == Microsoft.Xna.Framework.Input.Keys.Enter)
        //    {
        //        SubmitText();
        //    }
        //    // Append valid character typing (filters out unprintable keys automatically)
        //    else if (e.Character != '\0' && !char.IsControl(e.Character))
        //    {
        //        if (userText.Length > 0 && userText.ToString().Replace(Environment.NewLine,"").Length % CONSOLEWRITELINE_SIZE == 0)
        //        {
        //            userText.Append(Environment.NewLine);
        //        }
        //        userText.Append(e.Character);
        //    }
        //}

        //public static int GetLineCount(string input)
        //{
        //    if (string.IsNullOrEmpty(input)) return 0;

        //    int count = 1;
        //    int index = 0;

        //    while ((index = input.IndexOf('\n', index)) != -1)
        //    {
        //        count++;
        //        index++;
        //    }

        //    return count;
        //}
        //private void SubmitText()
        //{
        //    int userLineNum = GetLineCount(userText.ToString());
        //    string[] userLines = userText.ToString().Split(Environment.NewLine);
        //    for (int k = 0; k < userLineNum; k++)
        //    {
        //        for (int i = CONSOLEHISTORY_SIZE - 1; i > 0; i--)
        //        {
        //            consoleHistory[i] = consoleHistory[i - 1];
        //        }
        //        consoleHistory[0] = userLines[k];
        //    }
        //    ProcessCommand();
        //    userText.Clear();
        //    userText = new StringBuilder(consoleToken);
        //}

        //private void ProcessCommand()
        //{
        //    string command = userText.ToString().Remove(0,consoleToken.Length).Split(' ')[0];
        //    string args = string.Join(' ',userText.ToString().Remove(0, consoleToken.Length).Split(' ')[1..]);
        //    if (Enum.GetNames<Commands>().Contains(command))
        //    {
        //        switch (Enum.Parse(typeof(Commands), command))
        //        {
        //            case Commands.echo:
        //                string[] outputLines = string.Join(Environment.NewLine, Enumerable.Range(0, (args.Length + CONSOLEWRITELINE_SIZE - 1) / CONSOLEWRITELINE_SIZE).Select(i => args.ToString().Substring(i * CONSOLEWRITELINE_SIZE, Math.Min(CONSOLEWRITELINE_SIZE, args.Length - i * CONSOLEWRITELINE_SIZE)))).Split(Environment.NewLine);
        //                int outputLineNum = GetLineCount(string.Join(Environment.NewLine,outputLines));
        //                for (int k = 0; k < outputLineNum; k++)
        //                {
        //                    for (int i = CONSOLEHISTORY_SIZE - 1; i > 0; i--)
        //                    {
        //                        consoleHistory[i] = consoleHistory[i - 1];
        //                    }
        //                    consoleHistory[0] = outputLines[k];
        //                }
        //                break;
        //        }
        //    }
        //}
        public void PlayHandler(GameTime gameTime)
        {
            // Time since last frame
            double deltaTime = currGameTime - lastGameTime;

            if (currMission == null)
                return;
            currMission.Update(gameTime, input);

            // Record the end of the mission once (autosave)
            if (currMission.status != MissionStatus.running && !missionReported)
            {
                missionReported = true;
                currGame.audio?.Play(currMission.status == MissionStatus.won ? "mission_win" : "mission_lose");
                //Debug missions never touch the real save
                if (!currMission.def.id.StartsWith("debug"))
                    openedMissions = saveManager.OnMissionEnded(currMission.def.id, currMission.status == MissionStatus.won, currMission.operatorPoints, currMission.def.unlocks);
                System.Diagnostics.Debug.WriteLine("Mission " + currMission.def.id + " " + currMission.status + " with " + currMission.operatorPoints + " OP");
            }

            // Result screen is up: Enter goes on to the win scene, if any, and then the overworld
            if (currMission.status != MissionStatus.running && input.Pressed(KeyBinds.confirm))
            {
                if (currMission.status == MissionStatus.won && !string.IsNullOrEmpty(currMission.def.winSceneId))
                    PlayScene(currMission.def.winSceneId, currMission.def.companyId, ReturnToOverworld);
                else
                    ReturnToOverworld();
            }
        }

        // What is on screen behind any menu: looks through settings to what opened them, and through pause to what it froze
        private GameStates shownState
        {
            get
            {
                GameStates shown = currentGameState == GameStates.settings ? settingsReturnState : currentGameState;
                return shown == GameStates.pause ? pausedState : shown;
            }
        }

        private void UpdateMusic()
        {
            switch (shownState)
            {
                case GameStates.mainmenu:
                    currGame.audio?.PlayMusic("music_menu");
                    break;
                case GameStates.overworld:
                    currGame.audio?.PlayMusic("music_overworld");
                    break;
                case GameStates.play:
                    if (currMission != null)
                        currGame.audio?.PlayMissionMusic(currMission);
                    break;
                default:
                    // Scenes keep whatever was playing
                    break;
            }
        }

        // Draws the modules (call with no SpriteBatch open)
        public void Draw(SpriteBatch spriteBatch)
        {
            // Menus leave what they are covering on screen
            GameStates shown = shownState;
            if (shown == GameStates.play && currMission != null)
                moduleManager.Draw(spriteBatch);
            else if (shown == GameStates.overworld)
                overworld.Draw(spriteBatch);
            else if (shown == GameStates.scene)
                sceneRunner.Draw(spriteBatch);
        }

        // Drawn last, over everything (call with no SpriteBatch open)
        public void DrawOverlay(SpriteBatch spriteBatch)
        {
            if (currMission != null && currMission.status != MissionStatus.running && currentGameState == GameStates.play)
                resultScreen.Draw(spriteBatch, currMission);


            //Deprecated: the pause stub's two lines of text, replaced by PauseMenu (T-11.6)
            if (currentGameState == GameStates.mainmenu)
                mainMenu.Draw(spriteBatch);
            else if (currentGameState == GameStates.pause)
                pauseMenu.Draw(spriteBatch);
            else if (currentGameState == GameStates.settings)
                settingsScreen.Draw(spriteBatch);
        }

        //Deprecated: replaced by InputManager.Update (T-1.5)
        //        //Get all relevant keyboard IsKeyDown states
        //        public void SetKeyStates()
        //        {
        //            List<bool> newKeyStates = new List<bool>();
        //            lastKeyStates = currKeyStates;
        //            KeyboardState ks = Keyboard.GetState();

        //            //Get mouse positional and click information
        //            lastMouseState = currMouseState;
        //            currMouseState = Mouse.GetState();

        //            //GOLDEN FORMULA FOR SCALING MOUSE POSITION, NEVER LOSE THIS!!!
        //            Vector2 scaledMousePosition = new Vector2(((currMouseState.X) / currGame.currCamera.Zoom) + ((currGame.currCamera.Pos.X) - (currGame.currCamera._viewportWidth / 2) / currGame.currCamera.Zoom),
        //                                              ((currMouseState.Y) / currGame.currCamera.Zoom) + ((currGame.currCamera.Pos.Y) - (currGame.currCamera._viewportHeight / 2) / currGame.currCamera.Zoom));

        //            for (int i = 0; i < currGame.currUserInfo.keyBinds.Count + Enum.GetNames(typeof(WeirdKeys)).Length; i++)
        //            {
        //                newKeyStates.Add(false);
        //            }

        //            for (int i = 0; i < currGame.currUserInfo.keyBinds.Count; i++)
        //            {
        //                if (currGame.currUserInfo.keyBinds[i] >= (int)WeirdKeys.leftclick)
        //                {
        //                    switch (currGame.currUserInfo.keyBinds[i])
        //                    {
        //                        case (int)WeirdKeys.leftclick:
        //                            newKeyStates[i] = currMouseState.LeftButton == ButtonState.Pressed;
        //                            break;
        //                        case (int)WeirdKeys.rightclick:
        //                            newKeyStates[i] = currMouseState.RightButton == ButtonState.Pressed;
        //                            break;
        //                        case (int)WeirdKeys.scroll_up:
        //                            newKeyStates[i] = currMouseState.ScrollWheelValue > lastMouseState.ScrollWheelValue;
        //                            break;
        //                        case (int)WeirdKeys.scroll_down:
        //                            newKeyStates[i] = currMouseState.ScrollWheelValue < lastMouseState.ScrollWheelValue;
        //                            break;
        //                        default:
        //                            break;
        //                    }
        //                }
        //                else
        //                {
        //                    newKeyStates[i] = ks.IsKeyDown((Keys)currGame.currUserInfo.keyBinds[i]);
        //                }
        //            }
        //            currKeyStates = newKeyStates;
        //        }
    }
}
