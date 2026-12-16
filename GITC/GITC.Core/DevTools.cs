using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace GITC.Core
{
    //TESTING, REMOVE AFTER: drives the game from a script so screens and input can be checked without a person at the keyboard.
    // GITC_SCRIPT holds steps separated by ';', each "<seconds> <action>":
    //   key:Enter          press a key for a moment          hold:D:1.5         hold a key for 1.5 s
    //   type:hel           typed characters                  line:help          typed characters, then Enter
    //   click:960,540      left click (logical coordinates)  move:960,540       move the mouse
    //   shot:name          save the frame as GITC_SHOTDIR/name.png              exit
    //   music              print what the music is doing        burst:glitch        trigger a ScreenEffects burst
    //   blur / focus       pretend the window lost / got back the focus
    // While a script runs, the real keyboard and mouse are ignored.
    internal static class DevTools
    {
        private class ScriptStep
        {
            public double time { get; set; }
            public string action { get; set; }
            public string arg { get; set; }
            public double duration { get; set; }
            public bool done { get; set; }
        }

        // A key or button press lasts this long unless the step says otherwise
        private const double PRESSSECONDS = 0.06;

        private static List<ScriptStep> _steps;
        private static double now { get; set; }
        private static Point mouse { get; set; }
        private static string pendingShot { get; set; }
        private static bool isBlurred { get; set; }

        private static List<ScriptStep> steps
        {
            get
            {
                if (_steps == null)
                    _steps = Parse(Environment.GetEnvironmentVariable("GITC_SCRIPT"));
                return _steps;
            }
        }

        public static bool isScripted { get { return steps.Count > 0; } }

        public static bool wantsChecks { get { return Environment.GetEnvironmentVariable("GITC_DEVCHECKS") == "1"; } }

        // GITC_DEVCHECKS=1 runs the self-checks and prints the debug output in the terminal; GITC_LOG=1 only prints it
        public static void StartLog()
        {
            if (wantsChecks || Environment.GetEnvironmentVariable("GITC_LOG") == "1")
                System.Diagnostics.Trace.Listeners.Add(new System.Diagnostics.ConsoleTraceListener());
        }

        // Scripted runs go on in the background, whatever the person at the computer is doing
        public static bool IsWindowActive(GITCGame currGame)
        {
            return isScripted ? !isBlurred : currGame.IsActive;
        }

        private static List<ScriptStep> Parse(string script)
        {
            List<ScriptStep> parsed = new List<ScriptStep>();
            foreach (string part in (script ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] words = part.Trim().Split(' ', 2);
                if (words.Length < 2 || !double.TryParse(words[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double time))
                    continue;
                string[] action = words[1].Split(':', 2);
                ScriptStep step = new ScriptStep() { time = time, action = action[0], arg = action.Length > 1 ? action[1] : "", duration = PRESSSECONDS };
                if (step.action == "hold")
                {
                    string[] hold = step.arg.Split(':');
                    step.action = "key";
                    step.arg = hold[0];
                    step.duration = double.Parse(hold[1], CultureInfo.InvariantCulture);
                }
                parsed.Add(step);
            }
            return parsed;
        }

        // Call once per frame, before the input is read
        public static void Update(GITCGame currGame, GameTime gameTime, InputManager input)
        {
            if (!isScripted)
                return;
            now += gameTime.ElapsedGameTime.TotalSeconds;
            foreach (ScriptStep step in steps)
            {
                if (step.time > now)
                    continue;
                if (step.action == "click" || step.action == "move")
                {
                    if (!step.done)
                    {
                        string[] xy = step.arg.Split(',');
                        mouse = currGame.LogicalToScreen(new Point(int.Parse(xy[0]), int.Parse(xy[1])));
                    }
                }
                else if (!step.done && (step.action == "type" || step.action == "line"))
                {
                    foreach (char c in step.arg)
                        input.typedChars.Enqueue(new TextInputEventArgs(c, Keys.None));
                    if (step.action == "line")
                        input.typedChars.Enqueue(new TextInputEventArgs('\r', Keys.Enter));
                }
                else if (!step.done && step.action == "shot")
                    pendingShot = step.arg;
                else if (!step.done && (step.action == "blur" || step.action == "focus"))
                    isBlurred = step.action == "blur";
                else if (!step.done && step.action == "burst")
                    currGame.postProcess.Trigger(Enum.Parse<ScreenEffects>(step.arg));
                else if (!step.done && step.action == "music")
                    Console.WriteLine("music at " + step.time.ToString(CultureInfo.InvariantCulture) + ": '" + currGame.audio.playingMusic + "' at " + Microsoft.Xna.Framework.Media.MediaPlayer.PlayPosition.TotalSeconds.ToString("0.0") + " s, volume " + Microsoft.Xna.Framework.Media.MediaPlayer.Volume.ToString("0.00"));
                else if (step.action == "exit")
                    currGame.Exit();
                step.done = true;
            }
        }

        // GITC_DEVSPRITES=1: stand-in sheets for the agent and guards, to see the animation code work before there is art.
        // Each 16x20 frame is a figure with its frame number as a row of dots on its chest.
        public static void AddTestSprites(ContentRegistry content, GraphicsDevice device)
        {
            if (Environment.GetEnvironmentVariable("GITC_DEVSPRITES") != "1")
                return;
            foreach ((string key, Color body) sheet in new[] { ("fav_agent", Color.CornflowerBlue), ("fav_guard", Color.IndianRed) })
            {
                Color[] pixels = new Color[64 * 100];
                for (int frame = 0; frame < 20; frame++)
                    for (int x = 0; x < 16; x++)
                        for (int y = 0; y < 20; y++)
                        {
                            bool lying = frame >= 16, crouched = frame == 12;
                            bool isBody = lying ? y >= 15 : x >= 4 && x < 12 && y >= (crouched ? 10 : 2) && (y < 16 || (x + frame) % 4 < 2);
                            bool isEye = !lying && y == (crouched ? 12 : 5) && x >= 9 && x < 12;
                            bool isDot = !lying && !crouched && y == 10 && x >= 4 && x - 4 < frame % 4 * 2 && x % 2 == 0;
                            pixels[(frame / 4 * 20 + y) * 64 + frame % 4 * 16 + x] = isEye || isDot ? Color.Yellow : isBody ? sheet.body : Color.Transparent;
                        }
                Texture2D texture = new Texture2D(device, 64, 100);
                texture.SetData(pixels);
                content.textures[sheet.key] = texture;
            }
            foreach (Vitals v in Enum.GetValues(typeof(Vitals)))
            {
                Color[] pixels = new Color[16 * 16];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = Math.Abs(i % 16 - 8) + Math.Abs(i / 16 - 8) <= 4 + (int)v ? Color.White : Color.Transparent;
                Texture2D icon = new Texture2D(device, 16, 16);
                icon.SetData(pixels);
                content.textures["icon_" + v] = icon;
            }
        }

        public static KeyboardState GetKeyboard()
        {
            if (!isScripted)
                return Keyboard.GetState();
            List<Keys> down = new List<Keys>();
            foreach (ScriptStep step in steps)
                if (step.action == "key" && now >= step.time && now < step.time + step.duration && Enum.TryParse(step.arg, out Keys key))
                    down.Add(key);
            return new KeyboardState(down.ToArray());
        }

        public static MouseState GetMouse()
        {
            if (!isScripted)
                return Mouse.GetState();
            bool pressed = steps.Exists(s => s.action == "click" && now >= s.time && now < s.time + s.duration);
            return new MouseState(mouse.X, mouse.Y, 0, pressed ? ButtonState.Pressed : ButtonState.Released,
                                  ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);
        }

        // Saves the finished frame if a shot is due (call with no render target set)
        // Draws the frame once more the way it goes to the screen (shader, cursor), at exactly 1920x1080, and saves that
        public static void SaveShot(GraphicsDevice device, Action<Rectangle> drawFinal)
        {
            if (pendingShot == null)
                return;
            using RenderTarget2D target = new RenderTarget2D(device, (int)Globals.ScreenWidthLogical, (int)Globals.ScreenHeightLogical);
            device.SetRenderTarget(target);
            device.Clear(Color.Black);
            drawFinal(target.Bounds);
            device.SetRenderTarget(null);
            string path = Path.Combine(Environment.GetEnvironmentVariable("GITC_SHOTDIR") ?? ".", pendingShot + ".png");
            pendingShot = null;
            using FileStream file = File.Create(path);
            target.SaveAsPng(file, target.Width, target.Height);
        }
    }
}
