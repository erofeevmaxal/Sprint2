using Sprint2.Match;
using UnityEngine;

namespace Sprint2.Presentation.Audio
{
    public sealed partial class MatchSounds
    {
        [Header("Match score")]
        public AudioSource Music;
        public AudioClip BattleLoop, CodingLoop;
        public AudioClip Codingtime, Countdown, Fight;

        private int lastCount = -2;

        internal void Score(bool playing, CodingPhase phase)
        {
            var clip = playing ? phase.Active ? CodingLoop : BattleLoop : null;
            if (Music.clip != clip)
            {
                Music.Stop();
                Music.clip = clip;
                lastCount = -2;
                Music.volume = 0;
                if (clip) Music.Play();
            }
            if (!playing) return;

            bool cue = phase.Active && (phase.Count >= 0 || phase.Age < Codingtime.length);
            float gain = cue ? 0.075f : phase.Active ? 0.24f : 0.19f;
            Music.volume = Mathf.MoveTowards(Music.volume, gain * SoundLevels.Music.Gain, Time.unscaledDeltaTime);

            if (!phase.Active || phase.Count == lastCount) return;

            lastCount = phase.Count;
            var signal = lastCount < 0 ? Codingtime : lastCount == 0 ? Fight : Countdown;
            source.PlayOneShot(signal, 0.92f);
        }
    }
}
