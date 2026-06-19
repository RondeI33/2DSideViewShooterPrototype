using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace CuteGoreShooter
{
public partial class PlayerController2D : MonoBehaviour
    {
        [Header("Movement")]
        public float moveSpeed = 6.15f;
        public float jumpVelocity = 12f;
        public float gravityScale = 3.1f;
        public Vector2 standingColliderSize = new Vector2(0.64f, 1.22f);
        public Vector2 crouchColliderSize = new Vector2(0.64f, 0.72f);
        public Vector2 standingColliderOffset = new Vector2(0f, -0.06f);
        public Vector2 crouchColliderOffset = new Vector2(0f, -0.28f);
        public Transform groundProbe;
        public Vector2 groundProbeSize = new Vector2(0.48f, 0.1f);
        public float groundedCastDistance = 0.09f;
        public float groundNormalMinY = 0.58f;
        public LayerMask groundMask;
        public LayerMask oneWayMask;

        [Header("Visual Frames")]
        public SpriteFrameAnimator spriteAnimator;
        public Sprite[] idleFrames;
        public Sprite[] runFrames;
        public Sprite[] crouchFrames;
        public Sprite[] ballFrames;
        public Sprite[] aimFrames;
        public Sprite[] jumpFrames;
        public Sprite[] slamFrames;
        public Sprite[] hitFrames;
        public Sprite[] pickupFrames;
        public Sprite[] deathFrames;

        [Header("Ground Pound / Ball")]
        public float groundPoundSpeed = 18f;
        public float groundPoundCooldown = 1.33f;
        public float bounceInputWindow = 0.38f;
        public float ballBounceHorizontal = 7.1f;
        public float ballBounceVertical = 14.2f;
        public float ballBounceStraightUp = 18f;
        public float ballWallBounce = 7f;
        public float ballSteerLockTime = 0.22f;
        public float ballRicochetMinSpeed = 11.5f;
        public float ballRicochetVerticalBoost = 3.5f;
        public float ballModeGroundExitDelay = 0.25f;
        public float ballRecoveryInvincibility = 0.35f;

        [Header("State")]
        public bool IsGrounded { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsBallMode { get; private set; }

        private Rigidbody2D rb;
        private BoxCollider2D box;
        private SpriteRenderer spriteRenderer;
        private PlayerHealth health;
        private PlayerAimController aimController;
        private Vector2 moveInput;
        private bool facingLeft;
        private float visualBaseScale = 1f;
        private float visualScaleMultiplier = 1f;
        private Vector2 visualPulseMultiplier = Vector2.one;
        private bool groundPounding;
        private bool waitingForBounce;
        private float bounceWindowExpires;
        private float nextGroundPoundTime;
        private float steerLockExpires;
        private float ballModeCanExitAfter;
        private float nextWallBounceTime;
        private float lastMoveSign = 1f;
        private bool launchedBallBounce;
        private Coroutine exitBallRoutine;
        private Coroutine visualPulseRoutine;
        private Coroutine oneShotVisualRoutine;
        private string visualState;
        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];
        private static PhysicsMaterial2D frictionlessMaterial;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            health = GetComponent<PlayerHealth>();
            aimController = GetComponent<PlayerAimController>();
            if (spriteAnimator == null)
            {
                spriteAnimator = GetComponentInChildren<SpriteFrameAnimator>();
            }
            if (spriteRenderer != null)
            {
                visualBaseScale = Mathf.Max(0.01f, Mathf.Abs(spriteRenderer.transform.localScale.x));
            }
            if (rb != null)
            {
                rb.gravityScale = gravityScale;
                rb.freezeRotation = true;
            }
            if (box != null)
            {
                box.size = standingColliderSize;
                box.offset = standingColliderOffset;
                if (frictionlessMaterial == null)
                {
                    frictionlessMaterial = new PhysicsMaterial2D("PlayerFrictionless")
                    {
                        friction = 0f,
                        bounciness = 0f
                    };
                }
                box.sharedMaterial = frictionlessMaterial;
            }
        }

        private void Start()
        {
            GameManager.Instance?.RegisterPlayer(this);
        }

        private void Update()
        {
            bool locked = GameManager.Instance != null && GameManager.Instance.GameplayInputLocked;
            moveInput = locked ? Vector2.zero : SimpleInput.Move();
            if (Mathf.Abs(moveInput.x) > 0.12f)
            {
                lastMoveSign = Mathf.Sign(moveInput.x);
            }
            IsGrounded = CheckGrounded();
            if (!locked && SimpleInput.JumpPressed())
            {
                HandleJumpPressed();
            }
            if (!locked && !IsGrounded && moveInput.y < -0.55f && !IsBallMode && Time.time >= nextGroundPoundTime)
            {
                StartGroundPound();
            }

            bool crouch = !locked && IsGrounded && moveInput.y < -0.55f && !IsBallMode;
            SetCrouching(crouch);
            ClampToCameraLeft();
            UpdateFacing();
            UpdateVisualState();
        }

        private void FixedUpdate()
        {
            IsGrounded = CheckGrounded();

            if (GameManager.Instance != null && GameManager.Instance.GameplayInputLocked)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }

            if (IsBallMode && launchedBallBounce && !groundPounding && !waitingForBounce && IsGrounded && Time.time >= ballModeCanExitAfter && rb.linearVelocity.y <= 0.1f)
            {
                ExitBallMode();
                return;
            }

            if (groundPounding)
            {
                float poundX = Mathf.Abs(moveInput.x) > 0.12f ? moveInput.x * moveSpeed * 0.55f : rb.linearVelocity.x;
                rb.linearVelocity = new Vector2(Mathf.Clamp(poundX, -3.6f, 3.6f), -groundPoundSpeed);
                if (IsGrounded && rb.linearVelocity.y <= 0.05f)
                {
                    LandGroundPound();
                }
                return;
            }

            if (Time.time < steerLockExpires)
            {
                return;
            }

            float speed = moveSpeed;
            if (IsCrouching)
            {
                speed *= 0.48f;
            }
            rb.linearVelocity = new Vector2(moveInput.x * speed, rb.linearVelocity.y);
        }

        private bool CheckGrounded()
        {
            Vector2 center = groundProbe != null ? groundProbe.position : transform.position + Vector3.down * 0.82f;
            int mask = groundMask | oneWayMask;
            int hitCount = Physics2D.BoxCastNonAlloc(center + Vector2.up * 0.03f, groundProbeSize, 0f, Vector2.down, groundHits, Mathf.Max(0.02f, groundedCastDistance), mask);
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = groundHits[i];
                if (hit.collider == null || hit.collider == box || hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }
                if (hit.normal.y >= groundNormalMinY)
                {
                    return true;
                }
            }
            return false;
        }

        private void HandleJumpPressed()
        {
            if (waitingForBounce && Time.time <= bounceWindowExpires)
            {
                PerformBallBounce();
                return;
            }

            if (IsGrounded && moveInput.y < -0.55f)
            {
                StartCoroutine(DropThroughOneWay());
                return;
            }

            if (IsGrounded && !IsBallMode)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpVelocity);
                AudioManager.Instance?.Play("jump", 1f, 0.04f);
            }
        }

        private IEnumerator DropThroughOneWay()
        {
            int playerLayer = gameObject.layer;
            int platformLayer = LayerMaskToLayer(oneWayMask);
            if (platformLayer >= 0)
            {
                Physics2D.IgnoreLayerCollision(playerLayer, platformLayer, true);
                AudioManager.Instance?.Play("crouch");
                yield return new WaitForSeconds(0.28f);
                Physics2D.IgnoreLayerCollision(playerLayer, platformLayer, false);
            }
        }

        private static int LayerMaskToLayer(LayerMask mask)
        {
            int value = mask.value;
            if (value == 0)
            {
                return -1;
            }
            for (int i = 0; i < 32; i++)
            {
                if ((value & (1 << i)) != 0)
                {
                    return i;
                }
            }
            return -1;
        }

        private void SetCrouching(bool crouching)
        {
            if (IsCrouching == crouching || box == null)
            {
                return;
            }
            IsCrouching = crouching;
            box.size = crouching ? crouchColliderSize : standingColliderSize;
            box.offset = crouching ? crouchColliderOffset : standingColliderOffset;
            AudioManager.Instance?.Play("crouch", 0.45f);
        }

        private void StartGroundPound()
        {
            IsBallMode = true;
            groundPounding = true;
            waitingForBounce = false;
            nextGroundPoundTime = Time.time + groundPoundCooldown;
            health?.SetExternalInvincible(true);
            launchedBallBounce = false;
            float poundX = Mathf.Abs(moveInput.x) > 0.12f ? moveInput.x * moveSpeed * 0.55f : rb.linearVelocity.x;
            rb.linearVelocity = new Vector2(Mathf.Clamp(poundX, -3.6f, 3.6f), -groundPoundSpeed);
            if (spriteRenderer != null)
            {
                SetVisualScaleMultiplier(0.85f);
            }
            SetVisualState("ball", ballFrames, 9f);
            AudioManager.Instance?.Play("ground_pound");
        }

        private void LandGroundPound()
        {
            groundPounding = false;
            waitingForBounce = true;
            bounceWindowExpires = Time.time + bounceInputWindow;
            rb.linearVelocity = new Vector2(Mathf.Clamp(rb.linearVelocity.x, -ballBounceHorizontal, ballBounceHorizontal), 0f);
            GameManager.Instance?.screenShake?.Shake(0.18f, 0.12f);
            HitStopController.Instance?.Stop(0.04f);
            AudioManager.Instance?.Play("land");
            if (SimpleInput.JumpHeld())
            {
                PerformBallBounce();
                return;
            }
            if (exitBallRoutine != null)
            {
                StopCoroutine(exitBallRoutine);
            }
            exitBallRoutine = StartCoroutine(ExitBallIfNoBounce());
        }

        private IEnumerator ExitBallIfNoBounce()
        {
            yield return new WaitForSeconds(bounceInputWindow + 0.08f);
            if (waitingForBounce)
            {
                ExitBallMode();
            }
        }

        private void PerformBallBounce()
        {
            waitingForBounce = false;
            Vector2 input = SimpleInput.Move();
            if (input.sqrMagnitude < 0.05f)
            {
                input = moveInput;
            }

            float inheritedX = Mathf.Clamp(rb.linearVelocity.x, -ballBounceHorizontal, ballBounceHorizontal);
            float launchX = Mathf.Abs(inheritedX) > 0.25f ? inheritedX : 0f;
            if (Mathf.Abs(input.x) > 0.25f)
            {
                launchX = Mathf.Sign(input.x) * ballBounceHorizontal;
            }
            else if (input.y > 0.55f)
            {
                launchX *= 0.45f;
            }

            float launchY = input.y > 0.55f && Mathf.Abs(input.x) < 0.25f ? ballBounceStraightUp : ballBounceVertical;
            Vector2 launch = new Vector2(launchX, launchY);
            rb.linearVelocity = launch;
            launchedBallBounce = true;
            ballModeCanExitAfter = Time.time + ballModeGroundExitDelay;
            steerLockExpires = Time.time + ballSteerLockTime;
            AudioManager.Instance?.Play("ball_bounce");
            GameManager.Instance?.screenShake?.Shake(0.12f, 0.08f);
            if (exitBallRoutine != null)
            {
                StopCoroutine(exitBallRoutine);
                exitBallRoutine = null;
            }
        }

        private void ExitBallMode()
        {
            IsBallMode = false;
            groundPounding = false;
            waitingForBounce = false;
            launchedBallBounce = false;
            nextWallBounceTime = 0f;
            if (spriteRenderer != null)
            {
                SetVisualScaleMultiplier(1f);
            }
            visualState = "";
            UpdateVisualState();
            health?.SetExternalInvincibleFor(ballRecoveryInvincibility);
        }

        private void UpdateVisualState()
        {
            if (IsBallMode)
            {
                SetVisualState(groundPounding && slamFrames != null && slamFrames.Length > 0 ? "slam" : "ball", groundPounding && slamFrames != null && slamFrames.Length > 0 ? slamFrames : ballFrames, 9f);
            }
            else if (!IsGrounded && jumpFrames != null && jumpFrames.Length > 0)
            {
                SetVisualState("jump", jumpFrames, 7f);
            }
            else if (IsCrouching)
            {
                SetVisualState("crouch", crouchFrames, 4f);
            }
            else if (Mathf.Abs(moveInput.x) > 0.1f)
            {
                SetVisualState("run", runFrames, 10f);
            }
            else if (ShouldUseAimPose(out Vector2 aim))
            {
                SetAimVisualState(aim);
            }
            else
            {
                SetVisualState("idle", idleFrames, 5.5f);
            }
        }

        private bool ShouldUseAimPose(out Vector2 aim)
        {
            aim = aimController != null ? aimController.CurrentAimDirection : Vector2.zero;
            if (aimFrames == null || aimFrames.Length == 0 || aim.sqrMagnitude < 0.05f)
            {
                return false;
            }

            bool freeAim = SettingsManager.Ensure().aimMode == AimMode.FreeAim;
            return freeAim && Mathf.Abs(moveInput.x) <= 0.1f;
        }

        private void SetAimVisualState(Vector2 aim)
        {
            int index = SelectAimFrameIndex(aim);
            if (index < 0 || index >= aimFrames.Length || aimFrames[index] == null)
            {
                SetVisualState("idle", idleFrames, 5.5f);
                return;
            }

            string state = "aim_" + index;
            if (spriteAnimator == null || visualState == state)
            {
                return;
            }

            visualState = state;
            spriteAnimator.framesPerSecond = 0f;
            spriteAnimator.SetFrames(new[] { aimFrames[index] }, true);
        }

        private int SelectAimFrameIndex(Vector2 aim)
        {
            Vector2 normalized = aim.sqrMagnitude > 0.01f ? aim.normalized : Vector2.right;
            float absY = Mathf.Abs(normalized.y);
            if (normalized.y > 0.62f)
            {
                return Mathf.Abs(normalized.x) < 0.24f ? 14 : 2;
            }
            if (normalized.y < -0.45f)
            {
                return Mathf.Abs(normalized.x) < 0.24f ? 8 : 16;
            }
            return 0;
        }

        private void UpdateFacing()
        {
            Vector2 aim = aimController != null ? aimController.CurrentAimDirection : Vector2.zero;
            if (aim.sqrMagnitude > 0.05f && Mathf.Abs(aim.x) > 0.14f)
            {
                facingLeft = aim.x < 0f;
            }
            else if (Mathf.Abs(moveInput.x) > 0.08f)
            {
                facingLeft = moveInput.x < 0f;
            }
            ApplyFacingScale();
        }

        private void SetVisualScaleMultiplier(float multiplier)
        {
            visualScaleMultiplier = multiplier;
            ApplyFacingScale();
        }

        public void PulseVisual(Vector2 multiplier, float duration)
        {
            if (spriteRenderer == null)
            {
                return;
            }
            if (visualPulseRoutine != null)
            {
                StopCoroutine(visualPulseRoutine);
            }
            visualPulseRoutine = StartCoroutine(VisualPulseRoutine(multiplier, duration));
        }

        private IEnumerator VisualPulseRoutine(Vector2 multiplier, float duration)
        {
            float safeDuration = Mathf.Max(0.02f, duration);
            float timer = 0f;
            while (timer < safeDuration)
            {
                timer += Time.deltaTime;
                float t = Mathf.Clamp01(timer / safeDuration);
                visualPulseMultiplier = Vector2.Lerp(multiplier, Vector2.one, t);
                ApplyFacingScale();
                yield return null;
            }
            visualPulseMultiplier = Vector2.one;
            ApplyFacingScale();
            visualPulseRoutine = null;
        }

        private void ApplyFacingScale()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            float x = visualBaseScale * visualScaleMultiplier * visualPulseMultiplier.x * (facingLeft ? -1f : 1f);
            float y = visualBaseScale * visualScaleMultiplier * visualPulseMultiplier.y;
            spriteRenderer.transform.localScale = new Vector3(x, y, 1f);
        }

        private void SetVisualState(string state, Sprite[] frames, float framesPerSecond)
        {
            if (spriteAnimator == null || frames == null || frames.Length == 0 || visualState == state)
            {
                return;
            }

            visualState = state;
            spriteAnimator.framesPerSecond = framesPerSecond;
            spriteAnimator.SetFrames(frames, true);
        }

        public void PlayHitVisual()
        {
            PlayOneShotVisual(hitFrames, 12f);
        }

        public void PlayPickupVisual()
        {
            PlayOneShotVisual(pickupFrames, 11f);
        }

        public void PlayDeathVisual()
        {
            PlayOneShotVisual(deathFrames, 9f, false);
        }

        private void PlayOneShotVisual(Sprite[] frames, float framesPerSecond, bool restoreState = true)
        {
            if (spriteRenderer == null || frames == null || frames.Length == 0)
            {
                return;
            }
            if (oneShotVisualRoutine != null)
            {
                StopCoroutine(oneShotVisualRoutine);
            }
            oneShotVisualRoutine = StartCoroutine(OneShotVisualRoutine(frames, framesPerSecond, restoreState));
        }

        private IEnumerator OneShotVisualRoutine(Sprite[] frames, float framesPerSecond, bool restoreState)
        {
            if (spriteAnimator != null)
            {
                spriteAnimator.framesPerSecond = 0f;
            }
            float delay = 1f / Mathf.Max(1f, framesPerSecond);
            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] != null)
                {
                    spriteRenderer.sprite = frames[i];
                }
                yield return new WaitForSeconds(delay);
            }
            if (restoreState)
            {
                visualState = "";
                UpdateVisualState();
            }
            oneShotVisualRoutine = null;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            HandleBallCollision(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            HandleBallCollision(collision);
        }

        private void HandleBallCollision(Collision2D collision)
        {
            if (!IsBallMode)
            {
                return;
            }

            EnemyBase enemy = collision.collider.GetComponentInParent<EnemyBase>();
            if (enemy != null)
            {
                enemy.BallKill(transform.position);
                BounceAwayFrom(collision.GetContact(0).point);
                return;
            }

            BossController boss = collision.collider.GetComponentInParent<BossController>();
            if (boss != null)
            {
                BounceAwayFrom(boss.transform.position);
                AudioManager.Instance?.Play("ball_bounce");
                return;
            }

            for (int i = 0; i < collision.contactCount; i++)
            {
                ContactPoint2D contact = collision.GetContact(i);
                if (Mathf.Abs(contact.normal.x) > 0.45f)
                {
                    RicochetFromWall(contact.normal, contact.point);
                    return;
                }
            }
        }

        private void BounceAwayFrom(Vector2 point)
        {
            Vector2 dir = ((Vector2)transform.position - point).normalized;
            if (dir == Vector2.zero)
            {
                dir = new Vector2(lastMoveSign, 0.75f).normalized;
            }
            float speed = Mathf.Max(rb.linearVelocity.magnitude, ballRicochetMinSpeed);
            rb.linearVelocity = new Vector2(Mathf.Sign(dir.x) * Mathf.Max(ballWallBounce, speed * 0.55f), ballBounceVertical);
            launchedBallBounce = true;
            ballModeCanExitAfter = Time.time + ballModeGroundExitDelay;
            steerLockExpires = Mathf.Max(steerLockExpires, Time.time + 0.12f);
        }

        private void RicochetFromWall(Vector2 normal, Vector2 point)
        {
            if (Time.time < nextWallBounceTime)
            {
                return;
            }

            Vector2 velocity = rb.linearVelocity;
            if (velocity.sqrMagnitude < 0.04f)
            {
                velocity = new Vector2(lastMoveSign * ballRicochetMinSpeed, ballRicochetVerticalBoost);
            }

            float speed = Mathf.Max(velocity.magnitude, ballRicochetMinSpeed);
            Vector2 reflected = Vector2.Reflect(velocity, normal).normalized * speed;
            if (Mathf.Abs(reflected.x) < ballWallBounce * 0.7f)
            {
                reflected.x = Mathf.Sign(normal.x) * ballWallBounce;
            }
            if (reflected.y < ballRicochetVerticalBoost)
            {
                reflected.y = ballRicochetVerticalBoost;
            }

            rb.linearVelocity = reflected;
            launchedBallBounce = true;
            ballModeCanExitAfter = Time.time + ballModeGroundExitDelay;
            nextWallBounceTime = Time.time + 0.12f;
            steerLockExpires = Mathf.Max(steerLockExpires, Time.time + 0.12f);
            AudioManager.Instance?.Play("ball_bounce", 0.85f, 0.04f);
            GameManager.Instance?.screenShake?.Shake(0.08f, 0.05f);
        }

        private void ClampToCameraLeft()
        {
            ForwardCameraController cam = ForwardCameraController.Instance;
            if (cam == null)
            {
                return;
            }
            float minX = cam.LeftPlayerClampX;
            if (transform.position.x < minX)
            {
                transform.position = new Vector3(minX, transform.position.y, transform.position.z);
                if (rb.linearVelocity.x < 0f)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Vector2 center = groundProbe != null ? groundProbe.position : transform.position + Vector3.down * 0.82f;
            Gizmos.DrawWireCube(center, groundProbeSize);
        }
    }
}
