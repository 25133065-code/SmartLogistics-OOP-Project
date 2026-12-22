using System;
using SmartLogistics.Models.ValueObjects;
namespace SmartLogistics.Models.Fleet
{
    public class BoxTruck : DeliveryVehicle
    {
        private double dFuelSurchargeRate;
        public double FuelSurchargeRate
        {
            get { return dFuelSurchargeRate; }
        }
        public BoxTruck(string VehicleId, string HubId, GeoCoordinate HubLocation, double MaxCapacityKg, double SpeedPerRound, double FuelSurchargeRate )
                : base(VehicleId, HubId, HubLocation, MaxCapacityKg, SpeedPerRound)
        {
            dFuelSurchargeRate = FuelSurchargeRate;

        }

        public override string MoveNextRound()
        {
            if (IsAvailable || CurrentOrder is null)
            {
                return string.Format("[{0}] xe tải đang rảnh tại kho {1}, không di chuyển.", VehicleId, HubId);
            }

            RemainingKm = RemainingKm - SpeedKmPerRound;

            if (RemainingKm < 0)
            {
                RemainingKm = 0;
            }

            string log = string.Format("[{0}] Xe tải chở đơn {1}: chạy {2} km (còn {3} km tới đích) ", VehicleId, CurrentOrder.OrderId, SpeedKmPerRound, RemainingKm);

            return log;
        }

        public override double CalculateOperatingCost(double km)
        {
            double DonGia = km * 5000;
            double HeSo = 1 + dFuelSurchargeRate;
            double ChiPhi = DonGia * HeSo;
            return ChiPhi;
        }
       
         

    }
}