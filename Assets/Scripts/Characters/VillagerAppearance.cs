using System;

namespace MeuPequenoReino
{
    /// <summary>
    /// Persistent modular appearance descriptor for a single villager across its complete FIFO lifecycle
    /// (doorway entrance -> waiting queue -> approach to counter -> active presentation -> departure).
    /// Strictly decoupled from experimental stimulus identifiers, conditions or progression counts.
    /// </summary>
    [Serializable]
    public readonly struct VillagerAppearance : IEquatable<VillagerAppearance>
    {
        public readonly int IdentityId;
        public readonly int SkinRow;
        public readonly int ShirtRow;
        public readonly int HairRow;
        public readonly int LowerStyle;

        public VillagerAppearance(int identityId, int skinRow, int shirtRow, int hairRow, int lowerStyle)
        {
            IdentityId = identityId;
            SkinRow = skinRow;
            ShirtRow = shirtRow;
            HairRow = hairRow;
            LowerStyle = lowerStyle;
        }

        public static VillagerAppearance FromSeed(int seed, int identityId = 0)
        {
            var random = new System.Random(unchecked(seed * 7919 + 17));
            int skin = random.Next(11);
            int shirt = 11 + random.Next(10);
            int hair = 21 + random.Next(28);
            int lower = random.Next(3);
            return new VillagerAppearance(identityId != 0 ? identityId : seed, skin, shirt, hair, lower);
        }

        public bool SameVisualsAs(VillagerAppearance other) =>
            SkinRow == other.SkinRow &&
            ShirtRow == other.ShirtRow &&
            HairRow == other.HairRow &&
            LowerStyle == other.LowerStyle;

        public bool Equals(VillagerAppearance other) =>
            IdentityId == other.IdentityId && SameVisualsAs(other);

        public override bool Equals(object obj) => obj is VillagerAppearance other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = IdentityId;
                h = h * 397 ^ SkinRow;
                h = h * 397 ^ ShirtRow;
                h = h * 397 ^ HairRow;
                h = h * 397 ^ LowerStyle;
                return h;
            }
        }

        public static bool operator ==(VillagerAppearance a, VillagerAppearance b) => a.Equals(b);
        public static bool operator !=(VillagerAppearance a, VillagerAppearance b) => !a.Equals(b);

        public override string ToString() =>
            $"Villager#{IdentityId}(skin={SkinRow},shirt={ShirtRow},hair={HairRow},lower={LowerStyle})";
    }
}
