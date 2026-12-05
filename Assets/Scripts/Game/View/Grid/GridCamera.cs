using System;
using NodeWar.Settings;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NodeWar.View
{
    [RequireComponent(typeof(Camera))]
    public sealed class GridCamera : MonoBehaviour
    {
        private const float Pitch = 55f;
        private const float TurnDuration = 0.16f;
        private Camera cameraView;
        private IGameSettingsStore settings = new DefaultSettingsStore();
        private Func<Vector2, bool> pointerOverUi;
        private Vector3 focus;
        private Vector2 extent;
        private float margin, zoom, yaw, turnStart, targetYaw, turnTime;
        private bool panning;

        public void UseSettings(IGameSettingsStore store) =>
            settings = store ?? throw new ArgumentNullException(nameof(store));

        public void UsePointerBlocker(Func<Vector2, bool> blocker) =>
            pointerOverUi = blocker ?? throw new ArgumentNullException(nameof(blocker));

        public void Frame(int width, int height, float tileSize)
        {
            cameraView = GetComponent<Camera>();
            cameraView.orthographic = true;
            extent = new Vector2(width * tileSize, height * tileSize);
            margin = tileSize * 2f;
            focus = new Vector3(extent.x * 0.5f, 0f, extent.y * 0.5f);
            zoom = 1f;
            PositionCamera();
        }

        private void LateUpdate()
        {
            if (cameraView == null) return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.qKey.wasPressedThisFrame) Turn(-90f);
                if (keyboard.eKey.wasPressedThisFrame) Turn(90f);
            }

            turnTime += Time.unscaledDeltaTime;
            float t = settings.Settings.reducedMotion ? 1f : Mathf.Clamp01(turnTime / TurnDuration);
            yaw = Mathf.Lerp(turnStart, targetYaw, 1f - (1f - t) * (1f - t));
            PositionCamera();

            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 pointer = mouse.position.ReadValue();
            bool overUi = pointerOverUi != null && pointerOverUi(pointer);
            if (mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame)
                panning = !overUi;
            if (!mouse.rightButton.isPressed && !mouse.middleButton.isPressed)
                panning = false;

            if (panning)
            {
                var plane = new Plane(Vector3.up, Vector3.zero);
                Ray current = cameraView.ScreenPointToRay(pointer);
                Ray previous = cameraView.ScreenPointToRay(pointer - mouse.delta.ReadValue());
                if (plane.Raycast(current, out float now) && plane.Raycast(previous, out float before))
                {
                    focus += previous.GetPoint(before) - current.GetPoint(now);
                    focus.x = Mathf.Clamp(focus.x, -margin, extent.x + margin);
                    focus.z = Mathf.Clamp(focus.z, -margin, extent.y + margin);
                }
            }

            if (!overUi)
                zoom = Mathf.Clamp(zoom * Mathf.Exp(-mouse.scroll.ReadValue().y * 0.002f), 0.15f, 2.5f);

            PositionCamera();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) panning = false;
        }

        private void Turn(float degrees)
        {
            turnStart = yaw;
            targetYaw += degrees;
            turnTime = 0f;
        }

        private void PositionCamera()
        {
            float radius = extent.magnitude * 0.5f;
            float fitted = (radius + margin) / Mathf.Min(cameraView.aspect, 1f);
            cameraView.orthographicSize = fitted * zoom;
            float distance = radius * 2f + margin;
            cameraView.farClipPlane = distance + fitted * 3f;
            Quaternion rotation = Quaternion.Euler(Pitch, yaw, 0f);
            transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
        }
    }
}
