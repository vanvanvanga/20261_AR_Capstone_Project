using UnityEngine;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Decides whether the learner has really refused the camera. AR Foundation shows the Android dialog itself and
    /// does not report the answer, so a refusal is: AR session started, app in focus (no dialog on top), still no permission.
    /// </summary>
    public sealed class CameraPermissionWatcher
    {
        /// <summary>Wait after the app regains focus, i.e. after the dialog or Settings closed.</summary>
        public const float AnsweredDelay = 0.75f;
        /// <summary>Longer wait when focus was never lost, so the dialog has time to appear.</summary>
        public const float NoDialogDelay = 4f;
        // The first frame after a pause can report the whole pause as its delta time.
        private const float MaxStep = 0.1f;

        private bool answered;
        private float focusedTime;

        /// <summary>Call when the app is paused or loses focus.</summary>
        public void NotifyInterrupted(bool sessionStarted)
        {
            answered |= sessionStarted;
            focusedTime = 0f;
        }

        /// <summary>Returns true once the camera permission counts as refused.</summary>
        public bool Tick(bool granted, bool sessionStarted, bool focused, float deltaTime)
        {
            if (granted || !sessionStarted || !focused)
            {
                focusedTime = 0f;
                return false;
            }

            focusedTime += Mathf.Min(deltaTime, MaxStep);
            return focusedTime >= (answered ? AnsweredDelay : NoDialogDelay);
        }
    }
}
