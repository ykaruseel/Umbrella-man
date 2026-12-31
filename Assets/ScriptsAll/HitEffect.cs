using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class HitEffect : MonoBehaviour
{
    [Header("Post Processing")]
    public Volume hitVolume;

    [SerializeField]
    private PostProcessingController postProcessingController;

    [SerializeField]
    private PostProcessingPreset damagePreset;

    [Range(0f, 1f)]
    [SerializeField] private float maximumWeight = 0.85f;

    [Header("Timing")]
    [SerializeField] private float attackDuration = 0.08f;

    public float duration = 0.5f;

    [Header("Optional blood overlay")]
    public Image bloodImage;

    public List<Sprite> bloodSprites;

    private float currentWeight;

    private float holdTimer;

    private bool attacking;

    private void Start()
    {
        if (postProcessingController != null &&
            damagePreset != null)
        {
            postProcessingController.ApplyPreset(
                damagePreset
            );
        }

        ResetEffect();
    }

    public void TakeDamageEffect()
    {
        attacking = true;

        // Короткое удержание на максимуме.
        holdTimer = 0.05f;

        if (bloodImage != null &&
            bloodSprites != null &&
            bloodSprites.Count > 0)
        {
            int randomIndex = Random.Range(
                0,
                bloodSprites.Count
            );

            bloodImage.sprite =
                bloodSprites[randomIndex];
        }
    }

    private void Update()
    {
        if (attacking)
        {
            currentWeight = Mathf.MoveTowards(
                currentWeight,
                maximumWeight,
                maximumWeight * Time.deltaTime /
                Mathf.Max(0.01f, attackDuration)
            );

            if (currentWeight >= maximumWeight)
            {
                attacking = false;
            }
        }
        else if (holdTimer > 0f)
        {
            holdTimer -= Time.deltaTime;
        }
        else
        {
            currentWeight = Mathf.MoveTowards(
                currentWeight,
                0f,
                maximumWeight * Time.deltaTime /
                Mathf.Max(0.01f, duration)
            );
        }

        ApplyWeight(currentWeight);

#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.L))
        {
            TakeDamageEffect();
        }
#endif
    }

    private void ApplyWeight(float weight)
    {
        if (hitVolume != null)
        {
            hitVolume.weight = weight;
        }

        if (bloodImage != null)
        {
            Color color = bloodImage.color;
            color.a = weight;

            bloodImage.color = color;
        }
    }

    public void ResetEffect()
    {
        attacking = false;

        currentWeight = 0f;

        holdTimer = 0f;

        ApplyWeight(0f);
    }

    private void OnDisable()
    {
        ResetEffect();
    }
}