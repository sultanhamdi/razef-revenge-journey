using System;
using UnityEngine.Events;

namespace Razef.UI
{
    public class MenuButtonItem : MenuItemView
    {
        public UnityEvent onActivate = new UnityEvent();

        public event Action Activated;

        public override void Activate()
        {
            onActivate?.Invoke();
            Activated?.Invoke();
        }
    }
}
