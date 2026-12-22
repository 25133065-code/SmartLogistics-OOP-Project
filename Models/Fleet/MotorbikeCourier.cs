using System;
using System.Security.Cryptography.X509Certificates;
using SmartLogistics.Models.ValueObjects;
namespace SmartLogistics.Models.Fleet
{
    public class MotorbikeCourier:DeliveryVehicle
    {
        public MotorbikeCourier(string VehicleId, string HubId, GeoCoordinate HubLocation, double MaxCapacityKg, double SpeedPerRound)
            :base(VehicleId, HubId, HubLocation, MaxCapacityKg, SpeedPerRound)
        {
        }

        public override string MoveNextRound()
        {
            if (IsAvailable || CurrentOrder is null)
            {
                return string.Format("[{0}] Xe máy đang rảnh tại kho {1}, không di chuyển!", VehicleId, HubId);
            }

            RemainingKm = RemainingKm - SpeedKmPerRound;

            if (RemainingKm < 0)
            {
                RemainingKm = 0;
            }

            string log = string.Format("[{0}] Xe máy chở đơn {1}: chạy {2} km (còn {3} km tới đích) ", VehicleId, CurrentOrder.OrderId, SpeedKmPerRound, RemainingKm);

            return log;
        }
    }
}