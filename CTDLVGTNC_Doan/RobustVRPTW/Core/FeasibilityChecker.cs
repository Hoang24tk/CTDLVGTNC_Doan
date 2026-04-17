using System;
using System.Collections.Generic;
using System.Linq;
using RobustVRPTW.Models;

namespace RobustVRPTW.Core
{
    /// <summary>
    /// Kiểm tra tính khả thi của route (deterministic và robust)
    /// </summary>
    public class FeasibilityChecker
    {
        private Instance _instance;
        
        public FeasibilityChecker(Instance instance)
        {
            _instance = instance;
        }
        
        /// <summary>
        /// Kiểm tra route có khả thi với thời gian xác định (nominal)
        /// </summary>
        public bool CheckDeterministicFeasibility(Route route)
        {
            if (route.Nodes.Count < 2) return false;
            
            var vehicle = _instance.Vehicles.FirstOrDefault(v => v.Id == route.VehicleId);
            if (vehicle == null) return false;
            
            int currentLoad = 0;
            double currentTime = 0;
            
            for (int i = 0; i < route.Nodes.Count - 1; i++)
            {
                int fromNode = route.Nodes[i];
                int toNode = route.Nodes[i + 1];
                
                // Get customer
                var customer = _instance.Customers.FirstOrDefault(c => c.Id == toNode);
                if (customer == null) continue;
                
                // Check capacity
                currentLoad += customer.Demand;
                if (currentLoad > vehicle.Capacity)
                {
                    Console.WriteLine($"  ✗ Capacity violated at node {toNode}");
                    return false;
                }
                
                // Get travel time
                var arc = _instance.TravelTimes.FirstOrDefault(t =>
                    t.FromNode == fromNode &&
                    t.ToNode == toNode &&
                    t.VehicleId == vehicle.Id);
                
                if (arc == null)
                {
                    Console.WriteLine($"  ✗ No arc from {fromNode} to {toNode}");
                    return false;
                }
                
                // Calculate arrival time
                currentTime += arc.NominalTime;
                
                // Check time window
                if (currentTime > customer.LatestTime)
                {
                    Console.WriteLine($"  ✗ Late arrival at {customer.Name}: {currentTime:F2} > {customer.LatestTime:F2}");
                    return false;
                }
                
                // Wait if early
                if (currentTime < customer.EarliestTime)
                {
                    Console.WriteLine($"  ⏰ Wait at {customer.Name}: {currentTime:F2} → {customer.EarliestTime:F2}");
                    currentTime = customer.EarliestTime;
                }
                
                // Service time
                currentTime += customer.ServiceTime;
            }
            
            return true;
        }
        
        /// <summary>
        /// Kiểm tra route có khả thi mạnh mẽ (robust) với Γ delays
        /// Theo paper: T-PI hoặc T-RI formulation
        /// </summary>
        public bool CheckRobustFeasibility(Route route)
        {
            if (!CheckDeterministicFeasibility(route))
            {
                Console.WriteLine("  ✗ Not deterministically feasible");
                return false;
            }
            
            // Generate worst-case scenarios với Γ delays
            var scenarios = GenerateWorstCaseScenarios(route, _instance.Gamma);
            
            foreach (var scenario in scenarios)
            {
                if (!CheckScenarioFeasibility(route, scenario))
                {
                    Console.WriteLine($"  ✗ Infeasible under scenario with {scenario.DelayedArcs.Count} delays");
                    return false;
                }
            }
            
            Console.WriteLine($"  ✓ Robust feasible under Γ={_instance.Gamma}");
            return true;
        }
        
        /// <summary>
        /// Sinh các scenario xấu nhất với Γ arcs bị delay
        /// </summary>
        private List<Scenario> GenerateWorstCaseScenarios(Route route, int gamma)
        {
            var scenarios = new List<Scenario>();
            
            if (gamma == 0)
            {
                // No uncertainty
                scenarios.Add(new Scenario());
                return scenarios;
            }
            
            // Get all arcs in route
            var arcs = new List<(int from, int to)>();
            for (int i = 0; i < route.Nodes.Count - 1; i++)
            {
                arcs.Add((route.Nodes[i], route.Nodes[i + 1]));
            }
            
            // Generate combinations of Γ delayed arcs
            // Simplified: test worst case where first Γ arcs are delayed
            var scenario = new Scenario();
            int delayCount = Math.Min(gamma, arcs.Count);
            
            for (int i = 0; i < delayCount; i++)
            {
                scenario.DelayedArcs.Add(arcs[i]);
            }
            
            scenarios.Add(scenario);
            
            // Also test last Γ arcs delayed
            if (arcs.Count > gamma)
            {
                var scenario2 = new Scenario();
                for (int i = arcs.Count - delayCount; i < arcs.Count; i++)
                {
                    scenario2.DelayedArcs.Add(arcs[i]);
                }
                scenarios.Add(scenario2);
            }
            
            return scenarios;
        }
        
        /// <summary>
        /// Kiểm tra route có khả thi dưới một scenario cụ thể
        /// </summary>
        private bool CheckScenarioFeasibility(Route route, Scenario scenario)
        {
            var vehicle = _instance.Vehicles.FirstOrDefault(v => v.Id == route.VehicleId);
            if (vehicle == null) return false;
            
            double currentTime = 0;
            
            for (int i = 0; i < route.Nodes.Count - 1; i++)
            {
                int fromNode = route.Nodes[i];
                int toNode = route.Nodes[i + 1];
                
                var customer = _instance.Customers.FirstOrDefault(c => c.Id == toNode);
                if (customer == null) continue;
                
                var arc = _instance.TravelTimes.FirstOrDefault(t =>
                    t.FromNode == fromNode &&
                    t.ToNode == toNode &&
                    t.VehicleId == vehicle.Id);
                
                if (arc == null) return false;
                
                // Check if this arc is delayed in scenario
                bool isDelayed = scenario.DelayedArcs.Contains((fromNode, toNode));
                double travelTime = isDelayed ? 
                    arc.NominalTime + arc.Deviation : 
                    arc.NominalTime;
                
                currentTime += travelTime;
                
                // Check time window
                if (currentTime > customer.LatestTime)
                {
                    return false;
                }
                
                // Wait if early
                currentTime = Math.Max(currentTime, customer.EarliestTime);
                currentTime += customer.ServiceTime;
            }
            
            return true;
        }
        
        /// <summary>
        /// Tính chi phí mạnh mẽ (robust cost) của route
        /// </summary>
        public double CalculateRobustCost(Route route)
        {
            double nominalCost = 0;
            double deviationSum = 0;
            
            for (int i = 0; i < route.Nodes.Count - 1; i++)
            {
                var arc = _instance.TravelTimes.FirstOrDefault(t =>
                    t.FromNode == route.Nodes[i] &&
                    t.ToNode == route.Nodes[i + 1] &&
                    t.VehicleId == route.VehicleId);
                
                if (arc != null)
                {
                    nominalCost += arc.Cost;
                    deviationSum += arc.Deviation;
                }
            }
            
            // Robust cost = nominal + Γ * max deviation
            return nominalCost + _instance.Gamma * deviationSum;
        }
    }
    
    /// <summary>
    /// Scenario với một tập các arc bị delay
    /// </summary>
    public class Scenario
    {
        public List<(int from, int to)> DelayedArcs { get; set; }
        
        public Scenario()
        {
            DelayedArcs = new List<(int, int)>();
        }
    }
}
