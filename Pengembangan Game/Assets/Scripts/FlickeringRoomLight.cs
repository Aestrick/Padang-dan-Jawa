using System.Collections;
using UnityEngine;

/// <summary>
/// Coroutine flickering light pada lampu ruangan agar berkedip sesekali untuk menambah ketegangan.
/// </summary>
[RequireComponent(typeof(Light))]
public class FlickeringRoomLight : MonoBehaviour
{
    [Header("Pengaturan Kedipan Lampu")]
    [SerializeField] private float minWaitBetweenFlickers = 4.0f;
    [SerializeField] private float maxWaitBetweenFlickers = 9.0f;
    [SerializeField] private float flickerLowMultiplier = 0.15f;

    private Light _light;
    private float _normalIntensity;

    private void Awake()
    {
        _light = GetComponent<Light>();
        _normalIntensity = _light.intensity;
    }

    private void OnEnable()
    {
        StartCoroutine(FlickerRoutine());
    }

    private IEnumerator FlickerRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minWaitBetweenFlickers, maxWaitBetweenFlickers));

            // Berkedip cepat 2 sampai 4 kali lalu kembali normal
            int pulses = Random.Range(2, 5);
            for (int i = 0; i < pulses; i++)
            {
                _light.intensity = _normalIntensity * flickerLowMultiplier;
                yield return new WaitForSeconds(Random.Range(0.05f, 0.16f));
                _light.intensity = _normalIntensity;
                yield return new WaitForSeconds(Random.Range(0.05f, 0.14f));
            }

            _light.intensity = _normalIntensity;
        }
    }
}
