using System.Collections;
using BuildingGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace BuildingGame.Cinematics
{
    /// <summary>
    /// The opening: a four-shot pass over the plot that ends exactly on the
    /// player's eye, then hands the camera back without a cut.
    ///
    /// Every shot is a straight interpolation between two poses, eased with a
    /// smoothstep and given a few tenths of a degree of breathing wobble, so
    /// the camera reads as a camera and not as a rail. The last shot lands on
    /// the real eye transform, which is why the swap to gameplay is invisible.
    ///
    /// Space, Escape, left mouse or gamepad south skips the whole thing.
    /// </summary>
    public class OpeningCinematic : MonoBehaviour
    {
        [Header("Wiring (set by the yard builder)")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private PlayerInputDriver playerInput;
        [SerializeField] private UIDocument hudDocument;
        [SerializeField] private CinematicOverlay overlay;

        [Header("Playback")]
        [SerializeField] private bool playOnStart = true;
        [SerializeField] private bool skippable = true;

        [Tooltip("Time before a click or key can skip, so a stray input never eats the intro.")]
        [SerializeField] private float skipArmDelay = 1f;

        [Header("Look")]
        [Tooltip("Wider than gameplay, so the first shot shows the whole plot.")]
        [SerializeField] private float lensOffset = 4f;

        private struct Shot
        {
            public Vector3 from;
            public Vector3 to;
            public Vector3 lookFrom;
            public Vector3 lookTo;
            public float duration;
            public string eyebrow;
            public string line;
        }

        private Camera cinematicCamera;
        private bool skipRequested;
        private float skipArmedAt;

        public bool IsPlaying { get; private set; }

        /// <summary>Called by the scene builder so the scene keeps its references.</summary>
        public void Configure(Camera camera, PlayerInputDriver input, UIDocument hud, CinematicOverlay view)
        {
            playerCamera = camera;
            playerInput = input;
            hudDocument = hud;
            overlay = view;
        }

        private void Start()
        {
            if (playOnStart) Begin();
        }

        public void Begin()
        {
            if (IsPlaying) return;
            if (playerCamera == null)
            {
                Debug.LogWarning("Opening cinematic: no player camera, skipping the sequence.");
                return;
            }

            IsPlaying = true;
            StartCoroutine(Run());
        }

        // ------------------------------------------------------------------

        private IEnumerator Run()
        {
            // One frame first: the camera rig settles the eye offset in LateUpdate.
            yield return null;

            Vector3 eye = playerCamera.transform.position;
            Quaternion eyeRotation = playerCamera.transform.rotation;
            var shots = BuildShots(eye, eyeRotation);

            skipArmedAt = Time.unscaledTime + skipArmDelay;

            if (overlay != null) overlay.Ensure();
            if (overlay != null)
            {
                overlay.SetVisible(true);
                overlay.SetFade(1f);
                overlay.SetBars(0f);
                overlay.SetCaptionOpacity(0f);
                overlay.SetSkipVisible(skippable);
            }

            if (playerInput != null) playerInput.SetInputEnabled(false);

            // SetInputEnabled(false) frees the cursor for menus; a cutscene hides it instead.
            UnityEngine.Cursor.lockState = CursorLockMode.Locked;
            UnityEngine.Cursor.visible = false;

            HideHud(true);

            playerCamera.enabled = false;
            CreateCinematicCamera(eye, eyeRotation);

            // Beat of black, then the yard opens up behind the bars.
            yield return new WaitForSecondsRealtime(0.45f);
            yield return Tween(1.25f, t =>
            {
                if (overlay == null) return;
                overlay.SetFade(1f - t);
                overlay.SetBars(t);
            });

            for (int i = 0; i < shots.Length; i++)
            {
                yield return PlayShot(shots[i]);
                if (skipRequested) break;
            }

            if (!skipRequested) yield return new WaitForSecondsRealtime(0.3f);

            yield return Finish(eye, eyeRotation);
        }

        private IEnumerator PlayShot(Shot shot)
        {
            if (overlay != null)
            {
                overlay.SetCaption(shot.eyebrow, shot.line);
                overlay.SetCaptionOpacity(0f);
            }

            float elapsed = 0f;
            while (elapsed < shot.duration)
            {
                if (CheckSkip()) yield break;

                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / shot.duration);
                float eased = t * t * (3f - 2f * t);

                ApplyPose(Vector3.Lerp(shot.from, shot.to, eased),
                    Vector3.Lerp(shot.lookFrom, shot.lookTo, eased), true);

                if (overlay != null) overlay.SetCaptionOpacity(CaptionAlpha(t));
                yield return null;
            }

            ApplyPose(shot.to, shot.lookTo, false);
        }

        private IEnumerator Finish(Vector3 eye, Quaternion eyeRotation)
        {
            if (cinematicCamera != null)
            {
                cinematicCamera.transform.SetPositionAndRotation(eye, eyeRotation);
            }

            // Same transform, one frame apart: the hand-off reads as a cut to nothing.
            playerCamera.enabled = true;

            if (cinematicCamera != null)
            {
                // Off before Destroy: two live cameras for a frame would flicker.
                cinematicCamera.enabled = false;
                Destroy(cinematicCamera.gameObject);
                cinematicCamera = null;
            }

            if (playerInput != null) playerInput.SetInputEnabled(true);

            float duration = skipRequested ? 0.22f : 0.5f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (overlay != null)
                {
                    overlay.SetBars(1f - t);
                    overlay.SetCaptionOpacity(0f);
                    overlay.SetSkipVisible(false);
                }

                SetHudOpacity(t);
                yield return null;
            }

            if (overlay != null) overlay.SetVisible(false);
            SetHudOpacity(1f);
            HideHud(false);

            IsPlaying = false;
        }

        // ------------------------------------------------------------------

        /// <summary>
        /// The four shots, in scene metres. The last one is derived from the real
        /// eye so changing the spawn point in the builder never breaks the landing.
        /// </summary>
        private Shot[] BuildShots(Vector3 eye, Quaternion eyeRotation)
        {
            var cabin = new Vector3(0f, 1.6f, -10f);

            return new[]
            {
                new Shot
                {
                    from = new Vector3(17f, 12.5f, 19f),
                    to = new Vector3(9.5f, 6.8f, 11f),
                    lookFrom = new Vector3(0f, 0.2f, 2f),
                    lookTo = new Vector3(0f, 1.6f, -5f),
                    duration = 3.4f,
                    eyebrow = "PLOT 07   ·   EARLY SPRING",
                    line = "The plot, as it comes.",
                },
                new Shot
                {
                    from = new Vector3(-10.5f, 0.85f, 1.5f),
                    to = new Vector3(-5.6f, 1.15f, -1.6f),
                    lookFrom = new Vector3(-7f, 0.1f, -4f),
                    lookTo = new Vector3(-6.2f, 1.0f, -6.2f),
                    duration = 2.9f,
                    eyebrow = "THREE PATCHES",
                    line = "Brush, wood and stone. A saw and a season.",
                },
                new Shot
                {
                    from = new Vector3(3.1f, 1.35f, -2.6f),
                    to = new Vector3(1.2f, 1.75f, -6.4f),
                    lookFrom = new Vector3(0f, 1.9f, -10f),
                    lookTo = new Vector3(0f, 2.5f, -10f),
                    duration = 3f,
                    eyebrow = "THE CABIN FRAME",
                    line = "Still a promise. The wiring is still a sketch.",
                },
                new Shot
                {
                    from = new Vector3(0.2f, 1.55f, -3.2f),
                    to = eye,
                    lookFrom = cabin,
                    lookTo = eye + eyeRotation * Vector3.forward * 12f,
                    duration = 3.6f,
                    eyebrow = "YOUR PATCH",
                    line = "Stand here. Start with the saw.",
                },
            };
        }

        private void CreateCinematicCamera(Vector3 eye, Quaternion rotation)
        {
            var go = new GameObject("CinematicCamera");
            cinematicCamera = go.AddComponent<Camera>();
            cinematicCamera.CopyFrom(playerCamera);
            cinematicCamera.fieldOfView = playerCamera.fieldOfView + lensOffset;
            cinematicCamera.enabled = true;

            go.transform.SetPositionAndRotation(eye, rotation);
        }

        private void ApplyPose(Vector3 position, Vector3 lookAt, bool wobble)
        {
            if (cinematicCamera == null) return;

            Vector3 forward = lookAt - position;
            if (forward.sqrMagnitude < 0.0001f) return;

            Quaternion rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);

            if (wobble)
            {
                // A camera on a head, not on rails: two slow noise channels, under half a degree.
                float time = Time.unscaledTime;
                float yaw = (Mathf.PerlinNoise(time * 0.55f, 3.1f) - 0.5f) * 0.4f;
                float pitch = (Mathf.PerlinNoise(7.7f, time * 0.5f) - 0.5f) * 0.3f;
                rotation *= Quaternion.Euler(pitch, yaw, 0f);
            }

            cinematicCamera.transform.SetPositionAndRotation(position, rotation);
        }

        private static float CaptionAlpha(float t)
        {
            const float fade = 0.2f;

            if (t < fade) return t / fade;
            if (t > 1f - fade) return (1f - t) / fade;
            return 1f;
        }

        private bool CheckSkip()
        {
            if (skipRequested) return true;
            if (!skippable || Time.unscaledTime < skipArmedAt) return false;

            bool pressed = false;

            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
            {
                pressed = true;
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) pressed = true;

            var gamepad = Gamepad.current;
            if (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame) pressed = true;

            if (pressed) skipRequested = true;
            return skipRequested;
        }

        private IEnumerator Tween(float duration, System.Action<float> step)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (CheckSkip()) yield break;

                elapsed += Time.unscaledDeltaTime;
                step(Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            step(1f);
        }

        private void HideHud(bool hidden)
        {
            if (hudDocument == null || hudDocument.rootVisualElement == null) return;

            var root = hudDocument.rootVisualElement;
            root.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
            root.style.opacity = hidden ? 0f : 1f;
        }

        private void SetHudOpacity(float alpha01)
        {
            if (hudDocument == null || hudDocument.rootVisualElement == null) return;

            hudDocument.rootVisualElement.style.opacity = Mathf.Clamp01(alpha01);
        }
    }
}
