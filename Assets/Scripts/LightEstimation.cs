using UnityEngine;
using UnityEngine.XR.ARFoundation;
/// Адаптує Directional Light до реального освітлення.
/// Кожне поле Light Estimation обробляється незалежно.
/// Intensity: mainLightLumens → ambientLumens → brightness (fallback).
/// Color: mainLightColor (пріоритет) → colorCorrection (fallback).
/// Direction, Temperature — незалежні поля, застосовуються завжди якщо доступні.
public class LightEstimation : MonoBehaviour
{
    [Header("AR Components")]
    [SerializeField] private ARCameraManager cameraManager;
    [Header("Scene Light")]
    [SerializeField] private Light mainLight;
    [Header("Debug")]
    [SerializeField] private bool showDebugInfo = true;
    private float smoothBrightness = 1f;
    private float smoothTemperature = 6500f;
    private int frameCount = 0;
    void OnEnable()
    {
        if (cameraManager == null || mainLight == null)
        {
            Debug.LogError("[LIGHT] Camera Manager або Main Light не призначені в Inspector!");
            enabled = false;
            return;
        }
        cameraManager.frameReceived += OnFrameReceived;
        Debug.Log("[LIGHT] ✓ LightEstimation підписався на frameReceived");
    }
    void OnDisable()
    {
        if (cameraManager != null)
            cameraManager.frameReceived -= OnFrameReceived;
        Debug.Log("[LIGHT] ✗ LightEstimation відписався від frameReceived");
    }
    private void OnFrameReceived(ARCameraFrameEventArgs args)
    {
        frameCount++;
        var est = args.lightEstimation;
        // Кожні 60 кадрів — повний звіт що доступно
        if (showDebugInfo && frameCount % 60 == 1)
        {
            Debug.Log($"[LIGHT] === Кадр #{frameCount} === Доступні поля: " +
            $"mainLumens={est.mainLightIntensityLumens.HasValue}, " +
            $"ambientLumens={est.averageIntensityInLumens.HasValue}, " +
            $"brightness={est.averageBrightness.HasValue}, " +
            $"direction={est.mainLightDirection.HasValue}, " +
            $"mainColor={est.mainLightColor.HasValue}, " +
            $"colorCorrection={est.colorCorrection.HasValue}, " +
            $"temperature={est.averageColorTemperature.HasValue}");
            Debug.Log($"[LIGHT] Light стан: intensity={mainLight.intensity:F2}, " +
            $"color={mainLight.color}, rotation={mainLight.transform.eulerAngles}, " +
            $"colorTemp={mainLight.colorTemperature:F0}K, shadows={mainLight.shadows}");
        }
        // ── Інтенсивність: mainLightLumens → ambientLumens → brightness ──
        if (est.mainLightIntensityLumens.HasValue)
        {
            float lumens = est.mainLightIntensityLumens.Value;
            float target = Mathf.Clamp(lumens / 1000f, 0.1f, 3f);
            smoothBrightness = Mathf.Lerp(smoothBrightness, target, Time.deltaTime * 5f);
            mainLight.intensity = smoothBrightness;
        }
        else if (est.averageIntensityInLumens.HasValue)
        {
            // ARKit Ambient Intensity — базовий сигнал на iPhone без Environmental HDR
            float lumens = est.averageIntensityInLumens.Value;
            float target = Mathf.Clamp(lumens / 1000f, 0.1f, 3f);
            smoothBrightness = Mathf.Lerp(smoothBrightness, target, Time.deltaTime * 5f);
            mainLight.intensity = smoothBrightness;
        }
        else if (est.averageBrightness.HasValue)
        {
            // ARCore — нормалізована яскравість (0–1)
            smoothBrightness = Mathf.Lerp(smoothBrightness,
            est.averageBrightness.Value, Time.deltaTime * 5f);
            mainLight.intensity = smoothBrightness;
        }
        // ── Напрямок (незалежне поле) ─────────────────────
        if (est.mainLightDirection.HasValue)
            mainLight.transform.rotation = Quaternion.LookRotation(est.mainLightDirection.Value);
        // ── Колір: mainLightColor (пріоритет) → colorCorrection (fallback) ──
        if (est.mainLightColor.HasValue)
        {
            mainLight.color = est.mainLightColor.Value;
        }
        else if (est.colorCorrection.HasValue)
        {
            mainLight.color = est.colorCorrection.Value;
            mainLight.useColorTemperature = false;
        }
        // ── Колірна температура (незалежне поле) ─────────
        if (est.averageColorTemperature.HasValue)
        {
            smoothTemperature = Mathf.Lerp(smoothTemperature,
            est.averageColorTemperature.Value, Time.deltaTime * 5f);
            mainLight.colorTemperature = smoothTemperature;
            mainLight.useColorTemperature = true;
        }
    }
}