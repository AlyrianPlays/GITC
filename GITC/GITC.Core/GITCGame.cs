using GITC.Core.Localization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using static System.Net.Mime.MediaTypeNames;

namespace GITC.Core
{
    /// <summary>
    /// The main class for the game, responsible for managing game components, settings, 
    /// and platform-specific configurations.
    /// </summary>
    public class GITCGame : Game
    {
        // Resources for drawing.
        private GraphicsDeviceManager graphicsDeviceManager;
        private SpriteBatch _spriteBatch;
        internal Camera currCamera { get; set; }
        internal UserInfo currUserInfo { get; set; }
        internal GameState currGameState { get; set; }
        internal ContentRegistry _content { get; set; }
        internal AudioManager audio { get; set; }
        internal PostProcess postProcess { get; set; }
        private SpriteFont _gameFont { get; set; }
        private RenderTarget2D _renderTarget { get; set; }
        private Rectangle _viewRect { get; set; }
        //Deprecated: F12 switches the outlines on, or GITC_HUDDEBUG=1 as before (DebugOverlay, T-17.3)
        //private readonly bool SHOWHUDDEBUG = Environment.GetEnvironmentVariable("GITC_HUDDEBUG") == "1"; //TESTING, REMOVE AFTER
        //Deprecated: replaced by ContentRegistry (T-1.6)
        //private Dictionary<string, Texture2D> _backgroundGameTextures {  get; set; }
        // Registry keys of the HUD layers, drawn in this order
        private string[] _backgroundKeys = { "hud", "hud_screen_overlay" };
        /// <summary>
        /// Indicates if the game is running on a mobile platform.
        /// </summary>
        public readonly static bool IsMobile = OperatingSystem.IsAndroid() || OperatingSystem.IsIOS();

        /// <summary>
        /// Indicates if the game is running on a desktop platform.
        /// </summary>
        public readonly static bool IsDesktop = OperatingSystem.IsMacOS() || OperatingSystem.IsLinux() || OperatingSystem.IsWindows();

        /// <summary>
        /// Initializes a new instance of the game. Configures platform-specific settings, 
        /// initializes services like settings and leaderboard managers, and sets up the 
        /// screen manager for screen transitions.
        /// </summary>
        public GITCGame()
        {
            graphicsDeviceManager = new GraphicsDeviceManager(this) 
            {
                // Set the window size to the current display size
                PreferredBackBufferWidth = Camera.AutoResolution().Item1,
                PreferredBackBufferHeight = Camera.AutoResolution().Item2,
            };

            // Share GraphicsDeviceManager as a service.
            Services.AddService(typeof(GraphicsDeviceManager), graphicsDeviceManager);

            Content.RootDirectory = "Content";

            // The OS pointer is hidden; DrawCursor draws the in-game cursor in logical coordinates (T-3.5)
            IsMouseVisible = false;

            // Configure screen orientations.
            graphicsDeviceManager.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;
        }

        /// <summary>
        /// Initializes the game, including setting up localization and adding the 
        /// initial screens to the ScreenManager.
        /// </summary>
        protected override void Initialize()
        {
            DevTools.StartLog();
            base.Initialize();

            // Load supported languages and set the default language.
            List<CultureInfo> cultures = LocalizationManager.GetSupportedCultures();
            var languages = new List<CultureInfo>();
            for (int i = 0; i < cultures.Count; i++)
            {
                languages.Add(cultures[i]);
            }

            // Only until the save has been read: GameState then switches to the saved or system language
            var selectedLanguage = LocalizationManager.DEFAULT_CULTURE_CODE;
            LocalizationManager.SetCulture(selectedLanguage);
            currCamera = new Camera(GraphicsDevice.Viewport,
                Camera.AutoResolution().Item1,
                Camera.AutoResolution().Item2,
                1.0f);
            currUserInfo = new UserInfo();
            audio = new AudioManager(this);
            ContentCheck.Run(this);
            currGameState = new GameState(this);
            ApplyGraphicsSettings();
            ApplyCursorSetting();

            //TESTING, REMOVE AFTER: only when asked for, they take a few seconds and expect the content to be in order
            if (DevTools.wantsChecks)
            {
                DevChecks.Run(this);
                postProcess.ClearBursts();
            }
        }

