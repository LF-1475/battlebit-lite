using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 全屏后处理：锐化、饱和度、对比度、暗角、受伤红闪。
    /// 只在本地玩家相机上挂，移动端一个全屏 pass 的开销可以接受。
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PostFx : MonoBehaviour
    {
        public static PostFx I;

        Material _mat;
        float _hurt;
        Camera _cam;

        public float Saturation = 1.18f;
        public float Contrast = 1.14f;
        public float Vignette = 0.95f;
        public float Sharpen = 0.38f;

        void Awake()
        {
            I = this;
            _cam = GetComponent<Camera>();
            Shader sh = Shader.Find("BBL/PostFX");
            if (sh == null)
            {
                enabled = false;
                return;
            }
            _mat = new Material(sh);
            _mat.hideFlags = HideFlags.HideAndDontSave;
        }

        void OnDisable()
        {
            if (I == this) I = null;
        }

        public void FlashHurt(float amount)
        {
            _hurt = Mathf.Max(_hurt, Mathf.Clamp01(amount));
        }

        void Update()
        {
            if (_hurt > 0f) _hurt = Mathf.MoveTowards(_hurt, 0f, Time.deltaTime * 1.6f);
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (_mat == null)
            {
                Graphics.Blit(src, dst);
                return;
            }
            _mat.SetFloat("_Saturation", Saturation);
            _mat.SetFloat("_Contrast", Contrast);
            _mat.SetFloat("_Vignette", Vignette);
            _mat.SetFloat("_Sharpen", Sharpen);
            _mat.SetFloat("_HurtFlash", _hurt * 0.55f);
            Graphics.Blit(src, dst, _mat);
        }
    }
}
