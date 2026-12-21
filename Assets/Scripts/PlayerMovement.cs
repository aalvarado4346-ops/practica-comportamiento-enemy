using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float gravity = -20f;

    [Header("Salto (opcional)")]
    [SerializeField] private float jumpHeight = 1.5f;

    [Header("Referencia de cámara")]
    [SerializeField] private Transform cameraTransform;

    private CharacterController controller;
    private Vector3 verticalVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void Update()
    {
        float horizontal = Input.GetAxisRaw("Horizontal"); // A/D o Flechas
        float vertical = Input.GetAxisRaw("Vertical");     // W/S o Flechas

        Vector3 moveDirection = GetCameraRelativeDirection(horizontal, vertical);

        if (moveDirection.sqrMagnitude > 0.001f)
        {
            moveDirection.Normalize();

            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );

            controller.Move(moveDirection * moveSpeed * Time.deltaTime);
        }

        HandleGravityAndJump();
    }

    private Vector3 GetCameraRelativeDirection(float horizontal, float vertical)
    {
        if (cameraTransform == null)
        {
            return new Vector3(horizontal, 0f, vertical);
        }

        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;

        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        return forward * vertical + right * horizontal;
    }

    private void HandleGravityAndJump()
    {
        if (controller.isGrounded && verticalVelocity.y < 0f)
        {
            verticalVelocity.y = -2f; // Mantiene contacto firme con el suelo
        }

        if (Input.GetButtonDown("Jump") && controller.isGrounded)
        {
            verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity.y += gravity * Time.deltaTime;
        controller.Move(verticalVelocity * Time.deltaTime);
    }
}