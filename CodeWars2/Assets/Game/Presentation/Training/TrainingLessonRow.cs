using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sprint2.Training
{
    public sealed class TrainingLessonRow : MonoBehaviour, ISelectHandler
    {
        public Button Button;
        public Text Title, Status;
        internal CourseStep Step { get; private set; }
        private Action<RectTransform> reveal;
        private Color normal;

        internal void Bind(CourseStep step, Action<CourseStep> choose, Action<RectTransform> show)
        {
            Step = step;
            reveal = show;
            normal = Button.image.color;
            Title.text = step.Title;
            Button.onClick.AddListener(() => choose(Step));
        }

        internal void Display(bool current, bool completed)
        {
            Button.image.color = current ? new Color32(40, 78, 91, 255) : normal;
            Title.fontStyle = current ? FontStyle.Bold : FontStyle.Normal;
            Status.text = current ? "Сейчас" : completed ? "Готово" : "";
        }

        public void OnSelect(BaseEventData data) => reveal?.Invoke((RectTransform)transform);
    }
}
