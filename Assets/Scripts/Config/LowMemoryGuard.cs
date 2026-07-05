using System;
using UnityEngine;

namespace TurupChaal.Config
{
    public sealed class LowMemoryGuard : MonoBehaviour
    {
        public event Action OnMemoryTrimTriggered;

        private void OnEnable()
        {
            Application.lowMemory += HandleLowMemory;
        }

        private void OnDisable()
        {
            Application.lowMemory -= HandleLowMemory;
        }

        private void HandleLowMemory()
        {
            OnMemoryTrimTriggered?.Invoke();
            Resources.UnloadUnusedAssets();
            GC.Collect();
        }
    }
}