        /// <summary>
        /// Loads game content, such as textures and particle systems.
        /// </summary>
        protected override void LoadContent()
        {
            _content = new ContentRegistry(Content, GraphicsDevice);
            _content.LoadAll();
            DevTools.AddTestSprites(_content, GraphicsDevice);
            postProcess = new PostProcess(this);
            postProcess.Load(Content);
            _gameFont = _content.GetFont(ContentRegistry.DEFAULTFONT);
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            //Created once and reused every frame (was allocated per frame in Draw)
            _renderTarget = new RenderTarget2D(GraphicsDevice, 1920, 1080);
            //Deprecated: replaced by the ContentRegistry manifests (T-1.6)
            //_backgroundGameTextures = new Dictionary<string, Texture2D>()
            //{
            //    { "background", Content.Load<Texture2D>("HUD") },
            //    { "screen_overlay", Content.Load<Texture2D>("HUD_ScreenOverlay") }
            //};
            //TESTING: set env var GITC_WINDOWED=1 to run windowed (screenshots, letterbox checks); settings screen replaces this in T-11.6
            //Deprecated: ApplyGraphicsSettings does this from the saved settings (T-11.6)
            //graphicsDeviceManager.IsFullScreen = Environment.GetEnvironmentVariable("GITC_WINDOWED") != "1";
            //graphicsDeviceManager.ApplyChanges();
            base.LoadContent();
        }

        /// <summary>
        /// Applies the fullscreen, resolution and vertical sync settings. Called at startup and by the settings screen.
        /// </summary>
        internal void ApplyGraphicsSettings()
        {
            graphicsDeviceManager.PreferredBackBufferWidth = currUserInfo.iSettings[(int)ISettings.resolution_x];
            graphicsDeviceManager.PreferredBackBufferHeight = currUserInfo.iSettings[(int)ISettings.resolution_y];
            graphicsDeviceManager.SynchronizeWithVerticalRetrace = currUserInfo.bSettings[(int)BSettings.v_sync];
            //TESTING: set env var GITC_WINDOWED=1 to run windowed whatever the setting says (screenshots, letterbox checks)
            graphicsDeviceManager.IsFullScreen = currUserInfo.bSettings[(int)BSettings.fullscreen] && Environment.GetEnvironmentVariable("GITC_WINDOWED") != "1";
            graphicsDeviceManager.ApplyChanges();
        }

        /// <summary>
        /// Switches between the operating system's pointer and the in-game one (DrawCursor).
        /// </summary>
        internal void ApplyCursorSetting()
        {
            IsMouseVisible = currUserInfo.bSettings[(int)BSettings.system_cursor];
        }

        /// <summary>
        /// Destination rectangle on the back buffer for the 1920x1080 target: uniform scale, centered.
        /// </summary>
        private Rectangle GetLetterboxRect()
        {
            int bbWidth = GraphicsDevice.PresentationParameters.BackBufferWidth;
            int bbHeight = GraphicsDevice.PresentationParameters.BackBufferHeight;
            float scale = Math.Min(bbWidth / Globals.ScreenWidthLogical, bbHeight / Globals.ScreenHeightLogical);
            int width = (int)(Globals.ScreenWidthLogical * scale);
            int height = (int)(Globals.ScreenHeightLogical * scale);
            return new Rectangle((bbWidth - width) / 2, (bbHeight - height) / 2, width, height);
        }

