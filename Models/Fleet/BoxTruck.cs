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
        public BoxTruck(string VehicleId, string HubId, GeoCoordinate HubLocation, double MaxCapacityKg, double FuelSurchargeRate, double SpeedPerRound)
                : base(VehicleId, HubId, HubLocation, MaxCapacityKg, SpeedPerRound)
        {


        }

        public override string MoveNextRound()
        {

        }

        public override double CalculateOperatingCost(double km)
        {

        }
       
         

    }
}