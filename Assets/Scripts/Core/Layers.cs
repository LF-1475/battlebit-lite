namespace BBL
{
    /// <summary>
    /// 物理层约定（不改 Layer 名称，只用索引，避免导入工程时配置丢失）：
    /// 8 = 玩家命中盒（可被子弹命中）
    /// 9 = 玩家角色控制器（不参与射线，避免自伤与挡枪）
    /// </summary>
    public static class Layers
    {
        public const int Hitbox = 8;
        public const int Body = 9;
        public const int ViewModel = 10;

        public const int GroundMask = ~((1 << Hitbox) | (1 << Body));
        public const int ShootMask = ~0;
    }
}
