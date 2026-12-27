
using UnityEngine;
using UnityEngine.Rendering;

[CreateAssetMenu(
    fileName = "NewPostProcessingPreset",
    menuName = "Umbrella Man/Post Processing Preset"
)]
public class PostProcessingPreset : ScriptableObject
{
    [SerializeField] private VolumeProfile volumeProfile;

    public VolumeProfile Profile => volumeProfile;
}
