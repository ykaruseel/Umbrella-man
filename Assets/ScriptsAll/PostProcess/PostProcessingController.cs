
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using System.Reflection;
using System.Collections.Generic;

public class PostProcessingController : MonoBehaviour
{
    [System.Serializable]
    public class ParameterPulse
    {
        public string componentName;
        public string parameterName;
        public float minimum;
        public float maximum = 1f;
        public float speed = 1f;
    }

    [Header("Pulse Settings")]
    [SerializeField] private List<ParameterPulse> pulseSettings = new List<ParameterPulse>();

    private Coroutine pulseRoutine;
    private readonly Dictionary<string, float> pulseOriginalValues = new Dictionary<string, float>();
    [Header("Volume")]
    [SerializeField] private Volume targetVolume;

    [Header("Transition")]
    [SerializeField] private AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Testing")]
    [SerializeField] private PostProcessingPreset testPreset;
    [SerializeField] private float testDuration = 3f;
    private VolumeProfile runtimeProfile;
    private Coroutine transitionRoutine;

    private void Awake()
    {
        if (targetVolume == null)
            targetVolume = GetComponent<Volume>();

        if (targetVolume == null)
        {
            Debug.LogError("[PostProcessingController] Volume not assigned.");
            enabled = false;
            return;
        }

        if (targetVolume.sharedProfile == null)
        {
            Debug.LogError("[PostProcessingController] Volume Profile not assigned.");
            enabled = false;
            return;
        }

        runtimeProfile = targetVolume.profile;
        runtimeProfile.name = targetVolume.sharedProfile.name + "_Runtime";
    }

    public void ApplyPreset(PostProcessingPreset preset)
    {
        StopPulse();
        if (!IsPresetValid(preset))
            return;

        StopCurrentTransition();
        CopyProfileValues(preset.Profile);
    }

    public void TransitionToPreset(PostProcessingPreset preset, float duration)
    {
        StopPulseImmediate();
        if (!IsPresetValid(preset))
            return;

        StopCurrentTransition();

        if (duration <= 0f)
        {
            CopyProfileValues(preset.Profile);
            return;
        }

        transitionRoutine = StartCoroutine(
            TransitionRoutine(preset, duration)
        );
    }
    private void InterpolateParameter(
    VolumeParameter target,
    VolumeParameter from,
    VolumeParameter to,
    float t)
    {
        MethodInfo method = target.GetType().GetMethod(
            "Interp",
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            new[]
            {
            typeof(VolumeParameter),
            typeof(VolumeParameter),
            typeof(float)
            },
            null
        );

        if (method == null)
        {
            Debug.LogWarning(
                $"[PostProcessingController] Interp not found for {target.GetType().Name}"
            );
            return;
        }

        method.Invoke(target, new object[] { from, to, t });
    }
    public void StartPulse()
    {
        StopPulseImmediate();

        pulseOriginalValues.Clear();

        foreach (ParameterPulse setting in pulseSettings)
        {
            if (setting == null)
                continue;

            VolumeComponent component = FindComponentByName(
                runtimeProfile,
                setting.componentName
            );

            if (component == null)
                continue;

            System.Reflection.FieldInfo field = component.GetType().GetField(
                setting.parameterName,
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic
            );

            if (field == null)
                continue;

            VolumeParameter parameter = field.GetValue(component) as VolumeParameter;

            if (parameter == null)
                continue;

            System.Reflection.PropertyInfo valueProperty =
                parameter.GetType().GetProperty("value");

            if (valueProperty == null || valueProperty.PropertyType != typeof(float))
                continue;

            string key = setting.componentName + "." + setting.parameterName;

            pulseOriginalValues[key] = (float)valueProperty.GetValue(parameter);
        }

        if (pulseSettings.Count == 0)
            return;

        pulseRoutine = StartCoroutine(PulseRoutine());
    }

