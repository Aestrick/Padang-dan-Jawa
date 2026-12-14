using UnityEngine;

/// <summary>
/// Trigger zona evakuasi di dalam ElevatorBay di balik ExitDoor.
/// Saat Player masuk trigger ini, langsung memicu TriggerEscape() pada GameDataManager.
/// </summary>
public class EscapeTrigger : MonoBehaviour
{
    private bool _triggered;

    private void OnTriggerEnter(Collider other)
    {
        if (_triggered) return;

        if (other.CompareTag("Player") || other.GetComponentInParent<FirstPersonController>() != null)
        {
            _triggered = true;
            if (GameDataManager.Instance != null)
            {
                GameDataManager.Instance.TriggerEscape();
            }
        }
    }
}
