using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Sprint2.Programming
{
    public sealed class ProgramTabClick : MonoBehaviour, IPointerClickHandler
    {
        internal Action DoubleClicked;
        internal Action<PointerEventData> RightClicked;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right)
                RightClicked?.Invoke(eventData);
            else if (eventData.button == PointerEventData.InputButton.Left && eventData.clickCount == 2)
                DoubleClicked?.Invoke();
        }
    }
}
