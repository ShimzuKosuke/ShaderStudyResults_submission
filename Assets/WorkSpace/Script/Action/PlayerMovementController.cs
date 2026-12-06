using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// InputSystem.actions から Move / Jump を取得し、
/// CharacterController で移動・ジャンプ・重力を適用するシンプルな制御クラスです。
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerMovementController : MonoBehaviour
{
    [Header("移動設定")]
    [SerializeField] private float moveSpeed = 5.0f;
    [SerializeField] private float turnSpeed = 10.0f;
    [SerializeField] private float acceleration = 12.0f;
    [SerializeField] private float deceleration = 16.0f;

    [Header("ジャンプ/重力設定")]
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float gravity = -9.81f;

    [Header("入力 Action 名")]
    [SerializeField] private string actionNameMove = "Move";
    [SerializeField] private string actionNameJump = "Jump";

    [Header("移動基準（未設定時は自身Transform）")]
    [SerializeField] private Transform viewTransform;

    [Header("Animator 連携")]
    [SerializeField] private Animator animator;
    [SerializeField] private string animParamInput = "Input";
    [SerializeField] private string animParamMoveInput = "MoveInput";
    [SerializeField] private string animParamIsGrounded = "IsGrounded";
    [SerializeField] private string animParamJump = "Jump";
    [SerializeField] private float animDampTime = 0.1f;

    private CharacterController _characterController;
    private InputAction _moveAction;
    private InputAction _jumpAction;

    private Vector3 _velocity;
    private Vector3 _currentHorizontalVelocity;
    private bool _isGrounded;

    private float _currentMoveInput;
    private float _moveInputVelocity;

    private bool isJumping = false;
    private bool inputJumpPressed = false;

    /// <summary>
    /// コンポーネント取得と InputAction の参照解決を行います。
    /// </summary>
    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
        ResolveActions();
    }

    /// <summary>
    /// アクティブ化時に InputAction を有効化します。
    /// </summary>
    private void OnEnable()
    {
        if (_moveAction != null && !_moveAction.enabled)
        {
            _moveAction.Enable();
        }

        if (_jumpAction != null && !_jumpAction.enabled)
        {
            _jumpAction.Enable();
        }
    }

    /// <summary>
    /// 非アクティブ化時に InputAction を無効化します。
    /// </summary>
    private void OnDisable()
    {
        if (_moveAction != null && _moveAction.enabled)
        {
            _moveAction.Disable();
        }

        if (_jumpAction != null && _jumpAction.enabled)
        {
            _jumpAction.Disable();
        }
    }

    /// <summary>
    /// 毎フレームの入力処理、重力計算、移動、Animator 更新を実行します。
    /// </summary>
    private void Update()
    {
        UpdateGrounded();
        ApplyJumpAndGravity();
        Move();
        UpdateGrounded();
        UpdateAnimator();
        if(_isGrounded && isJumping)
        {
            animator.speed = 1f;
            isJumping = false;
        }
    }

    /// <summary>
    /// Default Actions から Move / Jump の InputAction を取得します。
    /// </summary>
    private void ResolveActions()
    {
        if (InputSystem.actions == null)
        {
            Debug.LogError("[PlayerMovementController] InputSystem.actions が null です。Default Actions を設定してください。");
            return;
        }

        _moveAction = InputSystem.actions.FindAction(actionNameMove);
        _jumpAction = InputSystem.actions.FindAction(actionNameJump);

        if (_moveAction == null)
        {
            Debug.LogError($"[PlayerMovementController] Action '{actionNameMove}' が見つかりません。");
        }

        if (_jumpAction == null)
        {
            Debug.LogError($"[PlayerMovementController] Action '{actionNameJump}' が見つかりません。");
        }
    }

    /// <summary>
    /// CharacterController の接地状態を更新します。
    /// </summary>
    private void UpdateGrounded()
    {
        _isGrounded = _characterController.isGrounded;
    }

    /// <summary>
    /// ジャンプ入力と重力を縦速度に反映します。
    /// </summary>
    private void ApplyJumpAndGravity()
    {
        if (_isGrounded && _velocity.y < 0f)
        {
            _velocity.y = -2f;
        }

        bool jumpPressed = _jumpAction != null && _jumpAction.WasPressedThisFrame();
        if (jumpPressed && _isGrounded && !inputJumpPressed)
        {
            //_velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            inputJumpPressed = true;

            if (animator != null)
            {
                animator.SetTrigger(animParamJump);
            }
        }

        _velocity.y += gravity * Time.deltaTime;
    }

    /// <summary>
    /// ジャンプ処理の開始(アニメーションで踏み込み後に呼ぶためにイベントで呼び出す想定)
    /// </summary>
    public void JumpStart()
    {
        isJumping = true;
        inputJumpPressed = false;
        _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
    }

    public void StopAnimation()
    {
        animator.speed = 0f;
    }

    /// <summary>
    /// Move 入力と縦速度を合成し、CharacterController を移動させます。
    /// </summary>
    private void Move()
    {
        Vector2 input = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;

        GetMoveBasis(out Vector3 forward, out Vector3 right);
        Vector3 moveDirection = right * input.x + forward * input.y;
        Vector3 clampedMoveDirection = Vector3.ClampMagnitude(moveDirection, 1f);
        Vector3 targetHorizontalVelocity = clampedMoveDirection * moveSpeed;
        Vector3 vertical = Vector3.up * _velocity.y;

        if (clampedMoveDirection.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(clampedMoveDirection.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                turnSpeed * Time.deltaTime);
        }

        float speedChangeRate = clampedMoveDirection.sqrMagnitude > 0.0001f ? acceleration : deceleration;
        _currentHorizontalVelocity = Vector3.MoveTowards(
            _currentHorizontalVelocity,
            targetHorizontalVelocity,
            Mathf.Max(0f, speedChangeRate) * Time.deltaTime);

        Vector3 motion = (_currentHorizontalVelocity + vertical) * Time.deltaTime;
        _characterController.Move(motion);

        float targetMoveInput = moveSpeed > 0f
            ? Mathf.Clamp01(_currentHorizontalVelocity.magnitude / moveSpeed)
            : 0f;

        _currentMoveInput = Mathf.SmoothDamp(
            _currentMoveInput,
            targetMoveInput,
            ref _moveInputVelocity,
            animDampTime);
    }

    /// <summary>
    /// 移動計算に使う前方/右方向ベクトルを取得します。
    /// </summary>
    /// <param name="forward">水平化済みの前方ベクトル</param>
    /// <param name="right">水平化済みの右方向ベクトル</param>
    private void GetMoveBasis(out Vector3 forward, out Vector3 right)
    {
        Transform basis = viewTransform;
        if (basis == null && Camera.main != null)
        {
            basis = Camera.main.transform;
        }

        if (basis == null)
        {
            basis = transform;
        }

        forward = basis.forward;
        right = basis.right;

        forward.y = 0f;
        right.y = 0f;

        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = transform.forward;
            forward.y = 0f;
        }

        if (right.sqrMagnitude < 0.0001f)
        {
            right = transform.right;
            right.y = 0f;
        }

        forward.Normalize();
        right.Normalize();
    }

    /// <summary>
    /// Animator パラメーターへ現在状態を反映します。
    /// </summary>
    private void UpdateAnimator()
    {
        if (animator == null)
        {
            return;
        }

        animator.SetBool(animParamInput, _moveAction.IsPressed());
        animator.SetFloat(animParamMoveInput, _currentMoveInput);
        animator.SetBool(animParamIsGrounded, _isGrounded);
    }
}
