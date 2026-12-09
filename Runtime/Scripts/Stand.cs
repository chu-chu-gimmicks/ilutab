using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;

namespace ChuChuGimmicks.ILUTAB.Runtime
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class Stand : UdonSharpBehaviour
    {
        [SerializeField] private Transform _holder;
        [SerializeField] private ExternalScreen[] _externalScreens;

        private Manager _manager;

        public Transform _GetHolderTransform() { return _holder; }

        private void OnEnable()
        {
            NotifyManagerSet(_manager);
        }

        private void OnDisable()
        {
            NotifyManagerSet(null);
            _SetTexture(null);

            _manager._SetStand(null);
            _manager = null;
        }

        private void OnDestroy()
        {
            NotifyManagerSet(null);
            _SetTexture(null);

            _manager._SetStand(null);
            _manager = null;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Utilities.IsValid(_manager)) { return; }

            PickupEventHandler pickupEventHandler = other.GetComponent<PickupEventHandler>();
            if (!Utilities.IsValid(pickupEventHandler)) { return; }

            Manager manager = pickupEventHandler._manager;
            if (!Utilities.IsValid(manager)) { return; }

            _manager = manager;
            _manager._SetStand(this);

            NotifyManagerSet(_manager);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!Utilities.IsValid(_manager)) { return; }

            PickupEventHandler pickupEventHandler = other.GetComponent<PickupEventHandler>();
            if (!Utilities.IsValid(pickupEventHandler)) { return; }

            Manager manager = pickupEventHandler._manager;
            if (!Utilities.IsValid(manager)) { return; }
            if (manager != _manager) { return; }

            NotifyManagerSet(null);
            _SetTexture(null);

            _manager._SetStand(null);
            _manager = null;
        }

        private void NotifyManagerSet(Manager manager)
        {
            if (!Utilities.IsValid(_externalScreens)) { return; }
            foreach (ExternalScreen externalScreen in _externalScreens)
            {
                if (!Utilities.IsValid(externalScreen)) { continue; }
                externalScreen._OnManagerSet(manager);
            }
        }

        public void _SetTexture(Texture texture)
        {
            if (!Utilities.IsValid(_externalScreens)) { return; }
            foreach (ExternalScreen externalScreen in _externalScreens)
            {
                if (!Utilities.IsValid(externalScreen)) { continue; }
                externalScreen.SetTexture(texture);
            }
        }

        public void _ClearStand(Manager manager)
        {
            if (!Utilities.IsValid(manager)) { return; }
            if (manager != _manager) { return; }

            NotifyManagerSet(null);
            _SetTexture(null);

            _manager._SetStand(null);
            _manager = null;
        }
    }
}
