using UnityEngine;

public sealed class CheckWhosThereDoor : MonoBehaviour
{
    [SerializeField]
    private CheckWhosThereController questController;

    public bool TryInteract()
    {
        if (questController == null)
            return false;

        return questController.TryInteract();
    }
}