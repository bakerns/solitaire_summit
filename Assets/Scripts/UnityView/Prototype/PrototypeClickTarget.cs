using System;
using UnityEngine;

namespace SolitaireSummit.UnityView.Prototype
{
    public sealed class PrototypeClickTarget : MonoBehaviour
    {
        private Action _onClick;

        public void Initialize(Action onClick)
        {
            _onClick = onClick;
        }

        public void InvokeClick()
        {
            _onClick?.Invoke();
        }
    }
}
