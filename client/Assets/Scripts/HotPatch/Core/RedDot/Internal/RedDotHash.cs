namespace Game.Core.Internal
{
    /// <summary>FNV-1a 64-bit；静态路径与动态 (parentHash, childId) 复合键。</summary>
    public static class RedDotHash
    {
        private const ulong Fnv64OffsetBasis = 14695981039346656037UL;
        private const ulong Fnv64Prime = 1099511628211UL;

        public static long Compute(string value)
        {
            if (string.IsNullOrEmpty(value))
                return 0L;

            ulong hash = Fnv64OffsetBasis;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                hash ^= (byte)(c & 0xFF);
                hash *= Fnv64Prime;
                hash ^= (byte)((c >> 8) & 0xFF);
                hash *= Fnv64Prime;
            }

            return unchecked((long)hash);
        }

        public static long ComputeDynamic(long parentHash, int childId)
        {
            return ComputeDynamic(parentHash, (long)childId);
        }

        public static long ComputeDynamic(long parentHash, long childId)
        {
            ulong hash = Fnv64OffsetBasis;
            MixUlong(ref hash, unchecked((ulong)parentHash));
            MixUlong(ref hash, unchecked((ulong)childId));
            return unchecked((long)hash);
        }

        private static void MixUlong(ref ulong hash, ulong value)
        {
            hash ^= (byte)(value & 0xFF);
            hash *= Fnv64Prime;
            hash ^= (byte)((value >> 8) & 0xFF);
            hash *= Fnv64Prime;
            hash ^= (byte)((value >> 16) & 0xFF);
            hash *= Fnv64Prime;
            hash ^= (byte)((value >> 24) & 0xFF);
            hash *= Fnv64Prime;
            hash ^= (byte)((value >> 32) & 0xFF);
            hash *= Fnv64Prime;
            hash ^= (byte)((value >> 40) & 0xFF);
            hash *= Fnv64Prime;
            hash ^= (byte)((value >> 48) & 0xFF);
            hash *= Fnv64Prime;
            hash ^= (byte)((value >> 56) & 0xFF);
            hash *= Fnv64Prime;
        }
    }
}
