using System;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Components;
using VRC.SDK3.Image;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;
using VRC.Udon.Common;

namespace ChuChuGimmicks.ILUTAB.Runtime
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public partial class Manager : UdonSharpBehaviour
    {
        [SerializeField] private VRCPickup _pickup;
        [SerializeField] private FrameEventReceiver _frameEventHandler;

        [SerializeField] private VRCUrl[] _presets;

        [UdonSynced] private VRCUrl _imageUrl;

        private VRCImageDownloader _imageDownloader;
        private IVRCImageDownload _downloadTask;

        private bool _isAngleSnapEnabled = false;

        private bool _isScheduled = false;

        private Stand _stand;

        private void OnEnable()
        {
            _pickup.AutoHold = Networking.LocalPlayer.IsUserInVR()
                ? VRC_Pickup.AutoHoldMode.No
                : VRC_Pickup.AutoHoldMode.Yes;

            if (!Utilities.IsValid(_imageDownloader))
            {
                _imageDownloader = new VRCImageDownloader();
            }

            OnEnableTransformHandler();
            OnEnableTextureHandler();
            OnEnableUIHandler();
        }

        private void OnDisable()
        {
            _frameEventHandler.enabled = false;

            _isAngleSnapEnabled = false;

            OnDisableTransformHandler();
            OnDisableTextureHandler();
            OnDisableUIHandler();

            if (Utilities.IsValid(_stand))
            {
                _stand._ClearStand(this);
                _stand = null;
            }
        }

        private void OnDestroy()
        {
            if (Utilities.IsValid(_stand))
            {
                _stand._ClearStand(this);
                _stand = null;
            }

            if (Utilities.IsValid(_imageDownloader))
            {
                // 紐づいているすべての IVRCImageDownload とテクスチャを開放
                _imageDownloader.Dispose();
            }
        }

        public void _OnScreenTouched()
        {
            if (_pickup.IsHeld && !Networking.LocalPlayer.IsUserInVR()) { return; }

            ToggleUI();
        }

        public void _OnEndEdit()
        {
            ProcessUrl(GetImageUrlInput());
            ClearImageUrlInput();
        }

        public void _OnPreset1Selected()
        {
            ProcessPreset(0);
        }

        public void _OnPreset2Selected()
        {
            ProcessPreset(1);
        }

        public void _OnPreset3Selected()
        {
            ProcessPreset(2);
        }

        public void _OnPreset4Selected()
        {
            ProcessPreset(3);
        }

        private void ProcessPreset(int index)
        {
            if (!Utilities.IsValid(_presets)) { return; }
            if (index < 0 || index >= _presets.Length) { return; }

            VRCUrl preset = _presets[index];
            if (!Utilities.IsValid(preset)) { return; }

            ProcessUrl(preset);
        }

        private void ProcessUrl(VRCUrl imageUrl)
        {
            if (Utilities.IsValid(_downloadTask) && _downloadTask.State == VRCImageDownloadState.Pending) { return; }
            if (!IsImageUrlValid(imageUrl)) { return; }
            if (IsSameImageUrl(imageUrl, GetCurrentImageUrl())) { return; }

            Log.Info($"{nameof(ProcessUrl)}");

            DisableUI();

            StartImageDownload(imageUrl);

            _imageUrl = imageUrl;

            if (!Networking.IsOwner(this.gameObject))
            {
                Networking.SetOwner(Networking.LocalPlayer, this.gameObject);
            }
            RequestSerialization();
        }

        private void StartImageDownload(VRCUrl imageUrl)
        {
            CancelImageDownload();

            _downloadTask = _imageDownloader.DownloadImage(imageUrl, null, this);

            if (!Utilities.IsValid(_downloadTask)) { return; }

            // DownloadImage() が戻る前にコールバックが呼ばれる場合がある。
            // その場合はタスクの参照が未設定で処理されないため、戻り値の State に基づいて改めて処理する。
            switch (_downloadTask.State)
            {
                case VRCImageDownloadState.Complete:
                    OnImageLoadSuccess(_downloadTask);
                    break;
                case VRCImageDownloadState.Error:
                    OnImageLoadError(_downloadTask);
                    break;
            }
        }

        private void CancelImageDownload()
        {
            IVRCImageDownload task = _downloadTask;
            _downloadTask = null;

            if (!Utilities.IsValid(task)) { return; }
            if (task.State == VRCImageDownloadState.Unloaded) { return; }

            task.Dispose();
        }

        private static bool IsImageUrlValid(VRCUrl imageUrl)
        {
            const string HttpsPrefix = "https://";

            if (VRCUrl.IsNullOrEmpty(imageUrl)) { return false; }

            string imageUrlString = imageUrl.Get();
            if (imageUrlString.Length <= HttpsPrefix.Length) { return false; }
            if (!imageUrlString.StartsWith(HttpsPrefix, StringComparison.OrdinalIgnoreCase)) { return false; }

            return true;
        }

        private static bool IsSameImageUrl(VRCUrl a, VRCUrl b)
        {
            if (VRCUrl.IsNullOrEmpty(a)) { return false; }
            if (VRCUrl.IsNullOrEmpty(b)) { return false; }

            return a.Get() == b.Get();
        }

        public override void OnImageLoadSuccess(IVRCImageDownload result)
        {
            if (!Utilities.IsValid(result)) { return; }
            if (result != _downloadTask) { return; }
            if (result.State == VRCImageDownloadState.Unloaded) { return; }

            Log.Info($"{nameof(OnImageLoadSuccess)}: Start");

            _downloadTask = null;

            SetTexture(result);
            SetSuccessUI(result);

            if (Utilities.IsValid(_stand))
            {
                _stand._SetTexture(GetTexture());
            }

            Log.Info($"{nameof(OnImageLoadSuccess)}: End");
        }

        // "https://?" などの不完全な URL が入力された場合や、ダウンロードキューが上限に達した場合は、DownloadImage() が戻る前に呼ばれることがある
        public override void OnImageLoadError(IVRCImageDownload result)
        {
            if (!Utilities.IsValid(result)) { return; }
            if (result != _downloadTask) { return; }
            if (result.State == VRCImageDownloadState.Unloaded) { return; }

            Log.Info($"{nameof(OnImageLoadError)}: Start");

            _downloadTask = null;

            ClearTexture();
            SetErrorUI(result);

            if (Utilities.IsValid(_stand))
            {
                _stand._SetTexture(null);
            }

            result.Dispose();

            Log.Info($"{nameof(OnImageLoadError)}: End");
        }

        [NetworkCallable]
        public void _OnPickup()
        {
            Log.Info($"{nameof(_OnPickup)}");

            _frameEventHandler.enabled = true;

            _isAngleSnapEnabled = false;

            if (!NetworkCalling.InNetworkCall)
            {
                SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.Others, nameof(_OnPickup));
            }
        }

        [NetworkCallable]
        public void _OnPickupUseDown()
        {
            Log.Info($"{nameof(_OnPickupUseDown)}");

            _isAngleSnapEnabled = true;

            if (!NetworkCalling.InNetworkCall)
            {
                SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.Others, nameof(_OnPickupUseDown));
            }
        }

        public void _OnPickupUseUp()
        {
            Log.Info($"{nameof(_OnPickupUseUp)}");

            _pickup.Drop();
        }

        [NetworkCallable]
        public void _OnDrop()
        {
            Log.Info($"{nameof(_OnDrop)}");

            _frameEventHandler.enabled = false;

            if (Utilities.IsValid(_stand))
            {
                SetTransform(_stand._GetHolderTransform());
                OnDropTextureHandler();
                OnDropUIHandler();
            }
            else
            {
                OnDropTransformHandler(_isAngleSnapEnabled, out Quaternion rotation);
                OnDropTextureHandler();
                OnDropUIHandler();
            }

            _isAngleSnapEnabled = false;

            if (!NetworkCalling.InNetworkCall)
            {
                SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget.Others, nameof(_OnDrop));
            }
        }

        public void _PostLateUpdate()
        {
            // 無効化直後にも PostLateUpdate が呼ばれる。
            if (!_frameEventHandler.enabled) { return; }
            // Pickup を保持したまま退出された場合、_OnDrop() が発火しない。
            if (!_pickup.IsHeld) {  return; }

            float deltaTime = Time.deltaTime;
            UpdateTransform(_isAngleSnapEnabled, out Quaternion rotation);
            UpdateTexture(deltaTime);
        }

        public override void OnDeserialization()
        {
            if (!IsImageUrlValid(_imageUrl)) { return; }

            // 既に表示中の画像の URL なら、ダウンロードは不要なためキャンセルする。
            if (IsSameImageUrl(_imageUrl, GetCurrentImageUrl()))
            {
                CancelImageDownload();
                return;
            }

            // 同一 URL のダウンロードが進行中であれば、そのまま継続する。
            if (Utilities.IsValid(_downloadTask) && _downloadTask.State == VRCImageDownloadState.Pending && IsSameImageUrl(_imageUrl, _downloadTask.Url))
            {
                return;
            }

            StartImageDownload(_imageUrl);
        }

        public override void OnLanguageChanged(string language)
        {
            UpdateLanguage();
        }

        private void Schedule()
        {
            if (_isScheduled) { return; }

            const float IntervalSeconds = 2f;

            DateTime now = DateTime.Now;
            double elapsedSeconds = now.TimeOfDay.TotalSeconds % IntervalSeconds;
            double delaySeconds = IntervalSeconds - elapsedSeconds + UnityEngine.Random.Range(0f, IntervalSeconds);
            SendCustomEventDelayedSeconds(nameof(_OnScheduled), (float)delaySeconds);
            _isScheduled = true;

            //Log.Info($"{nameof(Schedule)}: {nameof(delaySeconds)}={delaySeconds:F3}");
            //Log.Info($"{nameof(Schedule)}: {nameof(now)}={now:yyyy-MM-dd HH:mm:ss.fff}, {nameof(delaySeconds)}={delaySeconds:F3}");
        }

        public void _OnScheduled()
        {
            // SendCustomEventDelayedSeconds() で予約された関数はオブジェクト無効化後も発火する。
            _isScheduled = false;

            if (!this.enabled || !this.gameObject.activeInHierarchy) { return; }

            if (!_frameEventHandler.enabled || !_pickup.IsHeld)
            {
                UpdateTexture();
            }

            Schedule();
        }

        public void _SetStand(Stand stand)
        {
            _stand = stand;
            if (!Utilities.IsValid(_stand)) { return; }

            _stand._SetTexture(GetTexture());

            VRCPlayerApi player = _pickup.currentPlayer;
            if (Utilities.IsValid(player) && player.isLocal)
            {
                _pickup.Drop();
            }
            else
            {
                SetTransform(_stand._GetHolderTransform());
                OnDropTextureHandler();
                OnDropUIHandler();
            }
        }
    }
}
