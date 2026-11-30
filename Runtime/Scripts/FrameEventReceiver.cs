using UdonSharp;
using UnityEngine;

namespace ChuChuGimmicks.ILUTAB.Runtime
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class FrameEventReceiver : UdonSharpBehaviour
    {
        [SerializeField] private Manager _manager;

        public override void PostLateUpdate()
        {
            _manager._PostLateUpdate();
        }
    }
}
