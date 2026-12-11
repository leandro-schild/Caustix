using UnityEngine;
using UnityEngine.InputSystem;

public class CameraMovement : MonoBehaviour
{
    //objects
    public RenderManager renderManager;
    private MainSettings settings;
    public RecordingManager recordingManager;

    //variables
    private Vector3 velocity;
    private Vector2 rotation;
    private Vector2 angularVelocity;

    //methods
    private void HandleMouseLook()
    {
        if (Mouse.current == null) return;

        //check whether right mouse button is pressed
        if (Mouse.current.rightButton.isPressed)
        {
            //lock cursor
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            Vector2 mouseDelta = Mouse.current.delta.ReadValue() * settings.mouseSensitivity;

            //update angular velocity
            angularVelocity.y += mouseDelta.x;
            angularVelocity.x -= mouseDelta.y;
        }
        else
        {
            //unlock cursor
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;


            //min angular velocity threshold
            if (angularVelocity.magnitude < settings.minAngularVelocityThreshold)
            {
                angularVelocity = Vector2.zero;
            }
        }

        //apply angular velocity damping
        angularVelocity -= angularVelocity * settings.angularRotationDamping * Time.deltaTime;

        //update rotation
        rotation += angularVelocity * Time.deltaTime;

        rotation.x = Mathf.Clamp(rotation.x, -settings.maxPitch, settings.maxPitch);
        transform.localRotation = Quaternion.Euler(rotation.x, rotation.y, 0.0f);
    }
    private void HandleMovement()
    {
        if (Keyboard.current == null) return;

        float currentAcceleration = (settings.movementAcceleration);
        //handle sprinting
        if (Keyboard.current.leftShiftKey.isPressed)
        {
            currentAcceleration *= settings.sprintMultiplier;
        }
        
        //get movement direction
        float moveForwardBack = 0.0f;
        float moveLeftRight = 0.0f;
        float moveUpDown = 0.0f;

        if (Keyboard.current.wKey.isPressed) moveForwardBack += 1.0f;
        if (Keyboard.current.sKey.isPressed) moveForwardBack -= 1.0f;
        if (Keyboard.current.dKey.isPressed) moveLeftRight += 1.0f;
        if (Keyboard.current.aKey.isPressed) moveLeftRight -= 1.0f;
        if (Keyboard.current.eKey.isPressed) moveUpDown += 1.0f;
        if (Keyboard.current.qKey.isPressed) moveUpDown -= 1.0f;

        Vector3 movementDirection = (transform.forward * moveForwardBack) + (transform.right * moveLeftRight) + (Vector3.up * moveUpDown);
        movementDirection = movementDirection.normalized;

        if (movementDirection.magnitude == 0)
        {
            //min velocity threshold
            if (velocity.magnitude < settings.minVelocityThreshold)
            {
                velocity = Vector3.zero;
            }
        }

        //update velocity
        velocity += movementDirection * currentAcceleration * Time.deltaTime;

        //apply deceleration
        velocity -= velocity * settings.movementDamping * Time.deltaTime;

        //update position
        transform.position += velocity * Time.deltaTime;

        if (transform.position.y < 0 && settings.ground)
        {
            transform.position = new Vector3(transform.position.x, 0, transform.position.z);
        }
    }
    private void HandleFocus()
    {
        if (Keyboard.current.fKey.wasReleasedThisFrame)
        {
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture.active = renderManager.depthTexture;
            Texture2D tempDepthTexture = new Texture2D(renderManager.depthTexture.width, renderManager.depthTexture.height, TextureFormat.RFloat, false);
            tempDepthTexture.ReadPixels(new Rect(0, 0, renderManager.depthTexture.width, renderManager.depthTexture.height), 0, 0);
            tempDepthTexture.Apply();
            RenderTexture.active = previousActive;

            Vector2 mouseUV = Mouse.current.position.ReadValue() / new Vector2(Screen.width, Screen.height);
            Vector2Int mousePosition = Vector2Int.FloorToInt(mouseUV * renderManager.screenResolution);
            float depth = tempDepthTexture.GetPixel(mousePosition.x, mousePosition.y).r;

            Destroy(tempDepthTexture);

            settings.focusDistance = depth;
            renderManager.sampleIndex = 0;
        }
        /*timeSinceLastFocusCycle += Time.deltaTime;

        if (!settings.autoFocus)
        {
            if (Keyboard.current.fKey.wasPressedThisFrame)
            {
                RenderTexture previousActive = RenderTexture.active;
                RenderTexture.active = renderManager.depthTexture;
                Texture2D tempDepthTexture = new Texture2D(renderManager.depthTexture.width, renderManager.depthTexture.height, TextureFormat.RFloat, false);
                tempDepthTexture.ReadPixels(new Rect(0, 0, renderManager.depthTexture.width, renderManager.depthTexture.height), 0, 0);
                tempDepthTexture.Apply();
                RenderTexture.active = previousActive;

                Vector2 mouseUV = Mouse.current.position.ReadValue() / new Vector2(Screen.width, Screen.height);
                Vector2Int mousePosition = Vector2Int.FloorToInt(mouseUV * renderManager.screenResolution);
                float depth = tempDepthTexture.GetPixel(mousePosition.x, mousePosition.y).r;

                Destroy(tempDepthTexture);

                settings.focusDistance = depth;
                renderManager.sampleIndex = 0;
            }
        }
        else
        {
            if (timeSinceLastFocusCycle > settings.focusCycleTime)
            {
                //focus cycle
                timeSinceLastFocusCycle = 0.0f;

                RenderTexture previousActive = RenderTexture.active;
                RenderTexture.active = renderManager.depthTexture;
                Texture2D tempDepthTexture = new Texture2D(renderManager.depthTexture.width, renderManager.depthTexture.height, TextureFormat.RFloat, false);
                tempDepthTexture.ReadPixels(new Rect(0, 0, renderManager.depthTexture.width, renderManager.depthTexture.height), 0, 0);
                tempDepthTexture.Apply();
                RenderTexture.active = previousActive;

                Vector2Int mousePosition = new Vector2Int(Mathf.FloorToInt(0.5f * renderManager.screenResolution.x), Mathf.FloorToInt(0.5f * renderManager.screenResolution.y));
                float depth = tempDepthTexture.GetPixel(mousePosition.x, mousePosition.y).r;

                Destroy(tempDepthTexture);

                settings.focusDistance = depth;
                renderManager.sampleIndex = 0;
            }
        }*/
    }

    //main loops
    private void Start()
    {
        settings = renderManager.settingsManager.settings;

        //init cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        //init position and rotation
        velocity = Vector3.zero;
        angularVelocity = Vector2.zero;
        rotation = settings.initialRotation;
        transform.localRotation = Quaternion.Euler(rotation.x, rotation.y, 0.0f);
        transform.position = settings.initialPosition;
    }

    private void Update()
    {
        if (recordingManager.recordingStatus == RecordingStatus.RenderingRecording || recordingManager.recordingStatus == RecordingStatus.ReviewingPathRecording || recordingManager.recordingStatus == RecordingStatus.PlayingRecording)
            return;

        //save camera position & rotation
        if (Keyboard.current.rKey.wasPressedThisFrame) 
        {
            settings.initialRotation = new Vector2(Camera.main.transform.eulerAngles.x, Camera.main.transform.eulerAngles.y);
            settings.initialPosition = Camera.main.transform.position;
        }
        //main loop
        HandleMouseLook();
        HandleMovement();

        //handle focus
        if (settings.depthOfField)
        {
            HandleFocus();
        }
    }
}