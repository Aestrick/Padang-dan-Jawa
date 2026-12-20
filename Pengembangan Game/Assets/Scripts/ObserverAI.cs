using System.Collections;
using UnityEngine;

/// <summary>
/// AI "The Observer" (Subjek 09) yang direfactor menjadi Finite State Machine (FSM).
/// Alasan memakai FSM (enum ObserverState): Memisahkan logika Frozen, Chasing, dan Jumpscare
/// secara eksplisit agar transisi state mudah dibaca, di-debug, dan tidak tumpang tindih.
/// Tidak memakai package NavMesh eksternal untuk menjaga kompilasi bebas dependensi tambahan.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class ObserverAI : MonoBehaviour
{
    public enum ObserverState
    {
        Frozen,
        Chasing,
        Jumpscare
    }

    [Header("Referensi Player & Visual")]
    [SerializeField] private FirstPersonController playerController;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform eyeTarget;
    [SerializeField] private Renderer bodyRenderer;

    [Header("Pengaturan Gerakan & Deteksi")]
    [SerializeField] private float chaseSpeed = 5.4f;
    [SerializeField] private float gravity = -19.62f;
    [SerializeField] private float catchDistance = 1.3f;
    [SerializeField] private float dangerMaxDistance = 12.0f;
    [SerializeField] private float dangerMinDistance = 1.5f;
    [SerializeField] private float jumpscareDuration = 0.8f;

    private CharacterController _controller;
    private ObserverState _currentState = ObserverState.Frozen;
    private float _verticalVelocity;

    public ObserverState CurrentState => _currentState;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
    }

    private void OnEnable()
    {
        // Reset state & danger level saat objek aktif/scene di-reload agar tidak membawa state lama
        _currentState = ObserverState.Frozen;
        GameEvents.RaiseObserverProximityChanged(0f);
    }

    private void OnDisable()
    {
        // Pastikan efek bahaya (Vignette/Chromatic/Heartbeat) kembali ke 0 saat scene ditutup/reload
        GameEvents.RaiseObserverProximityChanged(0f);
        if (HorrorAudioManager.Instance != null)
        {
            HorrorAudioManager.Instance.SetHeartbeatIntensity(0f);
        }
    }

    private void Update()
    {
        if (_currentState == ObserverState.Jumpscare || playerController == null || playerCamera == null)
        {
            return;
        }

        Vector3 playerPos = playerController.transform.position;
        Vector3 toPlayer = playerPos - transform.position;
        Vector3 flatToPlayer = new Vector3(toPlayer.x, 0f, toPlayer.z);
        float distance = flatToPlayer.magnitude;

        // Hitung dangerLevel (0..1) dari jarak 12m (aman) hingga 1.5m (sangat dekat)
        // lalu pancarkan ke Event Bus agar Post-Processing dan Heartbeat merespons secara terpisah.
        float dangerLevel = 1f - Mathf.Clamp01((distance - dangerMinDistance) / Mathf.Max(0.1f, dangerMaxDistance - dangerMinDistance));
        GameEvents.RaiseObserverProximityChanged(dangerLevel);

        if (HorrorAudioManager.Instance != null)
        {
            HorrorAudioManager.Instance.SetHeartbeatIntensity(dangerLevel);
        }

        // Cek kondisi tangkap (transisi ke state Jumpscare)
        if (distance < catchDistance)
        {
            EnterJumpscareState();
            return;
        }

        // Evaluasi transisi FSM antara Frozen dan Chasing berdasarkan Sight Check
        bool isObserved = IsObservedByPlayer();
        _currentState = isObserved ? ObserverState.Frozen : ObserverState.Chasing;

        switch (_currentState)
        {
            case ObserverState.Frozen:
                // Membeku total saat disorot senter Normal atau UV dan masuk pandangan kamera
                ApplyGravityOnly();
                break;

            case ObserverState.Chasing:
                // Mengejar cepat saat player membelakangi, terhalang tembok, atau senter mati
                ChasePlayer(flatToPlayer);
                break;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_currentState == ObserverState.Jumpscare) return;

        if (other.CompareTag("Player") || other.GetComponentInParent<FirstPersonController>() != null)
        {
            EnterJumpscareState();
        }
    }

    private void EnterJumpscareState()
    {
        if (_currentState == ObserverState.Jumpscare) return;
        _currentState = ObserverState.Jumpscare;
        GameEvents.RaiseObserverProximityChanged(1f);
        StartCoroutine(JumpscareRoutine());
    }

    /// <summary>
    /// Mengecek 3 syarat Weeping Angel:
    /// 1) Senter player (Normal maupun UV) sedang menyala.
    /// 2) Tubuh TheObserver masuk bidang pandang kamera (Frustum AABB).
    /// 3) Garis pandang (Physics.Raycast) tidak terhalang tembok.
    /// </summary>
    private bool IsObservedByPlayer()
    {
        if (!playerController.IsAnyFlashlightOn) return false;

        Bounds bounds = bodyRenderer != null
            ? bodyRenderer.bounds
            : new Bounds(transform.position + Vector3.up * 1.0f, new Vector3(0.8f, 2.2f, 0.8f));

        Plane[] frustumPlanes = GeometryUtility.CalculateFrustumPlanes(playerCamera);
        if (!GeometryUtility.TestPlanesAABB(frustumPlanes, bounds))
        {
            return false;
        }

        Vector3 camPos = playerCamera.transform.position;
        Vector3 targetPos = eyeTarget != null ? eyeTarget.position : transform.position + Vector3.up * 1.4f;
        Vector3 dir = targetPos - camPos;
        float dist = dir.magnitude;

        if (dist < 0.05f) return true;

        if (Physics.Raycast(camPos, dir / dist, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) return true;
            if (hit.transform == playerController.transform || hit.transform.IsChildOf(playerController.transform)) return true;
            return false;
        }

        return true;
    }

    private void ChasePlayer(Vector3 flatToPlayer)
    {
        if (flatToPlayer.sqrMagnitude < 0.001f) return;

        Vector3 moveDir = flatToPlayer.normalized;

        // Hindari mentok di sekat koridor dengan proyeksi geser sejajar bidang dinding
        Vector3 chestOrigin = transform.position + Vector3.up * 0.9f;
        if (Physics.Raycast(chestOrigin, moveDir, out RaycastHit wallHit, 1.1f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (wallHit.transform != playerController.transform && !wallHit.transform.IsChildOf(playerController.transform))
            {
                Vector3 slide = Vector3.ProjectOnPlane(moveDir, wallHit.normal);
                moveDir = slide.sqrMagnitude > 0.01f ? slide.normalized : Vector3.Cross(Vector3.up, wallHit.normal).normalized;
            }
        }

        Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 12f);

        if (_controller.isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -2f;
        }
        _verticalVelocity += gravity * Time.deltaTime;

        _controller.Move((moveDir * chaseSpeed + Vector3.up * _verticalVelocity) * Time.deltaTime);
    }

    private void ApplyGravityOnly()
    {
        if (_controller.isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -2f;
        }
        _verticalVelocity += gravity * Time.deltaTime;
        _controller.Move(Vector3.up * (_verticalVelocity * Time.deltaTime));
    }

    private IEnumerator JumpscareRoutine()
    {
        Transform lookPoint = eyeTarget != null ? eyeTarget : transform;
        playerController.LockForJumpscare(lookPoint);

        Vector3 flatForward = playerController.transform.forward;
        flatForward.y = 0f;
        if (flatForward.sqrMagnitude < 0.01f) flatForward = Vector3.forward;
        flatForward.Normalize();

        _controller.enabled = false;
        transform.position = playerController.transform.position + flatForward * 1.05f;
        Vector3 lookBack = playerController.transform.position - transform.position;
        lookBack.y = 0f;
        if (lookBack.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(lookBack.normalized, Vector3.up);
        }

        if (HorrorAudioManager.Instance != null)
        {
            HorrorAudioManager.Instance.PlayJumpscareScreech();
        }

        yield return new WaitForSeconds(jumpscareDuration);

        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.TriggerGameOver();
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            UnityEngine.SceneManagement.SceneManager.LoadScene("GameOverScene");
        }
    }
}
