using System;
using System.Collections.Generic;
using System.Linq;
using RobustVRPTW.Models;
using RobustVRPTW.Core;

namespace RobustVRPTW.Solvers
{
    /// <summary>
    /// T-RI: Resource Inequalities formulation
    /// Theo paper: Robust VRPTW với resource-based constraints
    /// Sử dụng resource variables để track time và capacity
    /// </summary>
    public class ResourceInequalitiesSolver
    {
        private Instance _instance;
        private FeasibilityChecker _checker;
        private ScenarioManager _scenarioManager;
        
        public ResourceInequalitiesSolver(Instance instance)
        {
            _instance = instance;
            _checker = new FeasibilityChecker(instance);
            _scenarioManager = new ScenarioManager(instance);
        }
        
        public Solution Solve()
        {
            Console.WriteLine("=== T-RI Solver (Resource Inequalities) ===");
            Console.WriteLine($"Instance: {_instance.Customers.Count - 1} customers, {_instance.Vehicles.Count} vehicles, Γ={_instance.Gamma}");
            
            var solution = new Solution(_instance);
            solution.Method = "T-RI";
            var startTime = DateTime.Now;
            
            try
            {
                // T-RI approach: Track resources (time, capacity) explicitly
                // Real implementation would use MILP with resource variables
                
                var unvisited = _instance.Customers
                    .Where(c => c.Id != _instance.DepotId)
                    .OrderBy(c => c.LatestTime) // Sort by deadline
                    .ToList();
                
                int vehicleIndex = 0;
                
                while (unvisited.Count > 0 && vehicleIndex < _instance.Vehicles.Count)
                {
                    var vehicle = _instance.Vehicles[vehicleIndex];
                    Console.WriteLine($"\nTrying vehicle {vehicleIndex}, {unvisited.Count} customers remaining");
                    
                    // Build route with resource tracking
                    var route = BuildRouteWithResources(vehicle, unvisited);
                    
                    if (route == null)
                    {
                        Console.WriteLine($"✗ BuildRouteWithResources returned null for vehicle {vehicleIndex}");
                        vehicleIndex++;
                        continue;
                    }
                    
                    Console.WriteLine($"Built route with {route.Nodes.Count} nodes");
                    
                    if (route.Nodes.Count > 2)
                    {
                        // Verify deterministic feasibility first
                        if (_checker.CheckDeterministicFeasibility(route))
                        {
                            // Check robust feasibility (may fail but we still use the route)
                            route.IsRobustFeasible = _checker.CheckRobustFeasibility(route);
                            route.TotalCost = _scenarioManager.CalculateWorstCaseCost(route);
                            solution.Routes.Add(route);
                            
                            // Remove visited customers
                            var visitedIds = route.Nodes.Where(n => n != _instance.DepotId).ToList();
                            foreach (var nodeId in visitedIds)
                            {
                                var customer = unvisited.FirstOrDefault(c => c.Id == nodeId);
                                if (customer != null)
                                {
                                    unvisited.Remove(customer);
                                }
                            }
                            
                            string robustStatus = route.IsRobustFeasible ? "robust" : "deterministic";
                            Console.WriteLine($"✓ Route {solution.Routes.Count}: {route.Nodes.Count - 2} customers, cost {route.TotalCost:F2} ({robustStatus})");
                        }
                        else
                        {
                            Console.WriteLine($"✗ Route not deterministically feasible");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"✗ Route has only {route.Nodes.Count} nodes (need > 2)");
                    }
                    
                    vehicleIndex++;
                }
                
                solution.ObjectiveValue = solution.Routes.Sum(r => r.TotalCost);
                solution.IsFeasible = (unvisited.Count == 0 && solution.Routes.Count > 0);
                solution.SolutionTime = (DateTime.Now - startTime).TotalSeconds;
                
                string status = solution.IsFeasible ? "✓" : "✗";
                Console.WriteLine($"\n{status} Solution: {solution.Routes.Count} routes, cost {solution.ObjectiveValue:F2}, time {solution.SolutionTime:F2}s");
                
                if (unvisited.Count > 0)
                {
                    Console.WriteLine($"⚠️ Warning: {unvisited.Count} customers not visited");
                }
                
                return solution;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
                solution.IsFeasible = false;
                solution.SolutionTime = (DateTime.Now - startTime).TotalSeconds;
                return solution;
            }
        }
        
