using System.Collections.Generic;
using System.Xml;
using UBlockly;

namespace Sprint2.Programming
{
    [MutatorClass(MutatorId = "program_options;program_wait")]
    public sealed class ProgramOptionsMutator : Mutator
    {
        private MemorySafeMutatorObserver observer;
        private readonly List<string> options = new();
        public override bool NeedEditor => false;

        protected override void OnAttached()
        {
            observer = new MemorySafeMutatorObserver(this);
            mBlock.GetField(MutatorId == "program_wait" ? "MODE" : "ADD").AddObserver(observer);
        }

        protected override void MutateInternal()
        {
            if (MutatorId == "program_wait")
            {
                bool condition = mBlock.GetFieldValue("MODE") == "CONDITION";
                string remove = condition ? "SECONDS_VALUE" : "PREDICATE";
                var old = mBlock.GetInput(remove);
                if (old != null) mBlock.RemoveInput(old);
                Add(condition ? "PREDICATE" : "SECONDS_VALUE");
                return;
            }

            string name = mBlock.GetFieldValue("ADD");
            if (name == "NONE") return;
            Add(name);
            mBlock.SetFieldValue("ADD", "NONE");
        }

        private void Add(string name)
        {
            if (name == "RANGE") return;
            string targetKind = name == "TARGET_POSITION" ? "Position" : "Entity";
            if (name is "TARGET_OBJECT" or "TARGET_POSITION") name = "TARGET";
            if (mBlock.GetInput(name) != null) return;
            string[] checks = name switch
            {
                "TARGET" => new[] { "Entity", "Position" },
                "KIND" => new[] { "ObjectKind" },
                "PREDICATE" => new[] { "Bool" },
                _ => new[] { "Int" }
            };
            var input = InputFactory.Create(Define.EConnection.InputValue, name, Define.EAlign.Left, new List<string>(checks));
            input.AppendField(new FieldLabel(null, name switch
            {
                "DISTANCE" => "остановиться за", "AMOUNT" => "количество",
                "TARGET" => "цель", "KIND" => "тип", "PREDICATE" => "условие", _ => "секунд"
            }));
            if (name == "TARGET")
            {
                var kind = new FieldDropdown("TARGET_KIND");
                kind.SetOptions(new[,] { { "объект", "Entity" }, { "позиция", "Position" } });
                kind.SetValue(targetKind);
                input.AppendField(kind);
            }
            mBlock.AppendInput(input);
            if (!options.Contains(name)) options.Add(name);
        }

        public override XmlElement ToXml()
        {
            var xml = XmlUtil.CreateDom("mutation");
            xml.SetAttribute("inputs", string.Join(",", options.FindAll(name => mBlock.GetInput(name) != null)));
            return xml;
        }

        public override void FromXml(XmlElement xml)
        {
            foreach (string name in xml.GetAttribute("inputs").Split(','))
                if (name.Length != 0) Add(name);
            if (MutatorId == "program_wait" && mBlock.GetInput("PREDICATE") != null)
            {
                var seconds = mBlock.GetInput("SECONDS_VALUE");
                if (seconds != null) mBlock.RemoveInput(seconds);
            }
        }
    }
}
