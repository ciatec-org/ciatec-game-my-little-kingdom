using System;
using System.Collections.Generic;

namespace MeuPequenoReino
{
    /// <summary>
    /// Condition-blind modular villager appearance generator using an isolated per-session System.Random stream
    /// and Fisher-Yates shuffled bags for visual variety.
    ///
    /// SCIENTIFIC NOTE (PROVISIONAL): Shuffled-bag sampling across visual dimensions is a provisional
    /// presentation-level strategy to reduce clumping and ensure broad visual representation without
    /// coupling to stimulus identifiers, rotation conditions, mirroring or expected answers. It is NOT
    /// a scientifically validated experimental counterbalancing mechanism and does NOT touch UnityEngine.Random.
    /// </summary>
    public sealed class VillagerAppearanceGenerator
    {
        public sealed class ShuffledBag
        {
            private readonly int count;
            private readonly List<int> items = new();
            private int cursor;

            public ShuffledBag(int count)
            {
                this.count = Math.Max(1, count);
                cursor = this.count;
            }

            public int Next(System.Random rng, int avoidValue = -1)
            {
                if (count <= 1)
                    return 0;

                if (cursor >= items.Count)
                    Refill(rng);

                // If the immediate next value repeats the adjacent villager and another value remains in the bag,
                // swap with a remaining entry to avoid clumping while keeping the bag distribution exact.
                if (avoidValue >= 0 && items[cursor] == avoidValue && cursor + 1 < items.Count)
                {
                    int swapIdx = cursor + 1;
                    int tmp = items[cursor];
                    items[cursor] = items[swapIdx];
                    items[swapIdx] = tmp;
                }

                return items[cursor++];
            }

            public void Reset()
            {
                items.Clear();
                cursor = count;
            }

            public void CopyFrom(ShuffledBag other)
            {
                items.Clear();
                if (other != null)
                {
                    items.AddRange(other.items);
                    cursor = other.cursor;
                }
                else
                {
                    cursor = count;
                }
            }

            private void Refill(System.Random rng)
            {
                items.Clear();
                for (int i = 0; i < count; i++)
                    items.Add(i);

                for (int i = items.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    int tmp = items[i];
                    items[i] = items[j];
                    items[j] = tmp;
                }

                cursor = 0;
            }
        }

        private readonly ShuffledBag skinBag;
        private readonly ShuffledBag faceVariantBag;
        private readonly ShuffledBag eyeColorBag;
        private readonly ShuffledBag hairStyleBag;
        private readonly ShuffledBag hairColorBag;
        private readonly ShuffledBag garmentStyleBag;
        private readonly ShuffledBag garmentColorBag;

        private System.Random rng;
        private int seedUsed;
        private int nextIdentityId;

        public int SeedUsed => seedUsed;
        public int NextIdentityId => nextIdentityId;

        public VillagerAppearanceGenerator(
            int skinCount = 6,
            int faceVariantCount = 3,
            int eyeColorCount = 5,
            int hairStyleCount = 9,
            int hairColorCount = 7,
            int garmentStyleCount = 5,
            int garmentColorCount = 6,
            int? explicitSeed = null)
        {
            skinBag = new ShuffledBag(skinCount);
            faceVariantBag = new ShuffledBag(faceVariantCount);
            eyeColorBag = new ShuffledBag(eyeColorCount);
            hairStyleBag = new ShuffledBag(hairStyleCount);
            hairColorBag = new ShuffledBag(hairColorCount);
            garmentStyleBag = new ShuffledBag(garmentStyleCount);
            garmentColorBag = new ShuffledBag(garmentColorCount);

            Reset(explicitSeed);
        }

        public static int CreateSessionSeed()
        {
            return unchecked(Guid.NewGuid().GetHashCode() ^ Environment.TickCount);
        }

        public void Reset(int? explicitSeed = null)
        {
            seedUsed = explicitSeed ?? CreateSessionSeed();
            rng = new System.Random(unchecked(seedUsed * 48611 + 97));
            nextIdentityId = 0;

            skinBag.Reset();
            faceVariantBag.Reset();
            eyeColorBag.Reset();
            hairStyleBag.Reset();
            hairColorBag.Reset();
            garmentStyleBag.Reset();
            garmentColorBag.Reset();
        }

        public void CopyStateFrom(VillagerAppearanceGenerator other)
        {
            if (other == null)
                return;

            seedUsed = other.seedUsed;
            nextIdentityId = other.nextIdentityId;
            rng = new System.Random(unchecked(seedUsed * 48611 + 97 + nextIdentityId * 131));

            skinBag.CopyFrom(other.skinBag);
            faceVariantBag.CopyFrom(other.faceVariantBag);
            eyeColorBag.CopyFrom(other.eyeColorBag);
            hairStyleBag.CopyFrom(other.hairStyleBag);
            hairColorBag.CopyFrom(other.hairColorBag);
            garmentStyleBag.CopyFrom(other.garmentStyleBag);
            garmentColorBag.CopyFrom(other.garmentColorBag);
        }

        public VillagerAppearance NextAppearance(VillagerAppearance avoidAdjacent)
        {
            if (rng == null)
                Reset();

            nextIdentityId++;
            bool hasAvoid = avoidAdjacent.IdentityId != 0;

            int skin = skinBag.Next(rng, hasAvoid ? avoidAdjacent.SkinId : -1);
            int face = faceVariantBag.Next(rng);
            int eye = eyeColorBag.Next(rng);
            int hairStyle = hairStyleBag.Next(rng, hasAvoid ? avoidAdjacent.HairStyleId : -1);
            int hairColor = hairColorBag.Next(rng);
            int garmentStyle = garmentStyleBag.Next(rng, hasAvoid ? avoidAdjacent.GarmentStyleId : -1);
            int garmentColor = garmentColorBag.Next(rng, hasAvoid ? avoidAdjacent.GarmentColorId : -1);

            return VillagerAppearance.CreateModular(
                nextIdentityId,
                skin,
                face,
                eye,
                hairStyle,
                hairColor,
                garmentStyle,
                garmentColor);
        }
    }
}
