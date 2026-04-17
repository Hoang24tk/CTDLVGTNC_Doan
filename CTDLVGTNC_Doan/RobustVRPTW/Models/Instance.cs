using System;
using System.Collections.Generic;

namespace RobustVRPTW.Models
{
    /// <summary>
    /// Represents a complete Robust VRPTW instance
    /// </summary>
    public class Instance
    {
        public int DepotId { get; set; }
        public int Gamma { get; set; } // Uncertainty budget (Γ)
        public List<Customer> Customers { get; set; }
        public List<Vehicle> Vehicles { get; set; }
        public List<TravelTime> TravelTimes { get; set; }
        
        public Instance()
        {
            Customers = new List<Customer>();
            Vehicles = new List<Vehicle>();
            TravelTimes = new List<TravelTime>();
        }
    }
    
    /// <summary>
    /// Customer/Node with time windows
    /// </summary>
    public class Customer
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public int Demand { get; set; }
        public double EarliestTime { get; set; } // a_i
        public double LatestTime { get; set; }   // b_i
        public double ServiceTime { get; set; }
    }
    
    /// <summary>
    /// Vehicle with capacity
    /// </summary>
    public class Vehicle
    {
        public int Id { get; set; }
        public int Capacity { get; set; }
    }
    
    /// <summary>
    /// Travel time arc with uncertainty
    /// </summary>
    public class TravelTime
    {
        public int FromNode { get; set; }
        public int ToNode { get; set; }
        public int VehicleId { get; set; }
        public double NominalTime { get; set; }  // t̄_ij (nominal)
        public double Deviation { get; set; }     // t̂_ij (max deviation)
        public double Cost { get; set; }          // c_ij
    }
    
    /// <summary>
    /// Solution with routes
    /// </summary>
    public class Solution
    {
        public List<Route> Routes { get; set; }
        public double ObjectiveValue { get; set; }
        public bool IsFeasible { get; set; }
        public double SolutionTime { get; set; }
        public string Method { get; set; } = "";
        
        public Solution(Instance instance)
        {
            Routes = new List<Route>();
            IsFeasible = false;
        }
    }
    
    /// <summary>
    /// Single route for one vehicle
    /// </summary>
    public class Route
    {
        public int VehicleId { get; set; }
        public List<int> Nodes { get; set; }
        public List<double> ArrivalTimes { get; set; }
        public double TotalCost { get; set; }
        public bool IsRobustFeasible { get; set; }
        
        public Route(int vehicleId)
        {
            VehicleId = vehicleId;
            Nodes = new List<int>();
            ArrivalTimes = new List<double>();
        }
    }
}
