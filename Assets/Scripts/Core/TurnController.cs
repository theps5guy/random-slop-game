using UnityEngine;
using UnityEngine.XR;
using HorrorTag.Movement;

namespace HorrorTag.Core
{
    /// Reads the right thumbstick and turns the rig (snap or smooth, per ComfortSettings).
    /// Also feeds the jump-strength setting into GorillaLocomotion.
    [RequireComponent(typeof(GorillaLocomotion))]
    public class TurnController : MonoBehaviour
    {
        GorillaLocomotion loco;
        bool snapReady = true;
        float baseJump;

        void Awake() { loco = GetComponent<GorillaLocomotion>(); baseJump = loco.jumpMultiplier; }

        void Update()
        {
            loco.jumpMultiplier = baseJump * ComfortSettings.JumpStrength;

            var dev = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (!dev.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 stick)) return;

            switch (ComfortSettings.Turn)
            {
                case TurnMode.Snap:
                    if (snapReady && Mathf.Abs(stick.x) > 0.7f)
                    {
                        loco.Rotate(Mathf.Sign(stick.x) * ComfortSettings.SnapAngle);
                        snapReady = false;
                    }
                    else if (Mathf.Abs(stick.x) < 0.3f) snapReady = true;
                    break;
                case TurnMode.Smooth:
                    if (Mathf.Abs(stick.x) > 0.2f)
                        loco.Rotate(stick.x * ComfortSettings.SmoothTurnSpeed * Time.deltaTime);
                    break;
            }
        }
    }
}
