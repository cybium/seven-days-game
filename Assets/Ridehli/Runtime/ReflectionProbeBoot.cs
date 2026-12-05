using UnityEngine;
using UnityEngine.Rendering;

namespace Ridehli
{
    /// <summary>
    /// Safety net for the scene reflection probe: if the bake did not produce a cubemap, render
    /// one once at startup so glossy surfaces (floor, steel) are not black.
    /// </summary>
    [RequireComponent(typeof(ReflectionProbe))]
    public sealed class ReflectionProbeBoot : MonoBehaviour
    {
        void Start()
        {
            var probe = GetComponent<ReflectionProbe>();
            if (probe == null || probe.bakedTexture != null) return;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.RenderProbe();
            Debug.Log("RIDEHLI look spike: reflection probe rendered at runtime (no baked cubemap).");
        }
    }
}
