using UnityEngine;
using UnityEngine.XR;

namespace HorrorTag.Horror
{
    /// Anything a hand can use (doors, pickups, lockers, generators...).
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract();
        void Interact();
    }

    /// Put on PlayerRig. Touch something with a hand, press that hand's TRIGGER to use it.
    /// Interactable objects need a Collider (trigger is fine) on the "Interactable" layer.
    [DefaultExecutionOrder(-50)]
    public class HandInteractor : MonoBehaviour
    {
        public static HandInteractor Instance { get; private set; }
        public Transform leftHand, rightHand;
        public float reach = 0.12f;
        public LayerMask interactMask = ~0;
        public bool AnyTriggerDown { get; private set; }

        bool prevL, prevR;
        readonly Collider[] buf = new Collider[16];

        void Awake() { Instance = this; }

        void Update()
        {
            bool l = Trigger(XRNode.LeftHand), r = Trigger(XRNode.RightHand);
            bool ld = l && !prevL, rd = r && !prevR;
            AnyTriggerDown = ld || rd;
            prevL = l; prevR = r;
            if (ld) TryInteract(leftHand, XRNode.LeftHand);
            if (rd) TryInteract(rightHand, XRNode.RightHand);
        }

        static bool Trigger(XRNode n)
        {
            var d = InputDevices.GetDeviceAtXRNode(n);
            return d.isValid && d.TryGetFeatureValue(CommonUsages.triggerButton, out bool v) && v;
        }

        void TryInteract(Transform hand, XRNode node)
        {
            int c = Physics.OverlapSphereNonAlloc(hand.position, reach, buf, interactMask, QueryTriggerInteraction.Collide);
            IInteractable best = null; float bestD = float.MaxValue;
            for (int i = 0; i < c; i++)
            {
                var it = buf[i].GetComponentInParent<IInteractable>();
                if (it == null || !it.CanInteract()) continue;
                float d = (buf[i].bounds.ClosestPoint(hand.position) - hand.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = it; }
            }
            if (best != null)
            {
                best.Interact();
                InputDevices.GetDeviceAtXRNode(node).SendHapticImpulse(0, 0.4f, 0.08f);
            }
        }
    }
}
