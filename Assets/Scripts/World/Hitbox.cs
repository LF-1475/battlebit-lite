using UnityEngine;

namespace BBL
{
    public enum BodyPart { Head = 0, Chest = 1, Limb = 2 }

    /// <summary>
    /// 命中盒。挂在玩家模型的各个碰撞体上，射线命中后回查 Owner 与部位倍率。
    /// </summary>
    public class Hitbox : MonoBehaviour
    {
        public PlayerActor Owner;
        public BodyPart Part = BodyPart.Chest;
        public float Multiplier = 1f;

        public static Hitbox From(Collider c)
        {
            if (c == null) return null;
            Hitbox h = c.GetComponent<Hitbox>();
            if (h != null) return h;
            return c.GetComponentInParent<Hitbox>();
        }
    }
}
