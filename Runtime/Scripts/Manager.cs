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

        [UdonSynced, FieldChangeCallback(nameof(ImageUrl))] private VRCUrl _imageUrl;
        private VRCUrl ImageUrl
        {
            set
            {
                OnImageUrlSynced(value, _imageUrl);
                _imageUrl = value;
            }
        }

        [UdonSynced, FieldChangeCallback(nameof(Turns))] private byte _turns;
        private byte Turns
        {
            set
            {
                OnTurnsSynced(value, _turns);
                _turns = value;
            }
        }

        private VRCImageDownloader _imageDownloader;
        private IVRCImageDownload _downloadTask;

        private bool _isAngleSnapEnabled = false;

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
                _stand._CleanupStand(this);
                _stand = null;
            }
        }

        public void _OnScreenTouched()
        {
            if (_pickup.IsHeld && !Networking.LocalPlayer.IsUserInVR()) { return; }

            ToggleUI();
        }

        public void _OnEndEdit()
        {
            ProcessUrl(GetUrl());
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
            if (!IsImageUrlValid(imageUrl, _imageUrl)) { return; }

            Log.Info($"{nameof(ProcessUrl)}");

            DisableUI();

            _downloadTask = _imageDownloader.DownloadImage(imageUrl, null, this);

            _imageUrl = imageUrl;

            if (!Networking.IsOwner(this.gameObject))
            {
                Networking.SetOwner(Networking.LocalPlayer, this.gameObject);
            }
            RequestSerialization();
        }

        private static bool IsImageUrlValid(VRCUrl newImageUrl, VRCUrl oldImageUrl)
        {
            const string HttpsPrefix = "https://";

            if (VRCUrl.IsNullOrEmpty(newImageUrl)) { return false; }

            string imageUrlString = newImageUrl.Get();
            if (imageUrlString.Length <= HttpsPrefix.Length) { return false; }
            if (!imageUrlString.StartsWith(HttpsPrefix, StringComparison.OrdinalIgnoreCase)) { return false; }
            if (!VRCUrl.IsNullOrEmpty(oldImageUrl) && imageUrlString == oldImageUrl.Get()) { return false; }
            return true;
        }

        public override void OnImageLoadSuccess(IVRCImageDownload result)
        {
            Log.Info($"{nameof(OnImageLoadSuccess)}: Start");

            if (!Utilities.IsValid(result)) { return; }
            if (result.State == VRCImageDownloadState.Unloaded) { return; }

            _downloadTask = null;

            SetTexture(result, _turns);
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
            Log.Info($"{nameof(OnImageLoadError)}: Start");

            if (!Utilities.IsValid(result)) { return; }
            if (result.State == VRCImageDownloadState.Unloaded) { return; }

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

                byte turns = (byte)GetTurns();
                if (turns != _turns)
                {
                    _turns = turns;

                    if (!Networking.IsOwner(this.gameObject))
                    {
                        Networking.SetOwner(Networking.LocalPlayer, this.gameObject);
                    }
                    RequestSerialization();
                }
            }
        }

        public void _PostLateUpdate()
        {
            // 無効化直後にも PostLateUpdate が呼ばれる。
            if (!_frameEventHandler.enabled) { return; }
            if (!_pickup.IsHeld) { return; }

            float deltaTime = Time.deltaTime;
            UpdateTransform(_isAngleSnapEnabled, out Quaternion rotation);
            UpdateTexture(deltaTime);
        }

        private void OnImageUrlSynced(VRCUrl newValue, VRCUrl oldValue)
        {
            if (!IsImageUrlValid(newValue, oldValue)) { return; }

            if (Utilities.IsValid(_downloadTask) && _downloadTask.State != VRCImageDownloadState.Unloaded)
            {
                _downloadTask.Dispose();
            }
            _downloadTask = null;

            _downloadTask = _imageDownloader.DownloadImage(newValue, null, this);
        }

        private void OnTurnsSynced(byte newValue, byte oldValue)
        {
            if (newValue == oldValue) { return; }

            ApplyTurns(newValue);
        }

        public override void OnLanguageChanged(string language)
        {
            UpdateLanguage();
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

        private void OnDestroy()
        {
            if (Utilities.IsValid(_stand))
            {
                _stand._CleanupStand(this);
                _stand = null;
            }

            if (Utilities.IsValid(_imageDownloader))
            {
                // 紐づいているすべての IVRCImageDownload とテクスチャを開放
                _imageDownloader.Dispose();
            }
        }
    }
}
