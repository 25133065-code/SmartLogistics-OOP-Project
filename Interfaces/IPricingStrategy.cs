using SmartLogistics.Models.Cargo;

namespace SmartLogistics.Interfaces
{
    public interface IPricingStrategy
    {
        string StrategyName { get; }
        double CalculateCost(ShippingOrder order, double distanceKm);
    }
}
