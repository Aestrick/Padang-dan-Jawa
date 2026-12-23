using System.Collections;
using UnityEngine;

/// <summary>
/// Coroutine flickering light pada lampu ruangan agar berkedip sesekali untuk menambah ketegangan.
/// </summary>
[RequireComponent(typeof(Light))]
public class FlickeringRoomLight : MonoBehaviour
{
    [Header("Pengaturan Kedipan Lampu")]
    [SerializeField] private bool enablePeriodicFlicker = true;
    [SerializeField] private float minWaitBetweenFlickers = 4.0f;
    [SerializeField] private float maxWaitBetweenFlickers = 9.0f;
    [SerializeField] private float flickerLowMultiplier = 0.15f;

    private Light _light;
    private float _normalIntensity;
    private Coroutine _periodicCoroutine;
    private Coroutine _awakeningCoroutine;

    private void Awake()
    {
        _light = GetComponent<Light>();
        _normalIntensity = _light.intensity;
    }

    private void OnEnable()
    {
        GameEvents.OnObserverAwakened += HandleObserverAwakened;
        if (enablePeriodicFlicker)
        {
            _periodicCoroutine = StartCoroutine(FlickerRoutine());
        }
    }

    private void OnDisable()
    {
        GameEvents.OnObserverAwakened -= HandleObserverAwakened;
        if (_periodicCoroutine != null) StopCoroutine(_periodicCoroutine);
        if (_awakeningCoroutine != null) StopCoroutine(_awakeningCoroutine);
        if (_light != null) _light.intensity = _normalIntensity;
    }

    public void SetPeriodicFlicker(bool enabled)
    {
        enablePeriodicFlicker = enabled;
    }

    private void HandleObserverAwakened()
    {
        if (!isActiveAndEnabled) return;
        if (_awakeningCoroutine != null) StopCoroutine(_awakeningCoroutine);
        _awakeningCoroutine = StartCoroutine(AwakeningBurstRoutine());
    }

    private IEnumerator AwakeningBurstRoutine()
    {
        // Kedipan singkat penuh ketegangan saat The Observer terbangun
        int pulses = 7;
        for (int i = 0; i < pulses; i++)
        {
            _light.intensity = _normalIntensity * 0.05f;
            yield return new WaitForSeconds(Random.Range(0.05f, 0.13f));
            _light.intensity = _normalIntensity * 1.15f;
            yield return new WaitForSeconds(Random.Range(0.04f, 0.11f));
        }

        _light.intensity = _normalIntensity;
        _awakeningCoroutine = null;
    }

    private IEnumerator FlickerRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minWaitBetweenFlickers, maxWaitBetweenFlickers));

            if (_awakeningCoroutine != null) continue;

            // Berkedip cepat 2 sampai 4 kali lalu kembali normal
            int pulses = Random.Range(2, 5);
            for (int i = 0; i < pulses; i++)
            {
                if (_awakeningCoroutine != null) break;
                _light.intensity = _normalIntensity * flickerLowMultiplier;
                yield return new WaitForSeconds(Random.Range(0.05f, 0.16f));
                _light.intensity = _normalIntensity;
                yield return new WaitForSeconds(Random.Range(0.05f, 0.14f));
            }

            if (_awakeningCoroutine == null)
            {
                _light.intensity = _normalIntensity;
            }
        }
    }
}