    public void StopPulse()
    {
        if (pulseRoutine != null)
        {
            StopCoroutine(pulseRoutine);
            pulseRoutine = null;
        }

        StartCoroutine(RestorePulseValues());
    }
    public void StopPulseImmediate()
    {
        if (pulseRoutine != null)
        {
            StopCoroutine(pulseRoutine);
            pulseRoutine = null;
        }

        RestorePulseValuesImmediate();
    }
    private IEnumerator RestorePulseValues()
    {
        Dictionary<string, float> values = new Dictionary<string, float>(pulseOriginalValues);

        float duration = 0.5f;
        float elapsed = 0f;

        Dictionary<string, float> currentValues = new Dictionary<string, float>();

        foreach (var entry in values)
        {
            if (TryGetFloatParameter(entry.Key, out VolumeParameter parameter, out System.Reflection.PropertyInfo property))
            {
                currentValues[entry.Key] = (float)property.GetValue(parameter);
            }
        }

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            foreach (var entry in values)
            {
                if (!TryGetFloatParameter(entry.Key, out VolumeParameter parameter, out System.Reflection.PropertyInfo property))
                    continue;

                if (!currentValues.TryGetValue(entry.Key, out float current))
                    continue;

                float value = Mathf.Lerp(current, entry.Value, t);
                property.SetValue(parameter, value);
            }

            yield return null;
        }

