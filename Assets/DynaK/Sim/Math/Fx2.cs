using System;

namespace DynaK.Sim
{
    /// <summary>2D position in position units (1/2^16 m).</summary>
    public readonly struct Fx2 : IEquatable<Fx2>
    {
        public readonly long X;
        public readonly long Y;

        public Fx2(long x, long y)
        {
            X = x;
            Y = y;
        }

        public static Fx2 operator +(Fx2 a, Fx2 b)
        {
            return new Fx2(a.X + b.X, a.Y + b.Y);
        }

        public static Fx2 operator -(Fx2 a, Fx2 b)
        {
            return new Fx2(a.X - b.X, a.Y - b.Y);
        }

        public bool Equals(Fx2 other)
        {
            return X == other.X && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is Fx2 other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (X.GetHashCode() * 397) ^ Y.GetHashCode();
            }
        }

        public static bool operator ==(Fx2 a, Fx2 b)
        {
            return a.Equals(b);
        }

        public static bool operator !=(Fx2 a, Fx2 b)
        {
            return !a.Equals(b);
        }

        public override string ToString()
        {
            return "(" + X + ", " + Y + ")";
        }
    }
}
