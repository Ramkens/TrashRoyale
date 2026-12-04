using UnityEngine;

namespace TrashRoyale.Match
{
    public enum GroundStyle { Grass, Cobble, Sand, Cracked, Planks, Marble, Snow, Neon }

    public enum Decor
    {
        Barrel, TrashBag, Tires, Crate, Rock, Wall, Banner, Column, Stands, Torch, Spikes, Crystal,
        Logs, Stump, Pine, Anvil, Chimney, Hedge, Fountain, SnowPine, Snowman, IceSpike, Tree,
        Flowers, Golem, Tower, NeonPost
    }

    public enum Weather { None, Flies, Dust, Embers, Sparkles, Leaves, Snow, Petals }

    /// <summary>
    /// Everything that makes one arena look unlike the others: ground, river,
    /// bridges, surroundings and weather. Index matches <see cref="ArenaTheme.All"/>.
    /// </summary>
    public class ArenaLook
    {
        public GroundStyle Ground;
        public Color GroundA, GroundB;   // the two field colours
        public Color Path;               // lanes and tower pads
        public Color Outside;            // land around the field
        public Color River, RiverShine;
        public bool RiverGlows;          // lava, neon, sludge
        public Color Bridge;
        public Color Stone;              // towers and masonry
        public Decor[] Props;
        public Weather Weather;
        public Color Sun;
        public Color Ambient;

        static Color C(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        static ArenaLook L(GroundStyle g, int a, int b, int path, int outside, int river, int shine, bool glow,
            int bridge, int stone, Weather w, int sun, int ambient, params Decor[] props) => new ArenaLook
        {
            Ground = g, GroundA = C(a), GroundB = C(b), Path = C(path), Outside = C(outside),
            River = C(river), RiverShine = C(shine), RiverGlows = glow, Bridge = C(bridge), Stone = C(stone),
            Weather = w, Sun = C(sun), Ambient = C(ambient), Props = props
        };

        public static readonly ArenaLook[] All =
        {
            // 0 Помойка
            L(GroundStyle.Grass, 0x8a9a45, 0x7d8c3d, 0xa58a5c, 0x5f5a3a, 0x6f8f2a, 0xc6e85a, true, 0x8a6a45, 0xb4ad9c,
              Weather.Flies, 0xfff0cc, 0x77786a, Decor.TrashBag, Decor.Barrel, Decor.Tires, Decor.Crate, Decor.TrashBag),
            // 1 Каменный Двор
            L(GroundStyle.Cobble, 0xa9aa9f, 0x969a8e, 0xc9bd98, 0x5c8247, 0x3a8fd6, 0xbfe8ff, false, 0x9a7048, 0xc9c6bd,
              Weather.None, 0xfff6e0, 0x7c8290, Decor.Wall, Decor.Rock, Decor.Tree, Decor.Banner, Decor.Rock),
            // 2 Колизей
            L(GroundStyle.Sand, 0xd4ab64, 0xc79c56, 0xe6c68a, 0x9a7248, 0x2f9fc4, 0xc8f4ff, false, 0xbfb298, 0xcfc4a8,
              Weather.Dust, 0xfff0c8, 0x8a7a68, Decor.Column, Decor.Stands, Decor.Column, Decor.Banner),
            // 3 Боевая Башня
            L(GroundStyle.Cobble, 0x8e5a4c, 0x7c4a40, 0xb08064, 0x3f2420, 0xe8541a, 0xffd23a, true, 0x4a3630, 0xb59a8e,
              Weather.Embers, 0xffd9b0, 0x7a5450, Decor.Torch, Decor.Spikes, Decor.Banner, Decor.Rock),
            // 4 Кристалльная Шахта
            L(GroundStyle.Cracked, 0x6a5a6e, 0x5c4d62, 0x8d7a72, 0x2f2638, 0x25c9d8, 0xd8ffff, true, 0x7a5a3a, 0xa59db0,
              Weather.Sparkles, 0xe6e0ff, 0x6a6488, Decor.Crystal, Decor.Rock, Decor.Crystal, Decor.Crate, Decor.Torch),
            // 5 Пилорама
            L(GroundStyle.Planks, 0xc08a52, 0xac7743, 0xd7ac72, 0x3f6b35, 0x2f7fb8, 0xbfe6ff, false, 0x6f4a28, 0xc9b79a,
              Weather.Leaves, 0xffedc8, 0x737a66, Decor.Pine, Decor.Logs, Decor.Stump, Decor.Pine, Decor.Crate),
            // 6 Кузница
            L(GroundStyle.Cracked, 0x55525a, 0x48454e, 0x746a66, 0x26232a, 0xff6a00, 0xffe066, true, 0x3c3a40, 0x8f8b94,
              Weather.Embers, 0xffe0c0, 0x6a5a60, Decor.Anvil, Decor.Chimney, Decor.Torch, Decor.Barrel, Decor.Rock),
            // 7 Королевский Двор
            L(GroundStyle.Marble, 0xcdc6da, 0x9a87bc, 0xc7a444, 0x3b3466, 0x3d6ae0, 0xcfe0ff, false, 0xc4b48c, 0xd2ccdc,
              Weather.Petals, 0xfff4ea, 0x827ca4, Decor.Hedge, Decor.Fountain, Decor.Banner, Decor.Column, Decor.Hedge),
            // 8 Ледяная Арена
            L(GroundStyle.Snow, 0xc9dcea, 0xaecbe2, 0x93b6d6, 0x9dbdd6, 0x6ec9ee, 0xffffff, false, 0x6f97b8, 0xb6ccde,
              Weather.Snow, 0xf0f8ff, 0x8796ac, Decor.SnowPine, Decor.IceSpike, Decor.Snowman, Decor.SnowPine, Decor.Rock),
            // 9 Сад Голема
            L(GroundStyle.Grass, 0x66b84a, 0x58a840, 0xd2b878, 0x2f6a34, 0x35b5a2, 0xd0fff0, false, 0x8d8a80, 0xbfc2ae,
              Weather.Petals, 0xfff7d8, 0x728470, Decor.Tree, Decor.Flowers, Decor.Golem, Decor.Hedge, Decor.Flowers),
            // 10 Мегаполис
            L(GroundStyle.Neon, 0x252a48, 0x1e2240, 0x3a3f6e, 0x0e1020, 0x00d8ff, 0xff4fd8, true, 0x3a3358, 0x6d6f92,
              Weather.Sparkles, 0xcfd8ff, 0x62608c, Decor.Tower, Decor.NeonPost, Decor.Tower, Decor.NeonPost, Decor.Crate),
        };
    }
}
