using System;
using System.Security.Cryptography.X509Certificates;
using SmartLogistics.Interfaces;
using SmartLogistics.Models.Cargo;
using SmartLogistics.Models.ValueObjects;
namespace SmartLogistics.Models.Fleet
{
    public abstract class DeliveryVehicle : ITrackable
    {
        private string sVehicleId;
        private string sTrackingId;
        private string sHubId;
        private double dMaxCapacityKg;
        private double dSpeedKmPerRound;
        private GeoCoordinate GHubLocation;
        private GeoCoordinate GCurrentLocation;
        private double dRemainingKm;
        private bool bIsAvailable;
        private ShippingOrder? SCurrentOrder;


        public string VehicleId
        {
            get { return sVehicleId; }
        }

        public string HubId
        {
            get { return sHubId; }
        }

        public string TrackingId
        {
            get { return sTrackingId; }
        }

        public double MaxCapacityKg
        {
            get { return dMaxCapacityKg; }
        }

        public double SpeedKmPerRound
        {
            get { return dSpeedKmPerRound; }
        }

        public GeoCoordinate HubLocation
        {

            get { return GHubLocation; }
        }

        public GeoCoordinate CurrentLocation
        {
            get { return GCurrentLocation; }
            protected set { GCurrentLocation = value; }
        }

        public double RemainingKm
        {
            get { return dRemainingKm; }
            protected set { dRemainingKm = value; }
        }

        public bool IsAvailable
        {
            get { return bIsAvailable; }
            protected set { bIsAvailable = value; }
        }

        public ShippingOrder? CurrentOrder
        {
            get { return SCurrentOrder; }
            protected set { SCurrentOrder = value; }
        }


        protected DeliveryVehicle(string VehicleId, string TrackingId, string HubID, double MaxCapacityKg, double SpeedKmPerRound, GeoCoordinate HubLocation, GeoCoordinate CurrentLocation, double RemainingKm, bool IsAvailable, ShippingOrder? CurrentOrder)
        {

        }

        ~DeliveryVehicle()
        {

        }


    }
}