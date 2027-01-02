using UnityEngine;
using UnityEngine.UIElements;

namespace Tactical
{
    public sealed class UiPanelLifetime : MonoBehaviour
    {
        public PanelSettings settings;
        void OnDestroy() { if (settings!=null) Destroy(settings); }
    }
}
