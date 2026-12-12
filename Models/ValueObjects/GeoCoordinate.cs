using System;

namespace SmartLogistics.Models.ValueObjects
{
    public class GeoCoordinate
    {
        private const double Tolerance = 1e-6;

        public double X { get; }
        public double Y { get; }

        public GeoCoordinate(double x, double y)
        {
            X = x;
            Y = y;
        }

        public double DistanceTo(GeoCoordinate other)
        {
            if (other is null)
                throw new ArgumentNullException(nameof(other));

            double dx = X - other.X;
            double dy = Y - other.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        // Nạp chồng toán tử (-) tính khoảng cách Euclidean giữa 2 tọa độ
        public static double operator -(GeoCoordinate a, GeoCoordinate b)
        {
            if (a is null) throw new ArgumentNullException(nameof(a));
            if (b is null) throw new ArgumentNullException(nameof(b));

            return a.DistanceTo(b);
        }

        // Nạp chồng toán tử (==) kiểm tra trùng tọa độ
        public static bool operator ==(GeoCoordinate? a, GeoCoordinate? b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a is null || b is null) return false;

            return Math.Abs(a.X - b.X) < Tolerance && Math.Abs(a.Y - b.Y) < Tolerance;
        }

        // Nạp chồng toán tử (!=)
        public static bool operator !=(GeoCoordinate? a, GeoCoordinate? b)
        {
            return !(a == b);
        }

        public override bool Equals(object? obj)
        {
            return obj is GeoCoordinate other && this == other;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Math.Round(X, 6), Math.Round(Y, 6));
        }

        public override string ToString()
        {
            return $"({X:0.##}, {Y:0.##})";
        }
    }
}
