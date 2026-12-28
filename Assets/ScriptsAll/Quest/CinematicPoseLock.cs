using UnityEngine;


[DefaultExecutionOrder(10000)]
public sealed class CinematicPoseLock : MonoBehaviour
{
    private Transform standPoint;
    private Animator animator;
    private bool previousRootMotion;

    public void Begin(Transform point)
    {
        if (point == null)
            return;

        standPoint = point;

        animator = GetComponentInChildren<Animator>(true);

        if (animator != null)
        {
            previousRootMotion = animator.applyRootMotion;
            animator.applyRootMotion = false;
        }

        SnapToPoint();
    }

    public void End()
    {
        standPoint = null;

        if (animator != null)
            animator.applyRootMotion = previousRootMotion;
    }

    private void LateUpdate()
    {
        if (standPoint != null)
            SnapToPoint();
    }

    private void SnapToPoint()
    {
        transform.SetPositionAndRotation(
            standPoint.position,
            standPoint.rotation
        );
    }
}