        /// <summary>
        /// Converts a window/back-buffer point (e.g. the mouse) to 1920x1080 logical coordinates,
        /// using the same letterbox math as Draw and the same curvature as the CRT shader.
        /// </summary>
        internal Point ScreenToLogical(Point screenPoint)
        {
            Rectangle view = GetLetterboxRect();
            Vector2 logical = new Vector2((screenPoint.X - view.X) * Globals.ScreenWidthLogical / view.Width,
                                          (screenPoint.Y - view.Y) * Globals.ScreenHeightLogical / view.Height);
            logical = postProcess.Bend(logical);
            return new Point((int)logical.X, (int)logical.Y);
        }

        /// <summary>
        /// The reverse of ScreenToLogical, without the curvature (used by scripted clicks, see DevTools).
        /// </summary>
        internal Point LogicalToScreen(Point logicalPoint)
        {
            Rectangle view = GetLetterboxRect();
            return new Point((int)Math.Ceiling(view.X + logicalPoint.X * view.Width / Globals.ScreenWidthLogical),
                             (int)Math.Ceiling(view.Y + logicalPoint.Y * view.Height / Globals.ScreenHeightLogical));
        }

        // Arrow cursor, one char per art pixel: O outline, X fill, . transparent. The tip (0,0) is the hotspot.
        private static readonly string[] cursorArt =
        {
            "O...........",
            "OO..........",
            "OXO.........",
            "OXXO........",
            "OXXXO.......",
            "OXXXXO......",
            "OXXXXXO.....",
            "OXXXXXXO....",
            "OXXXXXXXO...",
            "OXXXXXXXXO..",
            "OXXXXXXXXXO.",
            "OXXXXXXOOOOO",
            "OXXOXXO.....",
            "OXO.OXXO....",
            "OO..OXXO....",
            "O....OXXO...",
            ".....OOOO..."
        };
        private const int CURSORSCALE = 2;

        /// <summary>
        /// Draws the in-game cursor at the mouse position, filled with the theme colour. It goes on after the CRT shader,
        /// straight onto the final picture, so it always sits exactly where the mouse is.
        /// Hidden while the window is inactive or the mouse is outside the letterboxed picture.
        /// To use art instead, add Content/Cursor.png, a texture manifest key "cursor", and draw it here at the same point.
        /// </summary>
        private void DrawCursor(Rectangle view)
        {
            if ((!IsActive && !DevTools.isScripted) || IsMouseVisible)
                return;
            Rectangle window = GetLetterboxRect();
            Point screenMouse = currGameState.input.currMouseState.Position;
            if (!window.Contains(screenMouse))
                return;
            // Logical position before the curvature, drawn at the picture's scale
            Vector2 mouse = new Vector2((screenMouse.X - window.X) * Globals.ScreenWidthLogical / window.Width, (screenMouse.Y - window.Y) * Globals.ScreenHeightLogical / window.Height);
            float scale = view.Width / Globals.ScreenWidthLogical;
            Matrix toView = Matrix.CreateTranslation(mouse.X, mouse.Y, 0f) * Matrix.CreateScale(scale, scale, 1f) * Matrix.CreateTranslation(view.X, view.Y, 0f);

            // White theme (neutral) would vanish into the white outline, so it gets a black fill
            Color theme = currGameState.currentTheme.color;
            Color fill = theme == Color.White ? Color.Black : theme;

            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, toView);
            for (int y = 0; y < cursorArt.Length; y++)
            {
                for (int x = 0; x < cursorArt[y].Length; x++)
                {
                    char c = cursorArt[y][x];
                    if (c == '.')
                        continue;
                    _spriteBatch.Draw(_content.pixel,
                                      new Rectangle(x * CURSORSCALE, y * CURSORSCALE, CURSORSCALE, CURSORSCALE),
                                      c == 'O' ? Color.White : fill);
                }
            }
            _spriteBatch.End();
        }

