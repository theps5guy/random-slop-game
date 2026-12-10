using Photon.Pun;
using UnityEngine;
using UnityEngine.XR;

namespace HorrorTag.Horror
{
    /// Lives on the NetworkedAvatar. The Spot Light is a child of the LEFT hand visual.
    /// Toggle with the LEFT controller's X button. Battery drains while on; flickers when low.
    /// Others see your light. Add this script to the PhotonView's Observed Components too.
    public class Flashlight : MonoBehaviourPun, IPunObservable
    {
        public static Flashlight Local { get; private set; }
        public Light spot;
        public float maxIntensity = 3f;
        public float batterySeconds = 240f;
        public float lowThreshold = 0.15f;

        public float Battery { get; private set; } = 1f;
        public bool IsOn { get; private set; }
        bool prevBtn;

        void Start() { if (photonView.IsMine) Local = this; }
        void OnDestroy() { if (Local == this) Local = null; }

        void Update()
        {
            if (photonView.IsMine)
            {
                var d = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
                bool btn = d.isValid && d.TryGetFeatureValue(CommonUsages.primaryButton, out bool v) && v;
                if (btn && !prevBtn && (IsOn || Battery > 0.001f)) IsOn = !IsOn;
                prevBtn = btn;
                if (IsOn)
                {
                    Battery -= Time.deltaTime / batterySeconds;
                    if (Battery <= 0f) { Battery = 0f; IsOn = false; }
                }
            }
            bool on = IsOn && Battery > 0.001f;
            float k = 1f;
            if (on && Battery < lowThreshold)
                k = Random.value < 0.15f ? 0.2f : Mathf.Lerp(0.4f, 1f, Battery / lowThreshold);
            if (spot != null)
            {
                spot.enabled = on;
                spot.intensity = maxIntensity * k;
            }
        }

        public void AddBattery(float amount) { Battery = Mathf.Clamp01(Battery + amount); }
        public void ForceOff() { IsOn = false; }

        public void OnPhotonSerializeView(PhotonStream s, PhotonMessageInfo info)
        {
            if (s.IsWriting) { s.SendNext(IsOn); s.SendNext(Battery); }
            else { IsOn = (bool)s.ReceiveNext(); Battery = (float)s.ReceiveNext(); }
        }
    }
}
