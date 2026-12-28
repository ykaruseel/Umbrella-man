using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class IdentityProofItem : MonoBehaviour
{
    [Header("Quest target")]
    [SerializeField] private string targetID;

    [Header("Highlight")]
    [SerializeField] private PulseHighlight pulse;
    [SerializeField] private OutlineInteractable outline;

    [Header("Held position")]
    [SerializeField] private Vector3 heldPositionOffset;
    [SerializeField] private Vector3 heldRotationOffset;


    [System.Serializable]
    public class MaterialReplacement
    {
        public Renderer renderer;
        public int materialIndex;
        public Material transformedMaterial;
    }

    [SerializeField]
    private MaterialReplacement[] materialReplacements;

    [Header("VFX")]
    [SerializeField] private Transform vfxPoint;

    private Collider itemCollider;

    public string TargetID => targetID;

    public bool IsTransformed { get; private set; }

    public Transform VfxPoint =>
        vfxPoint != null ? vfxPoint : transform;

    private void Awake()
    {
        itemCollider = GetComponent<Collider>();
    }

    public void SetAvailable(bool available)
    {
        available = available && !IsTransformed;

        // Hide outline first because it stores
        // the original renderer materials.
        if (outline != null)
        {
            outline.Hide();
            outline.isBlocked = !available;
        }

        if (pulse != null)
        {
            if (available)
                pulse.Show();
            else
                pulse.Hide();
        }
    }

    public bool CanTransform()
    {
        if (materialReplacements == null ||
            materialReplacements.Length == 0)
        {
            return false;
        }

        foreach (MaterialReplacement replacement
                 in materialReplacements)
        {
            if (replacement == null ||
                replacement.renderer == null ||
                replacement.transformedMaterial == null)
            {
                return false;
            }

            if (replacement.materialIndex < 0 ||
                replacement.materialIndex >=
                replacement.renderer.sharedMaterials.Length)
            {
                return false;
            }
        }

        return true;
    }

    public void SetCarried(bool carried)
    {
        if (itemCollider != null)
            itemCollider.enabled = !carried;

        if (carried)
        {
            transform.localPosition = heldPositionOffset;
            transform.localRotation =
                Quaternion.Euler(heldRotationOffset);
        }
    }

    public bool TransformItem()
    {
        if (IsTransformed)
            return false;

        if (!CanTransform())
        {
            Debug.LogError(
                "[IdentityProof] Invalid materials: " + name,
                this
            );

            return false;
        }

        SetAvailable(false);

        foreach (MaterialReplacement replacement
                 in materialReplacements)
        {
            Material[] materials =
                replacement.renderer.sharedMaterials;

            materials[replacement.materialIndex] =
                replacement.transformedMaterial;

            replacement.renderer.sharedMaterials = materials;
        }

        IsTransformed = true;

        Debug.Log("[IdentityProof] Transformed: " + targetID);

        return true;
    }
}