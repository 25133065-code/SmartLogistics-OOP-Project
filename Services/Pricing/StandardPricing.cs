using System;
using SmartLogistics.Interfaces;
using SmartLogistics.Models.Cargo;

namespace SmartLogistics.Services.Pricing
{
    public class StandardPricing : IPricingStrategy
    {
        private const double RatePerKg = 5000.0;
        private const double RatePerKm = 2000.0;

        public string StrategyName => "Standard";

        public double CalculateCost(ShippingOrder order, double distanceKm)
        {
            if (order is null)
                throw new ArgumentNullException(nameof(order));
            if (distanceKm < 0)
                throw new ArgumentException("Quãng đường không được âm.", nameof(distanceKm));

            return (order.WeightKg * RatePerKg) + (distanceKm * RatePerKm);
        }
    }
}