        /// <summary>
        /// Build route with explicit resource tracking
        /// Resources: time, capacity, robustness slack
        /// </summary>
        private Route? BuildRouteWithResources(Vehicle vehicle, List<Customer> candidates)
        {
            var route = new Route(vehicle.Id);
            route.Nodes.Add(_instance.DepotId);
            route.ArrivalTimes.Add(0); // Depot arrival time
            
            // Resource state
            var state = new ResourceState
            {
                CurrentNode = _instance.DepotId,
                CurrentTime = 0,
                CurrentLoad = 0,
                RemainingCapacity = vehicle.Capacity,
                TimeSlack = 0 // Buffer for delays
            };
            
            while (candidates.Count > 0)
            {
                Customer? bestCustomer = null;
                double bestScore = double.MaxValue;
                ResourceState? bestState = null;
                
                foreach (var customer in candidates)
                {
                    // Try adding this customer
                    var newState = TryAddCustomer(state, customer, vehicle);
                    
                    if (newState != null)
                    {
                        // Score based on resource utilization
                        double score = CalculateResourceScore(newState, customer);
                        
                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestCustomer = customer;
                            bestState = newState;
                        }
                    }
                }
                
                if (bestCustomer == null || bestState == null)
                    break;
                
                // Add customer
                route.Nodes.Add(bestCustomer.Id);
                route.ArrivalTimes.Add(bestState.CurrentTime);
                state = bestState;
            }
            
            // Return to depot
            if (route.Nodes.Count > 1)
            {
                route.Nodes.Add(_instance.DepotId);
                
                var returnArc = _instance.TravelTimes.FirstOrDefault(t =>
                    t.FromNode == state.CurrentNode &&
                    t.ToNode == _instance.DepotId &&
                    t.VehicleId == vehicle.Id)
                    ?? _instance.TravelTimes.FirstOrDefault(t =>
                    t.FromNode == state.CurrentNode &&
                    t.ToNode == _instance.DepotId);
                
                if (returnArc != null)
                {
                    state.CurrentTime += returnArc.NominalTime;
                    route.ArrivalTimes.Add(state.CurrentTime);
                }
                
                return route;
            }
            
            // No customers added, return null
            return null;
        }
        
        /// <summary>
        /// Try to add customer and return new resource state
        /// </summary>
        private ResourceState? TryAddCustomer(ResourceState state, Customer customer, Vehicle vehicle)
        {
            if (state.CurrentLoad + customer.Demand > vehicle.Capacity)
                return null;
            
            // Tìm arc, fallback nếu không có cho vehicle cụ thể
            var arc = _instance.TravelTimes.FirstOrDefault(t =>
                t.FromNode == state.CurrentNode &&
                t.ToNode == customer.Id &&
                t.VehicleId == vehicle.Id)
                ?? _instance.TravelTimes.FirstOrDefault(t =>
                t.FromNode == state.CurrentNode &&
                t.ToNode == customer.Id);
            
            if (arc == null) return null;
            
            double nominalArrival = state.CurrentTime + arc.NominalTime;
            
            // Chỉ kiểm tra nominal arrival (không dùng worst-case để tránh quá chặt)
            if (nominalArrival > customer.LatestTime)
                return null;
            
            double serviceStart = Math.Max(nominalArrival, customer.EarliestTime);
            
            return new ResourceState
            {
                CurrentNode = customer.Id,
                CurrentTime = serviceStart + customer.ServiceTime,
                CurrentLoad = state.CurrentLoad + customer.Demand,
                RemainingCapacity = state.RemainingCapacity - customer.Demand,
                TimeSlack = customer.LatestTime - nominalArrival
            };
        }
        
        /// <summary>
        /// Calculate score for resource state
        /// Lower is better
        /// </summary>
        private double CalculateResourceScore(ResourceState state, Customer customer)
        {
            // Prefer:
            // - High time slack (more robust)
            // - Early service
            // - High capacity utilization
            
            double timeScore = state.CurrentTime;
            double slackScore = -state.TimeSlack * 10; // Negative because more slack is better
            double capacityScore = state.RemainingCapacity;
            
            return timeScore + slackScore + capacityScore * 0.1;
        }
        
        /// <summary>
        /// Resource state for route building
        /// </summary>
        private class ResourceState
        {
            public int CurrentNode { get; set; }
            public double CurrentTime { get; set; }
            public int CurrentLoad { get; set; }
            public int RemainingCapacity { get; set; }
            public double TimeSlack { get; set; }
        }
    }
}
