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
        Dormant,
        Frozen,
        Chasing,
        Jumpscare
    }

    [Header("Referensi Player & Visual")]
    [SerializeField] private FirstPersonController playerController;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform eyeTarget;
    [SerializeField] private Renderer bodyRenderer;
    [SerializeField] private Animator modelAnimator;

    [Header("Pengaturan Gerakan & Eskalasi Kecepatan")]
    [SerializeField] private float chaseSpeed = 3.8f;
    [SerializeField] private float speedAt0Fuses = 3.8f;
    [SerializeField] private float speedAt1Fuse = 4.4f;
    [SerializeField] private float speedAt2Fuses = 5.0f;
    [SerializeField] private float speedAt3Fuses = 5.5f;
    [SerializeField] private float gravity = -19.62f;
    [SerializeField] private float catchDistance = 1.3f;
    [SerializeField] private float dangerMaxDistance = 12.0f;
    [SerializeField] private float dangerMinDistance = 1.5f;
    [SerializeField] private float jumpscareDuration = 2.5f;
    [SerializeField] private float jumpscareDistance = 1.8f;
    [SerializeField] private float jumpscareHeightOffset = 0f;

    private static readonly int ScreamTriggerHash = Animator.StringToHash("Scream");

    private CharacterController _controller;
    private ObserverState _currentState = ObserverState.Dormant;
    private float _verticalVelocity;

    public ObserverState CurrentState => _currentState;
    public float CurrentChaseSpeed => chaseSpeed;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        ResolveAnimator();
    }

    private void OnEnable()
    {
        // Mulai dalam state Dormant agar player bisa eksplorasi awal dengan tenang sebelum sekring ke-1 diambil
        _currentState = ObserverState.Dormant;
        chaseSpeed = speedAt0Fuses;
        ResolveAnimator();
        SetAnimatorSpeed(0f);
        if (modelAnimator != null)
        {
            modelAnimator.ResetTrigger(ScreamTriggerHash);
        }

        GameEvents.RaiseObserverProximityChanged(0f);

        GameEvents.OnObserverAwakened += HandleObserverAwakened;
        GameEvents.OnFuseInstalled += HandleFuseInstalled;
    }

    private void OnDisable()
    {
        GameEvents.OnObserverAwakened -= HandleObserverAwakened;
        GameEvents.OnFuseInstalled -= HandleFuseInstalled;

        // Pastikan efek bahaya (Vignette/Chromatic/Heartbeat) kembali ke 0 saat scene ditutup/reload
        GameEvents.RaiseObserverProximityChanged(0f);
        if (HorrorAudioManager.Instance != null)
        {
            HorrorAudioManager.Instance.SetHeartbeatIntensity(0f);
        }
    }

    private void ResolveAnimator()
    {
        // Otomatis cari Animator aktif di child (mengabaikan WilliamAftonModel yang nonaktif)
        if (modelAnimator == null)
        {
            modelAnimator = GetComponentInChildren<Animator>();
        }
    }

    private void SetAnimatorSpeed(float speed)
    {
        if (modelAnimator != null && !Mathf.Approximately(modelAnimator.speed, speed))
        {
            modelAnimator.speed = speed;
        }
    }

    private void HandleObserverAwakened()
    {
        if (_currentState == ObserverState.Dormant)
        {
            _currentState = ObserverState.Frozen;
            SetAnimatorSpeed(0f);
            Debug.Log($"[ObserverAI] The Observer TERBANGUN! Mulai memburu dengan chaseSpeed={chaseSpeed:F1}");
        }
    }

    private void HandleFuseInstalled(int installedCount, int requiredCount)
    {
        chaseSpeed = installedCount switch
        {
            <= 0 => speedAt0Fuses,
            1 => speedAt1Fuse,
            2 => speedAt2Fuses,
            _ => speedAt3Fuses
        };
        Debug.Log($"[ObserverAI] Eskalasi sekring ({installedCount}/{requiredCount}) -> chaseSpeed={chaseSpeed:F1}");
    }

    private void Update()
    {
        if (_currentState == ObserverState.Jumpscare || playerController == null || playerCamera == null)
        {
            return;
        }

        // Selama Dormant (sebelum sekring ke-1 diambil), The Observer diam total & tidak memancarkan danger
        if (_currentState == ObserverState.Dormant)
        {
            ApplyGravityOnly();
            SetAnimatorSpeed(0f);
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
                // Membeku total beserta frame animasinya saat disorot senter Normal atau UV
                ApplyGravityOnly();
                SetAnimatorSpeed(0f);
                break;

            case ObserverState.Chasing:
                // Mengejar & melanjutkan animasi lari saat tidak diamati
                SetAnimatorSpeed(1f);
                ChasePlayer(flatToPlayer);
                break;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_currentState == ObserverState.Jumpscare || _currentState == ObserverState.Dormant) return;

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

        ResolveAnimator();
        if (modelAnimator != null)
        {
            // Wajib hidupkan kembali speed ke 1 supaya tidak ikut beku kalau ketangkep saat kena senter
            modelAnimator.speed = 1f;
            modelAnimator.ResetTrigger(ScreamTriggerHash);
            modelAnimator.SetTrigger(ScreamTriggerHash);
        }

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
        Vector3 flatForward = playerController.transform.forward;
        flatForward.y = 0f;
        if (flatForward.sqrMagnitude < 0.01f) flatForward = Vector3.forward;
        flatForward.Normalize();

        _controller.enabled = false;

        // Pertahankan ketinggian lantai TheObserver (jangan ikut Y pusat kapsul Player)
        Vector3 targetPos = playerController.transform.position + flatForward * jumpscareDistance;
        targetPos.y = transform.position.y + jumpscareHeightOffset;
        transform.position = targetPos;

        Vector3 lookBack = playerController.transform.position - transform.position;
        lookBack.y = 0f;
        if (lookBack.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(lookBack.normalized, Vector3.up);
        }

        // Kunci kamera SETELAH posisi TheObserver selesai dipindah
        Transform lookPoint = eyeTarget != null ? eyeTarget : transform;
        playerController.LockForJumpscare(lookPoint);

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