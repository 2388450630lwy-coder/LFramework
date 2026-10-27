using UnityEngine;

[CreateAssetMenu(fileName = "PatchSettings", menuName = "Patch/PatchSettings")]
public class PatchSettings : ScriptableObject
{
    [Header("PatchResourcesConfig")]
    [SerializeField]
    private PatchResourcesConfig _patchResourcesConfig;
    public PatchResourcesConfig PatchResourcesConfig => _patchResourcesConfig;

    [Header("HybridCLR")]
    [SerializeField]
    private PatchHybridConfig _patchHybridConfig;
    public PatchHybridConfig PatchHybridConfig => _patchHybridConfig;
}
    