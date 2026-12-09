using System;

namespace Game.Core
{
    /// <summary>动态子节点的原文键。数字和字符串不互相转换，也不合并成另一个数值。</summary>
    public readonly struct RedDotSegment : IEquatable<RedDotSegment>
    {
        public readonly long Number;
        public readonly string Text;

        public RedDotSegment(long number)
        {
            Number = number;
            Text = null;
        }

        public RedDotSegment(string text)
        {
            Number = 0;
            Text = text ?? string.Empty;
        }

        public bool IsText => Text != null;

        public static implicit operator RedDotSegment(int value)
        {
            return new RedDotSegment(value);
        }

        public static implicit operator RedDotSegment(long value)
        {
            return new RedDotSegment(value);
        }

        public static implicit operator RedDotSegment(string value)
        {
            return new RedDotSegment(value);
        }

        public bool Equals(RedDotSegment other)
        {
            if (Text != null || other.Text != null)
                return string.Equals(Text, other.Text, StringComparison.Ordinal);

            return Number == other.Number;
        }

        public override bool Equals(object obj)
        {
            return obj is RedDotSegment other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Text != null ? StringComparer.Ordinal.GetHashCode(Text) : Number.GetHashCode();
        }
    }
}