        /// <summary>
        /// Draws a 1-px rectangle outline using the shared pixel texture.
        /// </summary>
        private void DrawOutline(Rectangle r, Color color)
        {
            _spriteBatch.Draw(_content.pixel, new Rectangle(r.X, r.Y, r.Width, 1), color);
            _spriteBatch.Draw(_content.pixel, new Rectangle(r.X, r.Bottom - 1, r.Width, 1), color);
            _spriteBatch.Draw(_content.pixel, new Rectangle(r.X, r.Y, 1, r.Height), color);
            _spriteBatch.Draw(_content.pixel, new Rectangle(r.Right - 1, r.Y, 1, r.Height), color);
        }

        /// <summary>
        /// Releases the render target and shared pixel texture created in LoadContent.
        /// </summary>
        protected override void UnloadContent()
        {
            _renderTarget?.Dispose();
            _content?.Dispose();
            base.UnloadContent();
        }

        /// <summary>
        /// Updates the game's logic, called once per frame.
        /// </summary>
        /// <param name="gameTime">
        /// Provides a snapshot of timing values used for game updates.
        /// </param>
        protected override void Update(GameTime gameTime)
        {
            // Exit the game if the Back button (GamePad) is pressed. Escape now opens the pause stub (GameState).
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
                Exit();

            // TODO: Add your update logic here
            currGameState.Update(gameTime);
            audio.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            postProcess.Update((float)gameTime.ElapsedGameTime.TotalSeconds);

            //TESTING, REMOVE AFTER: verify window-to-logical mouse mapping
            if (currGameState.currMouseState.LeftButton == ButtonState.Pressed && currGameState.lastMouseState.LeftButton == ButtonState.Released)
                System.Diagnostics.Debug.WriteLine("Click logical: " + ScreenToLogical(currGameState.currMouseState.Position));

            base.Update(gameTime);
        }

        /// <summary>
        /// Draws the game's graphics, called once per frame.
        /// </summary>
        /// <param name="gameTime">
        /// Provides a snapshot of timing values used for rendering.
        /// </param>
        protected override void Draw(GameTime gameTime)
        {
            //Deprecated: console metrics moved into TIMModule.Draw (T-5.1)
        //    //Text variables
        //    Vector2 fontSize = _gameFont.MeasureString("H");
        //    int textWidth = (int)fontSize.X;
        //    int textHeight = (int)fontSize.Y;
        //    while (textHeight % textWidth != 0)
        //    {
        //        textHeight++;
        //    }
            //Reuse the RenderTarget2D (1920x1080) created in LoadContent
            RenderTarget2D renderTarget = _renderTarget;

            //Deprecated: stretched the target separately in X and Y to the display (distorted non-16:9 windows)
            //float scaleFactorX = (float)Globals.DisplayWidth / (float)renderTarget.Width;
            //float scaleFactorY = (float)Globals.DisplayHeight / (float)renderTarget.Height;
            //Matrix scaleMatrix = Matrix.CreateScale(scaleFactorX, scaleFactorY, 1);

            //Draw the whole scene (HUD, console) into the 1920x1080 logical target
            GraphicsDevice.SetRenderTarget(renderTarget);
            GraphicsDevice.Clear(Color.Black);

            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);

            // Draw background elements
            //The module border overlay takes the company colour (white x colour at its own alpha 120/255, see docs/THEMING.md)
            foreach (String s in _backgroundKeys)
            _spriteBatch.Draw(_content.GetTexture(s),
                                new Vector2(0, 0),
                                null,
                                s == "hud_screen_overlay" ? currGameState.currentTheme.color : Color.White,
                                0,
                                Vector2.Zero,
                                1,
                                SpriteEffects.None,
                                0);

