using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 视角：身体只绕 Y 轴转，俯仰交给头部枢轴。后坐力分两份，
    /// 70% 永久抬枪（要玩家自己去压），30% 视觉回弹（手感更弹）。
    /// </summary>
    public class PlayerLook : MonoBehaviour
    {
        public Transform BodyRoot;     // 绕 Y 旋转
        public Transform HeadPivot;    // 绕 X 旋转（眼睛高度）
        public Transform CameraPivot;  // 摄像机挂点

        public float Yaw;
        public float Pitch;
        public float MaxPitch = 88f;

        float _recoilPitch, _recoilYaw;
        public float RecoilRecoverSpeed = 9f;

        public Camera Cam { get; private set; }

        public void BindCamera(Camera cam)
        {
            Cam = cam;
            if (cam != null)
            {
                cam.fieldOfView = BaseFov;
                if (CameraPivot != null)
                {
                    cam.transform.SetParent(CameraPivot, false);
                    cam.transform.localPosition = Vector3.zero;
                    cam.transform.localRotation = Quaternion.identity;
                }
            }
        }

        public float BaseFov = 72f;

        public void Init(float yaw, float pitch)
        {
            Yaw = yaw;
            Pitch = Mathf.Clamp(pitch, -MaxPitch, MaxPitch);
            _recoilPitch = 0f;
            _recoilYaw = 0f;
            Apply();
        }

        public void AddLookDelta(float dx, float dy)
        {
            Yaw += dx;
            Pitch -= dy;
            Pitch = Mathf.Clamp(Pitch, -MaxPitch, MaxPitch);
            if (Yaw > 360f) Yaw -= 360f;
            if (Yaw < 0f) Yaw += 360f;
        }

        public void ApplyRecoil(float up, float side)
        {
            Pitch = Mathf.Clamp(Pitch + up * 0.7f, -MaxPitch, MaxPitch);
            Yaw += side * 0.7f;
            _recoilPitch += up * 0.3f;
            _recoilYaw += side * 0.3f;
        }

        public void Tick(float dt, float adsLerp)
        {
            float rec = RecoilRecoverSpeed * dt * (0.6f + adsLerp * 0.4f);
            _recoilPitch = Mathf.MoveTowards(_recoilPitch, 0f, rec * 1.6f);
            _recoilYaw = Mathf.MoveTowards(_recoilYaw, 0f, rec * 1.2f);
            Apply();
        }

        void Apply()
        {
            if (BodyRoot != null) BodyRoot.rotation = Quaternion.Euler(0f, Yaw, 0f);
            if (HeadPivot != null) HeadPivot.localRotation = Quaternion.Euler(-(Pitch + _recoilPitch), _recoilYaw, 0f);
        }

        /// <summary>网络下远程玩家只能被外部写入朝向。</summary>
        public void SetRemote(float yaw, float pitch)
        {
            Yaw = yaw;
            Pitch = Mathf.Clamp(pitch, -MaxPitch, MaxPitch);
            _recoilPitch = 0f;
            _recoilYaw = 0f;
            Apply();
        }

        public Vector3 AimDirection
        {
            get
            {
                if (HeadPivot == null) return transform.forward;
                return HeadPivot.forward;
            }
        }

        public Vector3 EyePosition
        {
            get { return HeadPivot != null ? HeadPivot.position : transform.position + Vector3.up * 1.6f; }
        }
    }
}
