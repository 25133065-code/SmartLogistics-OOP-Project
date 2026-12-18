using System;
using System.Security.Cryptography.X509Certificates;
using SmartLogistics.Models.ValueObjects;
namespace SmartLogistics.Models.Fleet
{
    public class MotobikeCourier:DeliveryVehicle
    {
        public MotobikeCourier(string VehicleId, string HubId, GeoCoordinate HubLocation string MaxCapacityKg, double SpeedPerRound)
            :base(VehicleId, HubId, HubLocation, MaxCapacityKg, SpeedPerRound)
        {
        }

        public override string MoveNextRound()
        {

        }
    }
}