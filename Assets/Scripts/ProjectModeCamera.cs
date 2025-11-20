using UnityEngine;
using System.Collections.Generic;
using UnityEngine.EventSystems;
public class ProjectModeCamera : MonoBehaviour
{
    public static ProjectModeCamera Instance { get; private set; }

    #region FIELDS SERIALIZED
    [SerializeField] private float zoomExtentsCameraDistance = 1.0f; // Distance factor for zoom extents.
    [SerializeField] private float orthographicSizePadding = 1.5f; // Padding for orthographic size to ensure the object fits in view.
    [SerializeField] private float orthographicZoomSpeed = 10f; // Zoom speed for orthographic mode.
    [SerializeField] private float perspectiveZoomSpeed = 10f; // Zoom speed for perspective mode.
    [SerializeField] private float orthographicPanSpeed = 0.5f; // Panning speed for orthographic mode.
    [SerializeField] private float perspectivePanSpeed = 10f; // Panning speed for perspective mode.
    [SerializeField] private KeyCode panKey = KeyCode.Mouse2; // Key to activate panning mode.
    [SerializeField] private float rotationSpeed = 5f; // Speed of camera rotation.
    [SerializeField] private float freeMoveSpeed = 10f; // Speed of free camera movement.
    [SerializeField] private KeyCode orbitKey = KeyCode.Mouse1; // Key to activate free move mode.
    #endregion

    #region FIELDS
    private Camera _camera; // Reference to the Camera component.
    private CameraView _currentView = CameraView.Perspective; // The current camera view.
    private Dictionary<CameraView, CameraSettings> _viewSettings = new Dictionary<CameraView, CameraSettings>(); // Dictionary to store camera view settings.
    private Vector3 lastMousePosition; // Stores the last position of the mouse for camera manipulation.
    private bool isPanning = false; // Flag to check if panning is active.
    private bool isFreeMoving = false; // Flag to check if free movement is active.
    private bool isPanToggleActive = false;
    #endregion

    #region UNITY FUNCTIONS
    private void Awake()
    {
        Instance = this;
    }
    private void Start()
    {
        if (_camera == null)
        {
            _camera = GetComponent<Camera>();
            if (_camera == null)
            {
                Debug.LogWarning("No Camera component found on this GameObject.");
            }
        }

        SaveViewSettings();
    }

    /// <summary>
    /// Handles input for camera manipulation (zoom, pan, rotate, free move).
    /// </summary>
    private void Update()
    {
        if (Input.GetKey(panKey) || isPanToggleActive)
        {
            HandlePan();
            SaveViewSettings();
        }
        else if (Input.GetKey(orbitKey) && !_camera.orthographic)
        {
            HandleRotation();
            HandleFreeMove();
            SaveViewSettings();
        }
        else if (Input.mouseScrollDelta.y != 0)
        {
            HandleZoom(Input.mouseScrollDelta.y);
            SaveViewSettings();
        }

    }
    #endregion

    #region METHODS

    private void SetCustomView(Vector3 position, Quaternion rotation)
    {
        // Set the camera to perspective mode
        _camera.orthographic = false;

        transform.position = position;
        transform.rotation = rotation;
    }
    /// <summary>
    /// Calculates the bounds of a GameObject, including all its children.
    /// </summary>
    /// <param name="gameObject">The GameObject to calculate bounds for.</param>
    /// <returns>The calculated bounds.</returns>
    private Bounds CalculateBounds(GameObject gameObject)
    {
        Renderer[] renderers = gameObject.GetComponentsInChildren<Renderer>();

        // If no renderers are found, return zero bounds
        if (renderers.Length == 0)
        {
            Debug.LogWarning("No renderers found on the GameObject or its children.");
            return new Bounds(gameObject.transform.position, Vector3.zero);
        }

        // Encapsulate all renderer bounds into a single bounds object
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
        }

