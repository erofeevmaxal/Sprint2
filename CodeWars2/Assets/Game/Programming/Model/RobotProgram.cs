using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Sprint2.Programming.Model
{
    public sealed class RobotProgram
    {
        internal UnityEngine.Hash128 Version { get; set; }
        public IReadOnlyDictionary<string, ProgramState> States { get; }
        public ProgramState InitialState { get; }
        public ProgramState DefaultState { get; }

        public RobotProgram(Dictionary<string, ProgramState> states, string initialState, string defaultState)
        {
            States = new ReadOnlyDictionary<string, ProgramState>(states);
            InitialState = states[initialState];
            DefaultState = states[defaultState];
        }
    }
}
