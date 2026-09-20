using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

public class NonVRPlayerController : MonoBehaviour
{
    [SerializeField] private CharacterController controller;
    [SerializeField] private Transform headTransform;

    [SerializeField] private InputActionReference moveInput;
    [SerializeField] private InputActionReference lookInput;

    // VR References
    [SerializeField] private TrackedPoseDriver cameraPoseDriver;
    [SerializeField] private GameObject leftHandObject;
    [SerializeField] private GameObject rightHandObject;

    public float movementSpeed = 1;
    public float sensitivity = 1;

    private void Awake()
    {
        if (XRSettings.enabled)
            enabled = false;

        cameraPoseDriver.enabled = false;
        leftHandObject.SetActive(false);
        rightHandObject.SetActive(false);
    }

    private void OnEnable()
    {
        lookInput.action.performed += OnLook;

        Cursor.lockState = CursorLockMode.Locked;
    }

    private void OnDisable()
    {
        lookInput.action.performed -= OnLook;

        Cursor.lockState = CursorLockMode.None;
    }

    private void Update()
    {
        var movement = moveInput.action.ReadValue<Vector2>() * (Time.deltaTime * movementSpeed);

        controller.Move(transform.rotation * new Vector3(movement.x, 0, movement.y));
    }

    private float lookUp;

    private void OnLook(InputAction.CallbackContext ctx)
    {
        var value = ctx.ReadValue<Vector2>() * Time.deltaTime * sensitivity;

        var xRot = value.x;
        var yRot = value.y;

        transform.localEulerAngles += Vector3.up * xRot;
        lookUp -= yRot;
        lookUp = Mathf.Clamp(lookUp, -80, 90);

        headTransform.localEulerAngles = new Vector3(lookUp, 0, 0);
    }
}
