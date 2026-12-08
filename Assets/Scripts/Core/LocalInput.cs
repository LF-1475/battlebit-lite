using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 本地输入采集：键鼠与触屏统一写进 InputState。
    /// 只有本地玩家走这里；机器人写 BotBrain，网络对手写网络包。
    /// </summary>
    public class LocalInput : MonoBehaviour
    {
        public PlayerActor Target;
        public MobileControls Mobile;

        float _switchCooldown;

        public void Collect()
        {
            if (Target == null || !Target.IsAlive) return;

            if (GameConfig.IsMobilePlatform && Mobile != null && Mobile.EditMode)
            {
                Target.Input = InputState.Empty;
                return;
            }

            InputState s = Target.Input;
            bool mobile = GameConfig.IsMobilePlatform;

            Vector2 move = Vector2.zero;
            float lookX = 0f, lookY = 0f;
            bool jump = false, crouch = false, sprint = false, fire = false;
            bool ads = false, reload = false, switchW = false;

            if (mobile)
            {
                if (Mobile != null && Mobile.Active)
                {
                    move = Mobile.MoveAxis;
                    Vector2 dl = Mobile.ConsumeLook();
                    float adsMul = Mathf.Lerp(1f, GameConfig.AdsSensitivityScale, CurrentAds());
                    float k = GameConfig.Sensitivity * 0.125f * adsMul;
                    lookX = dl.x * k * (GameConfig.InvertLookX ? -1f : 1f);
                    // 触摸向下滑 = deltaY 为正，但视角需要向下看（Pitch 增大前先取负），
                    // 与鼠标 -mouseY 保持同一套符号
                    lookY = -dl.y * k;
                    if (GameConfig.InvertY) lookY = -lookY;
                    jump = Mobile.JumpHeld;
                    crouch = Mobile.CrouchHeld;
                    sprint = Mobile.SprintHeld;
                    fire = Mobile.FireHeld;
                    ads = Mobile.AdsHeld;
                    reload = Mobile.ConsumeReload();
                    switchW = Mobile.ConsumeSwitch();
                }
            }
            else
            {
                float x = 0f, y = 0f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
                move = new Vector2(x, y);

                float adsMul = Mathf.Lerp(1f, GameConfig.AdsSensitivityScale, CurrentAds());
                lookX = Input.GetAxisRaw("Mouse X") * GameConfig.Sensitivity * adsMul;
                if (GameConfig.InvertLookX) lookX = -lookX;
                lookY = -Input.GetAxisRaw("Mouse Y") * GameConfig.Sensitivity * adsMul;
                if (GameConfig.InvertY) lookY = -lookY;

                fire = Input.GetMouseButton(0);
                ads = Input.GetMouseButton(1);
                jump = Input.GetKey(KeyCode.Space);
                crouch = Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
                sprint = Input.GetKey(KeyCode.LeftShift);
                reload = Input.GetKeyDown(KeyCode.R);
                switchW = Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Tab);

                float wheel = Input.GetAxisRaw("Mouse ScrollWheel");
                if (Mathf.Abs(wheel) > 0.01f && Time.time > _switchCooldown)
                {
                    switchW = true;
                    _switchCooldown = Time.time + 0.25f;
                }
            }

            // 陀螺仪辅助（移动端）
            if (GameConfig.IsMobilePlatform && GameConfig.GyroAim && Input.gyro != null)
            {
                if (!Input.gyro.enabled) Input.gyro.enabled = true;
                Vector3 rate = Input.gyro.rotationRateUnbiased;   // rad/s
                float gs = GameConfig.GyroSens * 0.85f;
                lookX += -rate.y * Mathf.Rad2Deg * gs * Time.deltaTime * 3.2f;
                lookY += -rate.x * Mathf.Rad2Deg * gs * Time.deltaTime * 3.2f;
            }

            s.SetMove(move.x, move.y);
            s.Set(InputState.BJump, jump);
            s.Set(InputState.BCrouch, crouch);
            s.Set(InputState.BSprint, sprint);
            s.Set(InputState.BFire, fire);
            s.Set(InputState.BAds, ads);
            s.Set(InputState.BReload, reload);
            s.Set(InputState.BSwitch, switchW);
            s.AddLook(lookX, lookY);

            Target.Input = s;
        }

        float CurrentAds()
        {
            if (Target == null || Target.Weapon == null) return 0f;
            return Target.Weapon.AdsLerp;
        }
    }
}
