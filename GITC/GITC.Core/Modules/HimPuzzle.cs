using System;
using System.Collections.Generic;

namespace GITC.Core
{
    // The "simon says" puzzle behind the HIM: plays a random sequence of dial quadrants, then checks the player's answer.
    // Logic only: HIMModule feeds it time and button presses and draws litQuadrant.
    // One wrong button or running out of time fails it; the whole sequence in order solves it.
    internal class HimPuzzle
    {
        public HimConfig config { get; set; }
        public List<HimQuadrants> sequence { get; set; }
        public HimPhases phase { get; set; }
        // How many buttons of the sequence the player has entered correctly
        public int inputIndex { get; set; }
        // Seconds left to answer; only runs during the input phase (a replay does not give time back)
        public float timeRemaining { get; set; }
        // The quadrant lit right now (playback step, or an echo of the player's own press); null = none
        public HimQuadrants? litQuadrant { get; set; }
        public int replaysUsed { get; set; }
        // Why it failed: "wrong" or "timeout"
        public string failReason { get; set; }
        // Called when a quadrant lights up, in playback and on a press (audio tones hook in here)
        public Action<HimQuadrants> onTone { get; set; }

        // Pause before the first step, so the player has a moment to look at the dial
        public const float LEADINSECONDS = 0.6f;
        // Part of each step the quadrant is dark, so two of the same in a row read as two
        public const float GAPFRACTION = 0.25f;
        // How long the player's own press stays lit
        public const float PRESSLITSECONDS = 0.2f;

        // Seconds into the playback (negative during the lead-in) and the step it is on
        private float playbackSeconds { get; set; }
        private int playbackStep { get; set; }
        private float pressLitSeconds { get; set; }

        public HimPuzzle(HimConfig config)
        {
            this.config = config ?? new HimConfig();
            sequence = new List<HimQuadrants>();
            failReason = "";
            Random random = this.config.seed == 0 ? new Random() : new Random(this.config.seed);
            int quadrants = Enum.GetValues(typeof(HimQuadrants)).Length;
            for (int i = 0; i < Math.Max(1, this.config.sequenceLength); i++)
                sequence.Add((HimQuadrants)random.Next(quadrants));
            timeRemaining = Math.Max(1f, this.config.inputTimeoutSeconds);
            StartPlayback();
        }

        public bool isFinished
        {
            get { return phase == HimPhases.success || phase == HimPhases.failed; }
        }

        private float stepSeconds
        {
            get { return Math.Max(0.1f, config.stepMilliseconds / 1000f); }
        }

        private void StartPlayback()
        {
            phase = HimPhases.playback;
            inputIndex = 0;
            playbackSeconds = -LEADINSECONDS;
            playbackStep = -1;
            litQuadrant = null;
            pressLitSeconds = 0f;
        }

        // Shows the sequence again from the start; what was entered so far is cleared
        public bool Replay()
        {
            if (!config.allowReplay || phase != HimPhases.input)
                return false;
            replaysUsed++;
            StartPlayback();
            return true;
        }

        public void Update(float deltaSeconds)
        {
            switch (phase)
            {
                case HimPhases.playback:
                    UpdatePlayback(deltaSeconds);
                    break;
                case HimPhases.input:
                    if (pressLitSeconds > 0f)
                    {
                        pressLitSeconds -= deltaSeconds;
                        if (pressLitSeconds <= 0f)
                            litQuadrant = null;
                    }
                    timeRemaining = Math.Max(0f, timeRemaining - deltaSeconds);
                    if (timeRemaining <= 0f)
                        Fail("timeout");
                    break;
                default:
                    break;
            }
        }

        private void UpdatePlayback(float deltaSeconds)
        {
            playbackSeconds += deltaSeconds;
            if (playbackSeconds < 0f)
                return;

            int step = (int)(playbackSeconds / stepSeconds);
            // A long frame can pass several steps: every one still sounds
            while (playbackStep < step && playbackStep < sequence.Count - 1)
            {
                playbackStep++;
                onTone?.Invoke(sequence[playbackStep]);
            }
            if (step >= sequence.Count)
            {
                litQuadrant = null;
                phase = HimPhases.input;
                return;
            }
            bool inGap = playbackSeconds - step * stepSeconds > stepSeconds * (1f - GAPFRACTION);
            litQuadrant = inGap ? null : sequence[step];
        }

        // The player's button. Presses during playback are ignored, so mashing can't fail the puzzle early.
        public void Press(HimQuadrants quadrant)
        {
            if (phase != HimPhases.input)
                return;
            litQuadrant = quadrant;
            pressLitSeconds = PRESSLITSECONDS;
            onTone?.Invoke(quadrant);

            if (sequence[inputIndex] != quadrant)
            {
                Fail("wrong");
                return;
            }
            inputIndex++;
            if (inputIndex >= sequence.Count)
                phase = HimPhases.success;
        }

        private void Fail(string reason)
        {
            failReason = reason;
            phase = HimPhases.failed;
        }
    }
}
