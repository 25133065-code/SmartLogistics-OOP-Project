using System;
using SmartLogistics.Interfaces;
using SmartLogistics.Models.Cargo;
using SmartLogistics.Models.Enums;

namespace SmartLogistics.Services.Pricing
{
    public class ExpressPricing : IPricingStrategy
    {
        private const double RatePerKg = 5000.0;
        private const double RatePerKm = 2000.0;
        private const double ExpressMultiplier = 1.5;
        private const double CriticalSurcharge = 20000.0;

        public string StrategyName => "Express";

        public double CalculateCost(ShippingOrder order, double distanceKm)
        {
            if (order is null)
                throw new ArgumentNullException(nameof(order));
            if (distanceKm < 0)
                throw new ArgumentException("Quãng đường không được âm.", nameof(distanceKm));

            double standardCost = (order.WeightKg * RatePerKg) + (distanceKm * RatePerKm);
            double expressCost = standardCost * ExpressMultiplier;

            if (order.Priority == CargoPriority.Critical)
            {
                expressCost += CriticalSurcharge;
            }

            return expressCost;
        }
    }
}