        RestorePulseValuesImmediate();
    }

    private void RestorePulseValuesImmediate()
    {
        foreach (var entry in pulseOriginalValues)
        {
            if (!TryGetFloatParameter(entry.Key, out VolumeParameter parameter, out System.Reflection.PropertyInfo property))
                continue;

            property.SetValue(parameter, entry.Value);
        }

        pulseOriginalValues.Clear();
    }

    private bool TryGetFloatParameter(
        string key,
        out VolumeParameter parameter,
        out System.Reflection.PropertyInfo property)
    {
        parameter = null;
        property = null;

        string[] parts = key.Split('.');

        if (parts.Length != 2)
            return false;

        VolumeComponent component = FindComponentByName(runtimeProfile, parts[0]);

        if (component == null)
            return false;

        System.Reflection.FieldInfo field = component.GetType().GetField(
            parts[1],
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.NonPublic
        );

        if (field == null)
            return false;

        parameter = field.GetValue(component) as VolumeParameter;

        if (parameter == null)
            return false;

        property = parameter.GetType().GetProperty("value");

        return property != null && property.PropertyType == typeof(float);
    }
    private IEnumerator PulseRoutine()
    {
        while (true)
        {
            foreach (ParameterPulse setting in pulseSettings)
            {
                if (setting == null)
                    continue;

                VolumeComponent component = FindComponentByName(
                    runtimeProfile,
                    setting.componentName
                );

                if (component == null)
                    continue;

                System.Reflection.FieldInfo field = component.GetType().GetField(
                    setting.parameterName,
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic
                );

                if (field == null)
                    continue;

                VolumeParameter parameter = field.GetValue(component) as VolumeParameter;

                if (parameter == null)
                    continue;

                System.Reflection.PropertyInfo valueProperty =
                    parameter.GetType().GetProperty("value");

                if (valueProperty == null || valueProperty.PropertyType != typeof(float))
                    continue;

                float wave = (Mathf.Sin(Time.time * setting.speed * Mathf.PI * 2f) + 1f) * 0.5f;
                float value = Mathf.Lerp(setting.minimum, setting.maximum, wave);

                parameter.overrideState = true;
                valueProperty.SetValue(parameter, value);
            }

            yield return null;
        }
    }

    private VolumeComponent FindComponentByName(
        VolumeProfile profile,
        string componentName)
    {
        foreach (VolumeComponent component in profile.components)
        {
            if (component.GetType().Name == componentName)
                return component;
        }

        return null;
    }
    public void ResetToDefault(float duration = 0f)
    {
        if (targetVolume == null || targetVolume.sharedProfile == null)
            return;

        PostProcessingPreset[] presets = Resources.FindObjectsOfTypeAll<PostProcessingPreset>();

        foreach (PostProcessingPreset preset in presets)
        {
            if (preset != null && preset.Profile == targetVolume.sharedProfile)
            {
                TransitionToPreset(preset, duration);
                return;
            }
        }

        Debug.LogWarning("[PostProcessingController] Default preset not found.");
    }

    private IEnumerator TransitionRoutine(PostProcessingPreset preset, float duration)
    {
        VolumeProfile startProfile = Instantiate(runtimeProfile);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float curveValue = transitionCurve.Evaluate(t);

            BlendProfiles(startProfile, preset.Profile, curveValue);

            yield return null;
        }

        CopyProfileValues(preset.Profile);

        Destroy(startProfile);
        transitionRoutine = null;
    }

    private void CopyProfileValues(VolumeProfile sourceProfile)
    {
        foreach (VolumeComponent sourceComponent in sourceProfile.components)
        {
            VolumeComponent targetComponent = GetOrAddComponent(
                runtimeProfile,
                sourceComponent.GetType()
            );

            CopyComponentValues(sourceComponent, targetComponent);
        }
    }

    private void BlendProfiles(
        VolumeProfile startProfile,
        VolumeProfile targetProfile,
        float t)
    {
        foreach (VolumeComponent targetComponent in targetProfile.components)
        {
            VolumeComponent startComponent = FindComponent(
                startProfile,
                targetComponent.GetType()
            );

            VolumeComponent runtimeComponent = GetOrAddComponent(
                runtimeProfile,
                targetComponent.GetType()
            );

            if (startComponent == null)
            {
                CopyComponentValues(targetComponent, runtimeComponent);
                continue;
            }

            int count = Mathf.Min(
                startComponent.parameters.Count,
                targetComponent.parameters.Count
            );

            for (int i = 0; i < count; i++)
            {
                VolumeParameter startParameter = startComponent.parameters[i];
                VolumeParameter targetParameter = targetComponent.parameters[i];
                VolumeParameter runtimeParameter = runtimeComponent.parameters[i];

                runtimeParameter.overrideState = targetParameter.overrideState;

                InterpolateParameter(
    runtimeParameter,
    startParameter,
    targetParameter,
    t
);
            }

            runtimeComponent.active = targetComponent.active;
        }
    }

    private void CopyComponentValues(
        VolumeComponent source,
        VolumeComponent target)
    {
        int count = Mathf.Min(
            source.parameters.Count,
            target.parameters.Count
        );

        for (int i = 0; i < count; i++)
        {
            VolumeParameter sourceParameter = source.parameters[i];
            VolumeParameter targetParameter = target.parameters[i];

            InterpolateParameter(
     targetParameter,
     sourceParameter,
     sourceParameter,
     1f
 );

            targetParameter.overrideState = sourceParameter.overrideState;
        }

        target.active = source.active;
    }

    private VolumeComponent FindComponent(
        VolumeProfile profile,
        System.Type componentType)
    {
        foreach (VolumeComponent component in profile.components)
        {
            if (component.GetType() == componentType)
                return component;
        }

        return null;
    }

    private VolumeComponent GetOrAddComponent(
        VolumeProfile profile,
        System.Type componentType)
    {
        VolumeComponent component = FindComponent(profile, componentType);

        if (component != null)
            return component;

        return profile.Add(componentType, false);
    }

    private bool IsPresetValid(PostProcessingPreset preset)
    {
        if (preset == null || preset.Profile == null || runtimeProfile == null)
        {
            Debug.LogWarning("[PostProcessingController] Invalid preset.");
            return false;
        }

        return true;
    }

    private void StopCurrentTransition()
    {
        if (transitionRoutine != null)
        {
            StopCoroutine(transitionRoutine);
            transitionRoutine = null;
        }
    }

    private void OnDestroy()
    {
        StopCurrentTransition();

        if (runtimeProfile != null)
            Destroy(runtimeProfile);
    }
    [ContextMenu("Testing/Apply Preset")]
    private void TestApplyPreset()
    {
        if (!Application.isPlaying)
            return;

        ApplyPreset(testPreset);
    }

    [ContextMenu("Testing/Transition To Preset")]
    private void TestTransitionToPreset()
    {
        if (!Application.isPlaying)
            return;

        TransitionToPreset(testPreset, testDuration);
    }
    [ContextMenu("Testing/Start Pulse")]
    private void TestStartPulse()
    {
        if (!Application.isPlaying)
            return;

        StartPulse();
    }

    [ContextMenu("Testing/Stop Pulse")]
    private void TestStopPulse()
    {
        if (!Application.isPlaying)
            return;

        StopPulse();
    }   
}
