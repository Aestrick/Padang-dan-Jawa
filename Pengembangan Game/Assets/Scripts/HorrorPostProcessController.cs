using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Mengatur intensitas Vignette dan Chromatic Aberration pada URP Global Volume secara real-time
/// berdasarkan tingkat bahaya kedekatan The Observer melalui GameEvents.OnObserverProximityChanged.
/// Alasan memakai volume.profile (bukan sharedProfile): Agar perubahan runtime hanya mengubah
/// instance memori dan tidak mengotori file asset VolumeProfile di disk.
/// </summary>
public class HorrorPostProcessController : MonoBehaviour
{
    [Header("Referensi URP Global Volume")]
    [SerializeField] private Volume globalVolume;

    [Header("Rentang Efek Dinamis")]
    [SerializeField] private float minVignette = 0.25f;
    [SerializeField] private float maxVignette = 0.65f;
    [SerializeField] private float minChromaticAberration = 0.0f;
    [SerializeField] private float maxChromaticAberration = 0.85f;
    [SerializeField] private float transitionSpeed = 6.0f;

    private Vignette _vignette;
    private ChromaticAberration _chromaticAberration;
    private float _targetDanger;
    private float _currentDanger;

    private void Awake()
    {
        if (globalVolume == null)
        {
            globalVolume = GetComponent<Volume>();
        }

        // Mengambil override dari runtime profile clone
        if (globalVolume != null && globalVolume.profile != null)
        {
            globalVolume.profile.TryGet(out _vignette);
            globalVolume.profile.TryGet(out _chromaticAberration);
        }
    }

    private void OnEnable()
    {
        // Wajib subscribe di OnEnable dan unsubscribe di OnDisable agar aman saat replay scene
        GameEvents.OnObserverProximityChanged += HandleObserverProximityChanged;
        _targetDanger = 0f;
        _currentDanger = 0f;
        ApplyPostProcess(0f);
    }

    private void OnDisable()
    {
        GameEvents.OnObserverProximityChanged -= HandleObserverProximityChanged;
    }

    private void HandleObserverProximityChanged(float dangerLevel01)
    {
        _targetDanger = Mathf.Clamp01(dangerLevel01);
    }

    private void Update()
    {
        _currentDanger = Mathf.Lerp(_currentDanger, _targetDanger, Time.deltaTime * transitionSpeed);
        ApplyPostProcess(_currentDanger);
    }

    private void ApplyPostProcess(float danger)
    {
        if (_vignette != null)
        {
            _vignette.intensity.overrideState = true;
            _vignette.intensity.value = Mathf.Lerp(minVignette, maxVignette, danger);
        }

        if (_chromaticAberration != null)
        {
            _chromaticAberration.intensity.overrideState = true;
            _chromaticAberration.intensity.value = Mathf.Lerp(minChromaticAberration, maxChromaticAberration, danger);
        }
    }
}
