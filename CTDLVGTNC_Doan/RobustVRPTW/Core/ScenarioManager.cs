using System;
using System.Collections.Generic;
using System.Linq;
using RobustVRPTW.Models;

namespace RobustVRPTW.Core
{
    /// <summary>
    /// Quản lý sinh và đánh giá các scenario bất định
    /// Theo paper: Robust optimization với Γ-robustness
    /// </summary>
    public class ScenarioManager
    {
        private Instance _instance;
        
        public ScenarioManager(Instance instance)
        {
            _instance = instance;
        }
        
        /// <summary>
        /// Sinh TẤT CẢ các scenario có thể với Γ delays
        /// Complexity: C(n, Γ) combinations
        /// </summary>
        public List<Scenario> GenerateAllScenarios(Route route)
        {
            var scenarios = new List<Scenario>();
            
            // Get all arcs
            var arcs = new List<(int from, int to)>();
            for (int i = 0; i < route.Nodes.Count - 1; i++)
            {
                arcs.Add((route.Nodes[i], route.Nodes[i + 1]));
            }
            
            int n = arcs.Count;
            int gamma = Math.Min(_instance.Gamma, n);
            
            // Generate all combinations of Γ arcs
            var combinations = GetCombinations(arcs, gamma);
            
            foreach (var combo in combinations)
            {
                var scenario = new Scenario();
                scenario.DelayedArcs.AddRange(combo);
                scenarios.Add(scenario);
            }
            
            Console.WriteLine($"Generated {scenarios.Count} scenarios for Γ={gamma}");
            return scenarios;
        }
        
        /// <summary>
        /// Sinh các scenario xấu nhất (critical scenarios)
        /// Heuristic: chọn các arc có deviation lớn nhất
        /// </summary>
        public List<Scenario> GenerateCriticalScenarios(Route route)
        {
            var scenarios = new List<Scenario>();
            
            // Get arcs with their deviations
            var arcDeviations = new List<(int from, int to, double dev)>();
            
            for (int i = 0; i < route.Nodes.Count - 1; i++)
            {
                int from = route.Nodes[i];
                int to = route.Nodes[i + 1];
                
                var arc = _instance.TravelTimes.FirstOrDefault(t =>
                    t.FromNode == from &&
                    t.ToNode == to &&
                    t.VehicleId == route.VehicleId);
                
                if (arc != null)
                {
                    arcDeviations.Add((from, to, arc.Deviation));
                }
            }
            
            // Sort by deviation (descending)
            arcDeviations = arcDeviations.OrderByDescending(a => a.dev).ToList();
            
            // Create scenario with top Γ arcs
            var scenario = new Scenario();
            int gamma = Math.Min(_instance.Gamma, arcDeviations.Count);
            
            for (int i = 0; i < gamma; i++)
            {
                scenario.DelayedArcs.Add((arcDeviations[i].from, arcDeviations[i].to));
            }
            
            scenarios.Add(scenario);
            
            Console.WriteLine($"Generated critical scenario with {gamma} worst arcs");
            return scenarios;
        }
        
        /// <summary>
        /// Đánh giá route dưới một scenario
        /// Returns: (isFeasible, totalTime, violations)
        /// </summary>
        public (bool isFeasible, double totalTime, List<string> violations) 
            EvaluateRouteUnderScenario(Route route, Scenario scenario)
        {
            var violations = new List<string>();
            var vehicle = _instance.Vehicles.FirstOrDefault(v => v.Id == route.VehicleId);
            
            if (vehicle == null)
            {
                violations.Add("Vehicle not found");
                return (false, 0, violations);
            }
            
            double currentTime = 0;
            int currentLoad = 0;
            
            for (int i = 0; i < route.Nodes.Count - 1; i++)
            {
                int fromNode = route.Nodes[i];
                int toNode = route.Nodes[i + 1];
                
                var customer = _instance.Customers.FirstOrDefault(c => c.Id == toNode);
                if (customer == null) continue;
                
                // Check capacity
                currentLoad += customer.Demand;
                if (currentLoad > vehicle.Capacity)
                {
                    violations.Add($"Capacity exceeded at {customer.Name}: {currentLoad} > {vehicle.Capacity}");
                    return (false, currentTime, violations);
                }
                
                // Get travel time
                var arc = _instance.TravelTimes.FirstOrDefault(t =>
                    t.FromNode == fromNode &&
                    t.ToNode == toNode &&
                    t.VehicleId == vehicle.Id);
                
                if (arc == null)
                {
                    violations.Add($"No arc from {fromNode} to {toNode}");
                    return (false, currentTime, violations);
                }
                
                // Apply delay if in scenario
                bool isDelayed = scenario.DelayedArcs.Contains((fromNode, toNode));
                double travelTime = isDelayed ? 
                    arc.NominalTime + arc.Deviation : 
                    arc.NominalTime;
                
                currentTime += travelTime;
                
                // Check time window
                if (currentTime > customer.LatestTime)
                {
                    violations.Add($"Late at {customer.Name}: {currentTime:F2} > {customer.LatestTime:F2} (delay: {isDelayed})");
                    return (false, currentTime, violations);
                }
                
                // Wait if early
                double waitTime = Math.Max(0, customer.EarliestTime - currentTime);
                currentTime = Math.Max(currentTime, customer.EarliestTime);
                
                if (waitTime > 0)
                {
                    Console.WriteLine($"  Wait at {customer.Name}: {waitTime:F2}");
                }
                
                // Service
                currentTime += customer.ServiceTime;
            }
            
            return (true, currentTime, violations);
        }
        
        /// <summary>
        /// Tính worst-case cost của route
        /// </summary>
        public double CalculateWorstCaseCost(Route route)
        {
            // Get all arc costs and deviations
            var costs = new List<double>();
            var deviations = new List<double>();
            
            for (int i = 0; i < route.Nodes.Count - 1; i++)
            {
                var arc = _instance.TravelTimes.FirstOrDefault(t =>
                    t.FromNode == route.Nodes[i] &&
                    t.ToNode == route.Nodes[i + 1] &&
                    t.VehicleId == route.VehicleId);
                
                if (arc != null)
                {
                    costs.Add(arc.Cost);
                    deviations.Add(arc.Deviation);
                }
            }
            
            // Worst case: nominal + Γ largest deviations
            double nominalCost = costs.Sum();
            var topDeviations = deviations.OrderByDescending(d => d)
                .Take(Math.Min(_instance.Gamma, deviations.Count))
                .Sum();
            
            return nominalCost + topDeviations;
        }
        
        /// <summary>
        /// Helper: Generate combinations
        /// </summary>
        private List<List<T>> GetCombinations<T>(List<T> items, int k)
        {
            var result = new List<List<T>>();
            
            if (k == 0)
            {
                result.Add(new List<T>());
                return result;
            }
            
            if (items.Count == 0 || k > items.Count)
            {
                return result;
            }
            
            // Include first item
            var withFirst = GetCombinations(items.Skip(1).ToList(), k - 1);
            foreach (var combo in withFirst)
            {
                combo.Insert(0, items[0]);
                result.Add(combo);
            }
            
            // Exclude first item
            var withoutFirst = GetCombinations(items.Skip(1).ToList(), k);
            result.AddRange(withoutFirst);
            
            return result;
        }
    }
}
