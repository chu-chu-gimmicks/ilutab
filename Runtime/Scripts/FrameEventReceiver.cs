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

#if UNITY_EDITOR && !COMPILER_UDONSHARP
        // インスペクターに有効状態のチェックボックスを表示するためのダミー関数
        private void OnEnable() { }
#endif
    }
}
