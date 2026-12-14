using System.Collections;
using UnityEngine;

/// <summary>
/// AI "The Observer" (Subjek 09) bergaya Weeping Angel tanpa package NavMesh eksternal.
/// Menggunakan CharacterController + GeometryUtility.CalculateFrustumPlanes + Physics.Raycast.
/// - Jika terlihat kamera + tidak terhalang tembok + senter Player menyala -> membeku total.
/// - Jika Player membelakangi atau mematikan senter -> bergerak cepat mengejar Player.
/// - Jika jarak < 1.3m atau menyentuh trigger -> jalankan Coroutine Jumpscare lalu GameOverScene.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class ObserverAI : MonoBehaviour
{
    [Header("Referensi Player & Visual")]
    [SerializeField] private FirstPersonController playerController;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform eyeTarget;
    [SerializeField] private Renderer bodyRenderer;

    [Header("Pengaturan Gerakan & Deteksi")]
    [SerializeField] private float chaseSpeed = 5.4f;
    [SerializeField] private float gravity = -19.62f;
    [SerializeField] private float catchDistance = 1.3f;
    [SerializeField] private float heartbeatRange = 14.0f;
    [SerializeField] private float jumpscareDuration = 0.8f;

    private CharacterController _controller;
    private float _verticalVelocity;
    private bool _isJumpscareActive;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        if (_isJumpscareActive || playerController == null || playerCamera == null) return;

        Vector3 playerPos = playerController.transform.position;
        Vector3 toPlayer = playerPos - transform.position;
        Vector3 flatToPlayer = new Vector3(toPlayer.x, 0f, toPlayer.z);
        float distance = flatToPlayer.magnitude;

        // Perbarui detak jantung berdasarkan kedekatan The Observer
        if (HorrorAudioManager.Instance != null)
        {
            float threat = 1f - Mathf.Clamp01((distance - catchDistance) / Mathf.Max(0.1f, heartbeatRange - catchDistance));
            HorrorAudioManager.Instance.SetHeartbeatIntensity(threat);
        }

        // Cek jarak tangkap
        if (distance < catchDistance)
        {
            StartCoroutine(JumpscareRoutine());
            return;
        }

        // Cek apakah The Observer sedang dilihat + tidak terhalang tembok + senter Player menyala
        bool isObserved = IsObservedByPlayer();

        if (isObserved)
        {
            // Membeku total di tempat!
            ApplyGravityOnly();
        }
        else
        {
            // Bergerak cepat mengejar Player dan hadapkan ke Player
            ChasePlayer(flatToPlayer);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_isJumpscareActive) return;

        if (other.CompareTag("Player") || other.GetComponentInParent<FirstPersonController>() != null)
        {
            StartCoroutine(JumpscareRoutine());
        }
    }

    private bool IsObservedByPlayer()
    {
        // 1. Senter Player harus menyala
        if (!playerController.IsFlashlightOn) return false;

        // 2. Cek bidang pandang kamera (Frustum AABB)
        Bounds bounds = bodyRenderer != null
            ? bodyRenderer.bounds
            : new Bounds(transform.position + Vector3.up * 1.0f, new Vector3(0.8f, 2.2f, 0.8f));

        Plane[] frustumPlanes = GeometryUtility.CalculateFrustumPlanes(playerCamera);
        if (!GeometryUtility.TestPlanesAABB(frustumPlanes, bounds))
        {
            return false;
        }

        // 3. Cek Line of Sight via Physics.Raycast (tidak terhalang tembok)
        Vector3 camPos = playerCamera.transform.position;
        Vector3 targetPos = eyeTarget != null ? eyeTarget.position : transform.position + Vector3.up * 1.4f;
        Vector3 dir = targetPos - camPos;
        float dist = dir.magnitude;

        if (dist < 0.05f) return true;

        if (Physics.Raycast(camPos, dir / dist, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) return true;
            if (hit.transform == playerController.transform || hit.transform.IsChildOf(playerController.transform)) return true;
            return false; // Terhalang tembok atau sekat
        }

        return true;
    }

    private void ChasePlayer(Vector3 flatToPlayer)
    {
        if (flatToPlayer.sqrMagnitude < 0.001f) return;

        Vector3 moveDir = flatToPlayer.normalized;

        // Hindari mentok di sekat koridor dengan cek rintangan pendek di depan
        Vector3 chestOrigin = transform.position + Vector3.up * 0.9f;
        if (Physics.Raycast(chestOrigin, moveDir, out RaycastHit wallHit, 1.1f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (wallHit.transform != playerController.transform && !wallHit.transform.IsChildOf(playerController.transform))
            {
                // Geser sejajar permukaan tembok ke arah ujung sekat yang mengarah ke Player
                Vector3 slide = Vector3.ProjectOnPlane(moveDir, wallHit.normal);
                if (slide.sqrMagnitude > 0.01f)
                {
                    moveDir = slide.normalized;
                }
                else
                {
                    moveDir = Vector3.Cross(Vector3.up, wallHit.normal).normalized;
                }
            }
        }

        // Hadapkan The Observer ke arah gerak/Player
        Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 12f);

        if (_controller.isGrounded && _verticalVelocity < 0f)
        {
            _verticalVelocity = -2f;
        }
        _verticalVelocity += gravity * Time.deltaTime;

        Vector3 motion = moveDir * chaseSpeed + Vector3.up * _verticalVelocity;
        _controller.Move(motion * Time.deltaTime);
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
        _isJumpscareActive = true;

        // Kunci kontrol player & paksa kamera menoleh ke wajah musuh
        Transform lookPoint = eyeTarget != null ? eyeTarget : transform;
        playerController.LockForJumpscare(lookPoint);

        // Posisikan The Observer tepat di depan kamera Player agar wajah & matanya terlihat jelas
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

        // Putar suara JumpscareScreech selama 0.8 detik
        if (HorrorAudioManager.Instance != null)
        {
            HorrorAudioManager.Instance.PlayJumpscareScreech();
        }

        yield return new WaitForSeconds(jumpscareDuration);

        // Pindah ke GameOverScene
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
