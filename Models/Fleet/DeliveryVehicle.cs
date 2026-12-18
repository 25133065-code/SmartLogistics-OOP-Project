using System;
using System.Security.Cryptography.X509Certificates;
using SmartLogistics.Interfaces;
using SmartLogistics.Models.Cargo;
using SmartLogistics.Models.ValueObjects;
namespace SmartLogistics.Models.Fleet
{
    pubic abstract class DeliveryVehicle : ITrackable
    {
        private string VehicleId;
        private string TrackingId;
        private string HubId;
        private double MaxCapacityKg;
        private double SpeedKmPerRound;
        private GeoCoordinate HubLocation;
        private GeoCoordinate CurrentLocation;
        private double RemainingKm;
        private bool IsAvailable;
        private ShippingOrder? CurrentOrder;


        public string VehicleId
        {
            get { return VehicleId; }
        }

        public string HubId
        {
            get { return HubId; }
        }

        public string TrackingId
        {
            get { return TrackingId; }
        }

        public double MaxCapacityKg
        {
            get { return MaxCapacityKg; }
        }

        public double SpeedKmPerRound
        {
            get { return SpeedKmPerRound; }
        }

        public GeoCoordinate HubLocation
        {

            get { return HubLocation; }
        }

        public GeoCoordinate CurrentLocation
        {
            get { return CurrentLocation; }
            protected set { CurrentLocation = value; }
        }

        public double RemainingKm
        {
            get { return RemainingKm; }
            protected set { RemainingKm = value; }
        }

        public bool IsAvailable
        {
            get { return IsAvailable; }
            protected set { IsAvailable = value; }
        }

        public ShippingOrder? CurrentOrder
        {
            get { return CurrentOrder; }
            protected set { CurrentOrder = value; }
        }


        protected DeliveryVehicle(string VehicleId, string TrackingId, string HubID, double MaxCapacityKg, double SpeedKmPerRound, GeoCoordinate HubLocation, GeoCoordinate CurrentLocation, double RemainingKm, bool IsAvailable, ShippingOrder? CurrentOrder)
        {

        }

        ~DeliveryVehicle()
        {

        }


    }
}