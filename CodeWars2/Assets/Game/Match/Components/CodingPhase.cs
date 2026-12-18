using Unity.Entities;
using Unity.Mathematics;

namespace Sprint2.Match
{
    [System.Serializable]
    public struct CodingWindow : IBufferElementData
    {
        public float At;
        public float Seconds;
        public float LetterStep;
        public float TitleHold;
        public float CountStep;
        public float FightSeconds;
    }

    public struct CodingPhase
    {
        public int Next;
        public CodingWindow Window;
        public double Age;
        public double Paused;

        public bool Active => Window.Seconds > 0;
        public float Remaining => math.max(0, Window.Seconds - (float)Age);
        public int Count => Remaining > 0 ? -1 :
            math.max(0, 3 - (int)(((float)Age - Window.Seconds) / Window.CountStep));

        public bool Tick(double elapsed, float dt, DynamicBuffer<CodingWindow> windows)
        {
            if (!Active)
            {
                if (Next >= windows.Length || elapsed < windows[Next].At) return false;
                Window = windows[Next++];
                Age = 0;
            }
            if (Age >= Window.Seconds + 3 * Window.CountStep + Window.FightSeconds)
            {
                Window = default;
                return false;
            }
            Age += dt;
            Paused += dt;
            return true;
        }
    }
}
