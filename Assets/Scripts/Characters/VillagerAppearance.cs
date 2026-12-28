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

        // Legacy Sprite-row fields (preserved for backward compatibility with minimal synthetic tests)
        public readonly int SkinRow;
        public readonly int ShirtRow;
        public readonly int HairRow;
        public readonly int LowerStyle;

        // Modular 48x64 Prototype A fields (active workshop catalog)
        public readonly bool IsModular;
        public readonly int SkinId;
        public readonly int FaceVariantId;
        public readonly int EyeColorId;
        public readonly int HairStyleId;
        public readonly int HairColorId;
        public readonly int GarmentStyleId;
        public readonly int GarmentColorId;

        public VillagerAppearance(int identityId, int skinRow, int shirtRow, int hairRow, int lowerStyle)
        {
            IdentityId = identityId;
            SkinRow = skinRow;
            ShirtRow = shirtRow;
            HairRow = hairRow;
            LowerStyle = lowerStyle;

            IsModular = false;
            SkinId = PositiveMod(skinRow, 6);
            FaceVariantId = PositiveMod(identityId, 3);
            EyeColorId = PositiveMod(skinRow + hairRow, 5);
            HairStyleId = PositiveMod(hairRow, 9);
            HairColorId = PositiveMod(hairRow / 3, 7);
            GarmentStyleId = PositiveMod(lowerStyle + shirtRow, 5);
            GarmentColorId = PositiveMod(shirtRow, 6);
        }

        private VillagerAppearance(
            int identityId,
            int skinId,
            int faceVariantId,
            int eyeColorId,
            int hairStyleId,
            int hairColorId,
            int garmentStyleId,
            int garmentColorId)
        {
            IdentityId = identityId;
            IsModular = true;
            SkinId = skinId;
            FaceVariantId = faceVariantId;
            EyeColorId = eyeColorId;
            HairStyleId = hairStyleId;
            HairColorId = hairColorId;
            GarmentStyleId = garmentStyleId;
            GarmentColorId = garmentColorId;

            // Deterministic legacy fallback rows so legacy PortraitLibrary renderers remain consistent if ever used
            SkinRow = PositiveMod(skinId, 11);
            ShirtRow = 11 + PositiveMod(garmentStyleId * 2 + garmentColorId, 10);
            HairRow = 21 + PositiveMod(hairStyleId * 3 + hairColorId, 28);
            LowerStyle = PositiveMod(garmentStyleId, 3);
        }

        public static VillagerAppearance CreateModular(
            int identityId,
            int skinId,
            int faceVariantId,
            int eyeColorId,
            int hairStyleId,
            int hairColorId,
            int garmentStyleId,
            int garmentColorId)
        {
            return new VillagerAppearance(
                identityId,
                skinId,
                faceVariantId,
                eyeColorId,
                hairStyleId,
                hairColorId,
                garmentStyleId,
                garmentColorId);
        }

        public static VillagerAppearance FromSeed(int seed, int identityId = 0)
        {
            var random = new System.Random(unchecked(seed * 7919 + 17));
            int id = identityId != 0 ? identityId : seed;
            return CreateModular(
                id,
                skinId: random.Next(6),
                faceVariantId: random.Next(3),
                eyeColorId: random.Next(5),
                hairStyleId: random.Next(9),
                hairColorId: random.Next(7),
                garmentStyleId: random.Next(5),
                garmentColorId: random.Next(6));
        }

        public bool SameVisualsAs(VillagerAppearance other)
        {
            if (IsModular || other.IsModular)
            {
                return SkinId == other.SkinId &&
                       FaceVariantId == other.FaceVariantId &&
                       EyeColorId == other.EyeColorId &&
                       HairStyleId == other.HairStyleId &&
                       HairColorId == other.HairColorId &&
                       GarmentStyleId == other.GarmentStyleId &&
                       GarmentColorId == other.GarmentColorId;
            }

            return SkinRow == other.SkinRow &&
                   ShirtRow == other.ShirtRow &&
                   HairRow == other.HairRow &&
                   LowerStyle == other.LowerStyle;
        }

        public bool Equals(VillagerAppearance other) =>
            IdentityId == other.IdentityId && SameVisualsAs(other);

        public override bool Equals(object obj) => obj is VillagerAppearance other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = IdentityId;
                if (IsModular)
                {
                    h = h * 397 ^ SkinId;
                    h = h * 397 ^ FaceVariantId;
                    h = h * 397 ^ EyeColorId;
                    h = h * 397 ^ HairStyleId;
                    h = h * 397 ^ HairColorId;
                    h = h * 397 ^ GarmentStyleId;
                    h = h * 397 ^ GarmentColorId;
                }
                else
                {
                    h = h * 397 ^ SkinRow;
                    h = h * 397 ^ ShirtRow;
                    h = h * 397 ^ HairRow;
                    h = h * 397 ^ LowerStyle;
                }
                return h;
            }
        }

        public static bool operator ==(VillagerAppearance a, VillagerAppearance b) => a.Equals(b);
        public static bool operator !=(VillagerAppearance a, VillagerAppearance b) => !a.Equals(b);

        public override string ToString() => IsModular
            ? $"Villager#{IdentityId}(skin={SkinId},face={FaceVariantId},eye={EyeColorId},hair={HairStyleId}/{HairColorId},garment={GarmentStyleId}/{GarmentColorId})"
            : $"Villager#{IdentityId}(skin={SkinRow},shirt={ShirtRow},hair={HairRow},lower={LowerStyle})";

        private static int PositiveMod(int value, int modulo)
        {
            if (modulo <= 0) return 0;
            int r = value % modulo;
            return r < 0 ? r + modulo : r;
        }
    }
}
