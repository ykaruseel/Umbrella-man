using System.Collections;
using FMODUnity;
using UnityEngine;

public sealed class CheckWhoNormalDoor : MonoBehaviour
{
    [Header("Door")]
    [SerializeField] private Transform doorPivot;

    [Header("Closed pose")]
    [SerializeField] private Vector3 closedLocalEuler;

    [Header("Animation")]
    [SerializeField] private Vector3 openRotationOffset =
        new Vector3(0f, -90f, 0f);

    [SerializeField] private float openDuration = 1.2f;

    [Header("FMOD")]
    [SerializeField] private EventReference doorSound;

    [SerializeField] private Collider[] doorColliders;

    private bool isOpen;
    private bool isAnimating;

    public void SetClosedImmediately()
    {
        StopAllCoroutines();

        if (doorPivot == null)
            doorPivot = transform;

        doorPivot.localRotation =
            Quaternion.Euler(closedLocalEuler);

        isOpen = false;
        isAnimating = false;

        if (doorColliders != null)
        {
            foreach (Collider col in doorColliders)
            {
                if (col != null)
                    col.enabled = true;
            }
        }

        Renderer[] renderers =
            GetComponentsInChildren<Renderer>(true);

        foreach (Renderer rend in renderers)
        {
            rend.enabled = true;
        }
    }

    public IEnumerator OpenForCheckWhoDialogue()
    {
        if (isOpen || isAnimating)
            yield break;

        if (doorPivot == null)
            doorPivot = transform;

        isAnimating = true;

        Quaternion startRotation =
            doorPivot.localRotation;

        Quaternion targetRotation =
            Quaternion.Euler(closedLocalEuler) *
            Quaternion.Euler(openRotationOffset);

        PlayDoorSound();

        float elapsed = 0f;
        float duration = Mathf.Max(0.05f, openDuration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / duration)
            );

            doorPivot.localRotation =
                Quaternion.Slerp(
                    startRotation,
                    targetRotation,
                    t
                );

            yield return null;
        }

        doorPivot.localRotation = targetRotation;

        isOpen = true;
        isAnimating = false;

        Debug.Log("[CheckWho] Normal entrance door opened.");
    }

    private void PlayDoorSound()
    {
        if (doorSound.IsNull)
            return;

        var instance =
            RuntimeManager.CreateInstance(doorSound);

        RuntimeManager.AttachInstanceToGameObject(
            instance,
            doorPivot
        );

        instance.setParameterByName("Door", 0f);

        instance.start();
        instance.release();
    }
}