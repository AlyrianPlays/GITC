using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // Owns the modules, the focus, and the event queue.
    // Every active module is updated every frame (background modules keep running, which the HIM rule needs);
    // only the focused module gets input. Each module is drawn clipped to its own region.
    internal class ModuleManager
    {
        public GITCGame currGame { get; set; }
        public List<GameModule> modules { get; set; }
        public ModuleTypes focusedModule { get; set; }
        // When true only the HIM receives input and the player can't change the focus (set by HIMModule while its puzzle runs)
        public bool inputLocked { get; set; }
        public Queue<ModuleEvent> events { get; set; }
        //TESTING: the last events and how often each came in a row, for DebugOverlay
        public List<(ModuleEvent moduleEvent, int count)> recentEvents { get; set; } = new List<(ModuleEvent moduleEvent, int count)>();
        private const int RECENTEVENTS = 20;
        // Called for each event after the modules have seen it (Mission subscribes in T-4.1)
        public Action<ModuleEvent> eventHandler { get; set; }

        private static readonly RasterizerState scissorState = new RasterizerState() { ScissorTestEnable = true, CullMode = CullMode.None };

        // def is the mission being built (null gives default module settings)
        public ModuleManager(GITCGame currGame, MissionDef def = null)
        {
            this.currGame = currGame;
            modules = new List<GameModule>();
            events = new Queue<ModuleEvent>();
            inputLocked = false;

            //TESTING, REMOVE AFTER: placeholders until each real module exists
            modules.Add(new TIMModule(currGame));
            //Deprecated: FAV placeholder, replaced by FAVModule (T-8.1)
            //modules.Add(new PlaceholderModule(currGame, ModuleTypes.fav, HudLayout.FAV, Color.Orange));
            ModuleConfig favConfig = def?.modules.Find(m => m.module == "fav");
            modules.Add(new FAVModule(currGame, favConfig?.favLevelFile, def?.WeightFor(ModuleTypes.fav) ?? 1f));
            ModuleConfig lvmConfig = def?.modules.Find(m => m.module == "lvm");
            modules.Add(new LVMModule(currGame, lvmConfig?.maze ?? new MazeConfig(), lvmConfig?.difficulty ?? 1));
            ModuleConfig vmConfig = def?.modules.Find(m => m.module == "vm");
            modules.Add(new VMModule(currGame, vmConfig?.vitals ?? new VitalsConfig()));
            ModuleConfig himConfig = def?.modules.Find(m => m.module == "him");
            modules.Add(new HIMModule(currGame, himConfig?.him ?? new HimConfig()));

            foreach (GameModule m in modules)
            {
                m.manager = this;
                m.isActive = def == null || def.HasModule(m.moduleType);
            }

            SetFocus(ModuleTypes.tim);
        }

        // Used by Mission to add modules that are not part of the default set (e.g. the PM)
        public void AddModule(GameModule module)
        {
            module.manager = this;
            modules.Add(module);
        }

        public GameModule Get(ModuleTypes moduleType)
        {
            return modules.Find(m => m.moduleType == moduleType);
        }

        public void SetFocus(ModuleTypes moduleType)
        {
            GameModule target = Get(moduleType);
            if (target == null || !target.isActive || !target.isFocusable)
                return;
            focusedModule = moduleType;
            foreach (GameModule m in modules)
                m.isFocused = m.moduleType == moduleType;
        }

        // Queue an event; it is delivered to every module during the next Update
        public void Raise(ModuleEvent moduleEvent)
        {
            events.Enqueue(moduleEvent);
        }

        public void Update(GameTime gameTime, InputManager input)
        {
            if (!inputLocked)
            {
                UpdateFocus(input);
                GameModule focused = Get(focusedModule);
                if (focused != null && focused.isActive)
                    focused.HandleInput(input);
            }
            else
                Get(ModuleTypes.him)?.HandleInput(input);

            foreach (GameModule m in modules)
                if (m.isActive)
                    m.Update(gameTime);

            // Events raised while dispatching are delivered in the same pass
            while (events.Count > 0)
            {
                ModuleEvent e = events.Dequeue();
                Remember(e);
                foreach (GameModule m in modules)
                    if (m.isActive)
                        m.OnEvent(e);
                eventHandler?.Invoke(e);
            }
        }

        //TESTING: the FAV sends heart rate nudges many times a second, so repeats are counted instead of listed
        private void Remember(ModuleEvent e)
        {
            int last = recentEvents.Count - 1;
            if (last >= 0 && recentEvents[last].moduleEvent.type == e.type && recentEvents[last].moduleEvent.source == e.source && recentEvents[last].moduleEvent.tag == e.tag)
            {
                recentEvents[last] = (e, recentEvents[last].count + 1);
                return;
            }
            recentEvents.Add((e, 1));
            if (recentEvents.Count > RECENTEVENTS)
                recentEvents.RemoveAt(0);
        }

        // Focus follows a click inside a module, or the focus_* keybinds (F1-F4 by default)
        private void UpdateFocus(InputManager input)
        {
            if (input.Pressed(KeyBinds.focus_tim)) SetFocus(ModuleTypes.tim);
            if (input.Pressed(KeyBinds.focus_fav)) SetFocus(ModuleTypes.fav);
            if (input.Pressed(KeyBinds.focus_lvm)) SetFocus(ModuleTypes.lvm);
            if (input.Pressed(KeyBinds.focus_vm)) SetFocus(ModuleTypes.vm);

            foreach (GameModule m in modules)
                if (m.isActive && m.isFocusable && input.MouseClicked(m.region))
                    SetFocus(m.moduleType);
        }

        // A quadrant whose module is not part of this mission
        private void DrawOffline(SpriteBatch spriteBatch, GameModule module)
        {
            if (!module.isFocusable)
                return;
            SpriteFont font = currGame._content.GetFont(ContentRegistry.MODULEFONT);
            string text = Loc.Get("Module_Offline");
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
            spriteBatch.Draw(currGame._content.pixel, module.region, Color.Black * 0.85f);
            spriteBatch.DrawString(font, text, new Vector2((int)(module.region.Center.X - font.MeasureString(text).X / 2f), module.region.Center.Y), Color.Gray * 0.5f);
            spriteBatch.End();
        }

        // Call with no SpriteBatch open: each module gets its own scissored batch
        public void Draw(SpriteBatch spriteBatch)
        {
            GraphicsDevice device = currGame.GraphicsDevice;
            Rectangle oldScissor = device.ScissorRectangle;
            foreach (GameModule m in modules)
            {
                if (!m.isActive)
                {
                    DrawOffline(spriteBatch, m);
                    continue;
                }
                device.ScissorRectangle = m.region;
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, scissorState);
                m.Draw(spriteBatch);
                spriteBatch.End();
            }
            device.ScissorRectangle = oldScissor;

            // While the HIM has the controls the other modules are dimmed, but still readable: they keep running
            if (inputLocked)
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
                foreach (GameModule m in modules)
                    if (m.isActive && m.isFocusable)
                        spriteBatch.Draw(currGame._content.pixel, m.region, Color.Black * 0.6f);
                spriteBatch.End();
            }

            // Focus highlight, not clipped so it sits on the region edge
            GameModule focused = Get(inputLocked ? ModuleTypes.him : focusedModule);
            if (focused != null && focused.isActive)
            {
                Rectangle r = focused.region;
                Texture2D px = currGame._content.pixel;
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
                spriteBatch.Draw(px, new Rectangle(r.X, r.Y, r.Width, 2), Color.White);
                spriteBatch.Draw(px, new Rectangle(r.X, r.Bottom - 2, r.Width, 2), Color.White);
                spriteBatch.Draw(px, new Rectangle(r.X, r.Y, 2, r.Height), Color.White);
                spriteBatch.Draw(px, new Rectangle(r.Right - 2, r.Y, 2, r.Height), Color.White);
                spriteBatch.End();
            }
        }
    }
}