            // Modules draw in their own scissored batches, so close this batch around them
            _spriteBatch.End();
            currGameState.Draw(_spriteBatch);
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);

            //Deprecated: console drawing moved into TIMModule.Draw (T-5.1)
        //    // Draw the accumulating string buffer
        //    _spriteBatch.DrawString(_gameFont, currGameState.userText.ToString().Replace(Environment.NewLine, "").Substring(Math.Max(0, currGameState.userText.ToString().Replace(Environment.NewLine, "").Length - (GameState.CONSOLEWRITELINE_SIZE))), new Vector2((float)GameState.CONSOLEMINWIDTH, (float)GameState.CONSOLEMAXHEIGHT), Color.White);
        //    for (int i = 0; i < GameState.CONSOLEHISTORY_SIZE; i++)
        //    {
        //        if (currGameState.consoleHistory[i] != null)
        //            _spriteBatch.DrawString(_gameFont, currGameState.consoleHistory[i].ToString(), new Vector2((float)GameState.CONSOLEMINWIDTH, (float)GameState.CONSOLEMAXHEIGHT - (textHeight*(i+1))), Color.White);
        //    }

        //    // Cursor
        //    Texture2D cursTexture = _content.pixel;
        //    Rectangle cursRect = new Rectangle(new Point((currGameState.userText.ToString().Replace(Environment.NewLine, "").Substring(Math.Max(0, currGameState.userText.ToString().Replace(Environment.NewLine, "").Length - (GameState.CONSOLEWRITELINE_SIZE))).Length * textWidth) + GameState.CONSOLEMINWIDTH,
        //                                                 (textHeight / 4) * 3 + GameState.CONSOLEMAXHEIGHT),
        //                                                 //OLD METHOD: Chases newlines, typical console buffer
        //                                                 //((currGameState.userText.ToString().Replace(Environment.NewLine, "").Length % GameState.CONSOLEWRITELINE_SIZE)*textWidth) + GameState.CONSOLEMINWIDTH,
        //                                                 //((currGameState.userText.ToString().Replace(Environment.NewLine, "").Length / GameState.CONSOLEWRITELINE_SIZE)*textHeight)+(textHeight/4)*3+ GameState.CONSOLEMAXHEIGHT),
        //                                       new Point(textWidth,
        //                                                 textHeight / 4));
        //    _spriteBatch.Draw(cursTexture,cursRect,Color.White);
            //TESTING, REMOVE AFTER: outline the HudLayout regions to check them against HUD.png
            if (currGameState.debugOverlay.showsOutlines)
            {
                Rectangle[] debugRects = { HudLayout.TIM, HudLayout.FAV, HudLayout.LVM, HudLayout.VM, HudLayout.TimePill, HudLayout.OPPill, HudLayout.HIMDial };
                Color[] debugColors = { Color.Lime, Color.Yellow, Color.Cyan, Color.Magenta, Color.Red, Color.White, Color.Orange };
                for (int i = 0; i < debugRects.Length; i++)
                    DrawOutline(debugRects[i], debugColors[i]);
            }

            _spriteBatch.End();

            currGameState.DrawOverlay(_spriteBatch);
            currGameState.debugOverlay.Draw(_spriteBatch, gameTime);

            //Reset RenderTarget and draw the target to the back buffer, uniformly scaled and letterboxed
            GraphicsDevice.SetRenderTarget(null);
            GraphicsDevice.Clear(Color.Black);

            _viewRect = GetLetterboxRect();
            //Deprecated: plain copy to the back buffer, PostProcess does it now and adds the CRT look (T-14.1)
            //_spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            //_spriteBatch.Draw(renderTarget, _viewRect, Color.White);
            //_spriteBatch.End();
            DrawFinal(renderTarget, _viewRect);
            DevTools.SaveShot(GraphicsDevice, view => DrawFinal(renderTarget, view));

            base.Draw(gameTime);
        }

        /// <summary>
        /// Last step of a frame: the finished picture through the CRT shader, then the cursor on top of everything.
        /// </summary>
        private void DrawFinal(RenderTarget2D picture, Rectangle view)
        {
            postProcess.Draw(_spriteBatch, picture, view);
            DrawCursor(view);
        }
    }
}