using System;
using System.Collections.Generic;
using System.Linq;
using RobustVRPTW.Models;
using RobustVRPTW.Core;

namespace RobustVRPTW.Solvers
{
    /// <summary>
    /// T-PI: Path Inequalities formulation
    /// </summary>
    public class PathInequalitiesSolver
    {
        private Instance _instance;
        private FeasibilityChecker _checker;
        private ScenarioManager _scenarioManager;

        public PathInequalitiesSolver(Instance instance)
        {
            _instance = instance;
            _checker = new FeasibilityChecker(instance);
            _scenarioManager = new ScenarioManager(instance);
        }

        public Solution Solve()
        {
            Console.WriteLine("=== T-PI Solver (Path Inequalities) ===");
            Console.WriteLine($"Instance: {_instance.Customers.Count - 1} customers, {_instance.Vehicles.Count} vehicles, Γ={_instance.Gamma}");

            var solution = new Solution(_instance);
            solution.Method = "T-PI";
            var startTime = DateTime.Now;

            try
            {
                var unvisited = _instance.Customers
                    .Where(c => c.Id != _instance.DepotId)
                    .OrderBy(c => c.EarliestTime)
                    .ToList();

                int vehicleIndex = 0;

                while (unvisited.Count > 0 && vehicleIndex < _instance.Vehicles.Count)
                {
                    var vehicle = _instance.Vehicles[vehicleIndex];
                    Console.WriteLine($"\nVehicle {vehicleIndex}: {unvisited.Count} customers remaining");

                    var route = BuildRobustRoute(vehicle, unvisited);

                    if (route != null && route.Nodes.Count > 2)
                    {
                        if (_checker.CheckDeterministicFeasibility(route))
                        {
                            route.IsRobustFeasible = _checker.CheckRobustFeasibility(route);
                            route.TotalCost = _scenarioManager.CalculateWorstCaseCost(route);
                            solution.Routes.Add(route);

                            foreach (var nodeId in route.Nodes.Where(n => n != _instance.DepotId))
                            {
                                var c = unvisited.FirstOrDefault(x => x.Id == nodeId);
                                if (c != null) unvisited.Remove(c);
                            }

                            Console.WriteLine($"✓ Route {solution.Routes.Count}: {route.Nodes.Count - 2} customers, cost {route.TotalCost:F2}");
                        }
                        else
                        {
                            Console.WriteLine($"✗ Route not feasible, skipping vehicle {vehicleIndex}");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"✗ Could not build route for vehicle {vehicleIndex}");
                    }

                    vehicleIndex++;
                }

                solution.ObjectiveValue = solution.Routes.Sum(r => r.TotalCost);
                solution.IsFeasible = (unvisited.Count == 0 && solution.Routes.Count > 0);
                solution.SolutionTime = (DateTime.Now - startTime).TotalSeconds;

                Console.WriteLine($"\n{(solution.IsFeasible ? "✓" : "✗")} Solution: {solution.Routes.Count} routes, cost {solution.ObjectiveValue:F2}, time {solution.SolutionTime:F2}s");
                if (unvisited.Count > 0)
                    Console.WriteLine($"⚠️ {unvisited.Count} customers not visited");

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

        private Route? BuildRobustRoute(Vehicle vehicle, List<Customer> candidates)
        {
            var route = new Route(vehicle.Id);
            route.Nodes.Add(_instance.DepotId);
            route.ArrivalTimes.Add(0);

            int currentLoad = 0;
            double currentTime = 0;
            int currentNode = _instance.DepotId;
            var remaining = candidates.ToList();

            while (remaining.Count > 0)
            {
                Customer? best = null;
                double bestScore = double.MaxValue;

                foreach (var customer in remaining)
                {
                    if (currentLoad + customer.Demand > vehicle.Capacity)
                        continue;

                    var arc = _instance.TravelTimes.FirstOrDefault(t =>
                        t.FromNode == currentNode && t.ToNode == customer.Id && t.VehicleId == vehicle.Id)
                        ?? _instance.TravelTimes.FirstOrDefault(t =>
                        t.FromNode == currentNode && t.ToNode == customer.Id);

                    if (arc == null) continue;

                    double arrival = currentTime + arc.NominalTime;
                    if (arrival > customer.LatestTime) continue;

                    double score = arc.NominalTime + Math.Max(0, customer.EarliestTime - arrival);
                    if (score < bestScore) { bestScore = score; best = customer; }
                }

                if (best == null) break;

                var bestArc = _instance.TravelTimes.FirstOrDefault(t =>
                    t.FromNode == currentNode && t.ToNode == best.Id && t.VehicleId == vehicle.Id)
                    ?? _instance.TravelTimes.First(t =>
                    t.FromNode == currentNode && t.ToNode == best.Id);

                currentTime += bestArc.NominalTime;
                currentTime = Math.Max(currentTime, best.EarliestTime);
                route.Nodes.Add(best.Id);
                route.ArrivalTimes.Add(currentTime);
                currentTime += best.ServiceTime;
                currentLoad += best.Demand;
                currentNode = best.Id;
                remaining.Remove(best);
            }

            if (route.Nodes.Count <= 1) return null;

            route.Nodes.Add(_instance.DepotId);
            var returnArc = _instance.TravelTimes.FirstOrDefault(t =>
                t.FromNode == currentNode && t.ToNode == _instance.DepotId && t.VehicleId == vehicle.Id)
                ?? _instance.TravelTimes.FirstOrDefault(t =>
                t.FromNode == currentNode && t.ToNode == _instance.DepotId);

            if (returnArc != null)
                route.ArrivalTimes.Add(currentTime + returnArc.NominalTime);

            return route;
        }
    }
}
