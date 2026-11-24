using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Sprint2.Programming
{
    public sealed class ProgramTabClick : MonoBehaviour, IPointerClickHandler
    {
        internal Action DoubleClicked;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && eventData.clickCount == 2)
                DoubleClicked?.Invoke();
        }
    }
}