        return bounds;
    }
    /// <summary>
    /// Saves the current camera settings for the current view.
    /// </summary>
    private void SaveViewSettings()
    {
        if (!_viewSettings.ContainsKey(_currentView))
        {
            CameraSettings cameraSettings = new CameraSettings();
            _viewSettings.Add(_currentView, cameraSettings);
        }

        var settings = _viewSettings[_currentView];
        settings.Position = transform.position;
        settings.Rotation = transform.rotation;
        if (_camera.orthographic)
        {
            settings.Zoom = _camera.orthographicSize;
        }
    }
    /// <summary>
    /// Restores the camera settings for the current view.
    /// </summary
    private void RestoreViewSettings()
    {
        var settings = _viewSettings[_currentView];
        transform.position = settings.Position;
        transform.rotation = settings.Rotation;
        if (_camera.orthographic)
        {
            _camera.orthographicSize = settings.Zoom;
        }
    }
    /// <summary>
    /// Handles zooming in and out using the mouse scroll wheel.
    /// Works for both orthographic and perspective cameras.
    /// </summary>
    private void HandleZoom(float _scrollInput)
    {
        if (_camera == null)
        {
            Debug.LogWarning("No Camera component found. Zoom functionality is disabled.");
            return;
        }

        // Get scroll input
        float scrollInput = _scrollInput;

        if (Mathf.Approximately(scrollInput, 0f)) return; // Skip if no input detected

        if (_camera.orthographic)
        {
            // Adjust orthographic size
            float zoom = scrollInput * orthographicZoomSpeed;
            _camera.orthographicSize -= zoom;
        }
        else
        {
            transform.Translate(Vector3.forward * _scrollInput * Time.deltaTime * perspectiveZoomSpeed);
        }
    }
    /// <summary>
    /// Handles camera panning in both orthographic and perspective modes based on user input.
    /// </summary>
    private void HandlePan()
    {
        KeyCode _panKey = isPanToggleActive ? KeyCode.Mouse0 : panKey;

        // Check if the pan key is pressed down.
        // This marks the start of the panning operation and stores the initial mouse position.
        if (Input.GetKeyDown(_panKey))
        {
            lastMousePosition = Input.mousePosition; // Save the initial mouse position.
            isPanning = true; // Enable panning mode.
        }

        // If the pan key is held down and panning is active, calculate and apply camera movement.
        if (Input.GetKey(_panKey) && isPanning)
        {
            // Calculate the mouse movement delta (difference between current and last position).
            Vector3 deltaMouse = Input.mousePosition - lastMousePosition;
            lastMousePosition = Input.mousePosition; // Update the last mouse position.

            // Determine the pan direction (inverse of mouse movement) and scale it by pan speed.
            float panSpeed = _camera.orthographic ? orthographicPanSpeed : perspectivePanSpeed;
            Vector3 panDirection = new Vector3(-deltaMouse.x, -deltaMouse.y, 0) * panSpeed;

            if (_camera.orthographic)
            {
                // For orthographic cameras, translate the camera based on the calculated direction,
                // scaled by the camera's orthographic size and frame time.
                transform.Translate(panDirection * _camera.orthographicSize * Time.deltaTime, Space.Self);
            }
            else
            {
                // For perspective cameras, translate the camera based on the calculated direction
                // and frame time.
                transform.Translate(panDirection * Time.deltaTime, Space.Self);
            }
        }

        // Check if the pan key is released.
        // This marks the end of the panning operation.
        if (Input.GetKeyUp(_panKey))
        {
            isPanning = false; // Disable panning mode.
        }
    }
    /// <summary>
    /// Handles camera rotation based on mouse movement.
    /// Rotates the camera vertically and horizontally using the right mouse button.
    /// </summary>
    private void HandleRotation()
    {
        // Detects the start of a mouse drag (right-click)
        if (Input.GetMouseButtonDown(1))
        {
            lastMousePosition = Input.mousePosition; // Stores the initial mouse position
        }

        // Calculates the change in mouse position since the last frame
        Vector3 deltaMouse = Input.mousePosition - lastMousePosition;
        lastMousePosition = Input.mousePosition; // Updates the last mouse position for the next frame

        // Computes the amount of rotation based on mouse movement
        float rotationX = deltaMouse.y * rotationSpeed * Time.deltaTime; // Vertical rotation
        float rotationY = deltaMouse.x * rotationSpeed * Time.deltaTime; // Horizontal rotation

        // Applies the rotations around the camera's axes
        transform.RotateAround(transform.position, transform.right, -rotationX); // Rotate vertically
        transform.RotateAround(transform.position, Vector3.up, rotationY); // Rotate horizontally
    }

    /// <summary>
    /// Handles free movement of the camera based on keyboard input (WASD + QE keys).
    /// Allows the camera to move in all directions (forward, backward, left, right, up, down).
    /// </summary>
    private void HandleFreeMove()
    {
        Vector3 direction = Vector3.zero; // Initialize the movement direction

        // Determines the direction to move in based on key presses
        if (Input.GetKey(KeyCode.W)) direction += transform.forward; // Move forward
        if (Input.GetKey(KeyCode.S)) direction -= transform.forward; // Move backward
        if (Input.GetKey(KeyCode.A)) direction -= transform.right; // Move left
        if (Input.GetKey(KeyCode.D)) direction += transform.right; // Move right
        if (Input.GetKey(KeyCode.E)) direction += transform.up; // Move upward
        if (Input.GetKey(KeyCode.Q)) direction -= transform.up; // Move downward

        // Applies the movement to the camera's position
        transform.Translate(direction * freeMoveSpeed * Time.deltaTime, Space.World);
    }
    #endregion

    #region INTERNAL TYPES

    /// <summary>
    /// Class to store camera data.
    /// </summary>
    private class CameraSettings
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public float Zoom;
    }

    /// <summary>
    /// Enum to define different camera views.
    /// </summary>
    private enum CameraView
    {
        TopView,       // Top-down view
        FrontView,     // Front view
        RightView,     // Right-side view
        Perspective    // Perspective view
    }
    #endregion
}

