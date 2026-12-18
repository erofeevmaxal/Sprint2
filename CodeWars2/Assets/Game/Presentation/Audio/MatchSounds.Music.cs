using Sprint2.Match;
using UnityEngine;

namespace Sprint2.Presentation.Audio
{
    public sealed partial class MatchSounds
    {
        [Header("Match score")]
        public AudioSource Music;
        public AudioClip BattleLoop, CodingLoop;
        public AudioClip Codingtime, LetterImpact, Three, Two, One, Fight;

        private int lastCount = -2;
        private int lastLetter = -1;

        internal void Score(bool playing, CodingPhase phase)
        {
            var clip = playing ? phase.Active ? CodingLoop : BattleLoop : null;
            if (Music.clip != clip)
            {
                Music.Stop();
                Music.clip = clip;
                lastLetter = -1;
                lastCount = -2;
                Music.volume = 0;
                if (clip) Music.Play();
            }
            if (!playing) return;

            bool speaking = phase.Active && (phase.Count >= 0 || phase.Age < 2);
            float gain = speaking ? 0.075f : phase.Active ? 0.24f : 0.19f;
            Music.volume = Mathf.MoveTowards(Music.volume, gain, Time.unscaledDeltaTime);
            if (!phase.Active) return;

            if (phase.Count != lastCount)
            {
                lastCount = phase.Count;
                source.PlayOneShot(lastCount switch
                {
                    3 => Three, 2 => Two, 1 => One, 0 => Fight, _ => Codingtime
                }, 0.92f);
                if (lastCount >= 0) source.PlayOneShot(LetterImpact, lastCount == 0 ? 1 : 0.6f);
            }
            int letter = (int)(phase.Age / phase.Window.LetterStep);
            if (letter > lastLetter && letter < 10)
            {
                lastLetter = letter;
                source.PlayOneShot(LetterImpact, letter == 9 ? 0.68f : 0.36f);
            }
        }
    }
}
