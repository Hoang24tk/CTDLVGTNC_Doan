using System;
using System.Collections.Generic;
using System.Linq;
using RobustVRPTW.Models;

namespace RobustVRPTW.Utils
{
    /// <summary>
    /// Sinh instance cho Robust VRPTW
    /// </summary>
    public static class InstanceGenerator
    {
        private static Random _random = new Random(42);
        
        /// <summary>
        /// Sinh instance với các tỉnh miền Nam Việt Nam
        /// </summary>
        public static Instance GenerateVietnamSouthInstance(
            int numCustomers, 
            int numVehicles, 
            int gamma,
            List<object> provinces)
        {
            var instance = new Instance
            {
                DepotId = 0,
                Gamma = gamma
            };
            
            // Select random provinces
            var selectedProvinces = provinces
                .OrderBy(x => _random.Next())
                .Take(numCustomers + 1)
                .ToList();
            
            // Create customers
            for (int i = 0; i <= numCustomers; i++)
            {
                var province = selectedProvinces[i];
                
                // Use reflection to get properties
                var type = province.GetType();
                var name = type.GetProperty("Name")?.GetValue(province)?.ToString() ?? $"Node{i}";
                var lat = Convert.ToDouble(type.GetProperty("Latitude")?.GetValue(province) ?? 10.0);
                var lng = Convert.ToDouble(type.GetProperty("Longitude")?.GetValue(province) ?? 106.0);
                
                var customer = new Customer
                {
                    Id = i,
                    Name = name,
                    Latitude = lat,
                    Longitude = lng,
                    Demand = i == 0 ? 0 : _random.Next(1, 5),
                    EarliestTime = i == 0 ? 0 : _random.Next(0, 100),
                    ServiceTime = i == 0 ? 0 : _random.Next(5, 15)
                };
                
                // Latest time = earliest + wide window (200-300 units)
                customer.LatestTime = i == 0 ? 1000 : customer.EarliestTime + _random.Next(200, 300);
                
                instance.Customers.Add(customer);
            }
            
            // Create vehicles
            for (int v = 0; v < numVehicles; v++)
            {
                instance.Vehicles.Add(new Vehicle
                {
                    Id = v,
                    Capacity = 20
                });
            }
            
            // Generate travel times
            GenerateTravelTimes(instance);
            
            Console.WriteLine($"Generated instance: {numCustomers} customers, {numVehicles} vehicles, Γ={gamma}");
            
            return instance;
        }
        
        /// <summary>
        /// Sinh instance ngẫu nhiên
        /// </summary>
        public static Instance GenerateRandomInstance(
            int numCustomers,
            int numVehicles,
            int gamma)
        {
            var instance = new Instance
            {
                DepotId = 0,
                Gamma = gamma
            };
            
            // Depot
            instance.Customers.Add(new Customer
            {
                Id = 0,
                Name = "Depot",
                Latitude = 10.0,
                Longitude = 106.0,
                Demand = 0,
                EarliestTime = 0,
                LatestTime = 1000,
                ServiceTime = 0
            });
            
            // Customers
            for (int i = 1; i <= numCustomers; i++)
            {
                var customer = new Customer
                {
                    Id = i,
                    Name = $"Customer{i}",
                    Latitude = 10.0 + _random.NextDouble() * 5,
                    Longitude = 106.0 + _random.NextDouble() * 5,
                    Demand = _random.Next(1, 5),
                    EarliestTime = _random.Next(0, 100),
                    ServiceTime = _random.Next(5, 15)
                };
                
                // Wide time window (200-300 units)
                customer.LatestTime = customer.EarliestTime + _random.Next(200, 300);
                instance.Customers.Add(customer);
            }
            
            // Vehicles
            for (int v = 0; v < numVehicles; v++)
            {
                instance.Vehicles.Add(new Vehicle
                {
                    Id = v,
                    Capacity = 20
                });
            }
            
            GenerateTravelTimes(instance);
            
            return instance;
        }
        
        /// <summary>
        /// Sinh travel times với uncertainty
        /// </summary>
        private static void GenerateTravelTimes(Instance instance)
        {
            foreach (var vehicle in instance.Vehicles)
            {
                foreach (var from in instance.Customers)
                {
                    foreach (var to in instance.Customers)
                    {
                        if (from.Id == to.Id) continue;
                        
                        // Calculate Euclidean distance
                        double distance = CalculateDistance(
                            from.Latitude, from.Longitude,
                            to.Latitude, to.Longitude);
                        
                        // Nominal time (proportional to distance)
                        double nominalTime = distance * 10;
                        
                        // Deviation (10-30% of nominal)
                        double deviation = nominalTime * (0.1 + _random.NextDouble() * 0.2);
                        
                        // Cost (same as nominal for simplicity)
                        double cost = nominalTime;
                        
                        instance.TravelTimes.Add(new TravelTime
                        {
                            FromNode = from.Id,
                            ToNode = to.Id,
                            VehicleId = vehicle.Id,
                            NominalTime = nominalTime,
                            Deviation = deviation,
                            Cost = cost
                        });
                    }
                }
            }
            
            Console.WriteLine($"Generated {instance.TravelTimes.Count} travel time arcs");
        }
        
        /// <summary>
        /// Tính khoảng cách Euclidean
        /// </summary>
        private static double CalculateDistance(double lat1, double lng1, double lat2, double lng2)
        {
            double dx = lat2 - lat1;
            double dy = lng2 - lng1;
            return Math.Sqrt(dx * dx + dy * dy);
        }
        
        /// <summary>
        /// Tính khoảng cách Haversine (GPS thực)
        /// </summary>
        public static double CalculateHaversineDistance(double lat1, double lng1, double lat2, double lng2)
        {
            const double R = 6371; // Earth radius in km
            
            double dLat = ToRadians(lat2 - lat1);
            double dLng = ToRadians(lng2 - lng1);
            
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                      Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                      Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
            
            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            
            return R * c;
        }
        
        private static double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180.0;
        }
    }
}
