using RobustVRPTW.Models;
using RobustVRPTW.Core;

namespace RobustVRPTW.Solvers;

/// <summary>
/// Simple greedy solver for quick results
/// Always finds a solution (may not be optimal)
/// </summary>
public class GreedySolver
{
    private Instance _instance;
    private FeasibilityChecker _checker;
    
    public GreedySolver(Instance instance)
    {
        _instance = instance;
        _checker = new FeasibilityChecker(instance);
    }
    
    public Solution Solve()
    {
        Console.WriteLine("=== Greedy Solver ===");
        Console.WriteLine("Finding quick solution...");
        
        var solution = new Solution(_instance);
        var startTime = DateTime.Now;
        
        try
        {
            // Get all customers except depot
            var unvisited = _instance.Customers
                .Where(c => c.Id != _instance.DepotId)
                .OrderBy(c => c.EarliestTime)
                .ToList();
            
            int vehicleIndex = 0;
            
            while (unvisited.Count > 0 && vehicleIndex < _instance.Vehicles.Count)
            {
                var vehicle = _instance.Vehicles[vehicleIndex];
                var route = new Route(vehicle.Id);
                route.Nodes.Add(_instance.DepotId);
                
                int currentLoad = 0;
                double currentTime = 0;
                int currentNode = _instance.DepotId;
                
                // Greedy: pick nearest feasible customer
                while (unvisited.Count > 0)
                {
                    Customer? bestCustomer = null;
                    double bestDistance = double.MaxValue;
                    
                    foreach (var customer in unvisited)
                    {
                        // Check capacity
                        if (currentLoad + customer.Demand > vehicle.Capacity)
                            continue;
                        
                        // Get travel time
                        var arc = _instance.TravelTimes.FirstOrDefault(t =>
                            t.FromNode == currentNode &&
                            t.ToNode == customer.Id &&
                            t.VehicleId == vehicle.Id);
                        
                        if (arc == null) continue;
                        
                        // Use nominal time for greedy
                        double arrivalTime = currentTime + arc.NominalTime;
                        
                        // Check time window
                        if (arrivalTime > customer.LatestTime)
                            continue;
                        
                        // Wait if arrive early
                        double serviceStart = Math.Max(arrivalTime, customer.EarliestTime);
                        
                        // Calculate distance (for greedy selection)
                        double distance = arc.NominalTime;
                        
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            bestCustomer = customer;
                        }
                    }
                    
                    if (bestCustomer == null)
                        break; // No more feasible customers for this vehicle
                    
                    // Add customer to route
                    route.Nodes.Add(bestCustomer.Id);
                    unvisited.Remove(bestCustomer);
                    
                    // Update state
                    var travelArc = _instance.TravelTimes.First(t =>
                        t.FromNode == currentNode &&
                        t.ToNode == bestCustomer.Id &&
                        t.VehicleId == vehicle.Id);
                    
                    currentTime += travelArc.NominalTime;
                    currentTime = Math.Max(currentTime, bestCustomer.EarliestTime);
                    route.ArrivalTimes.Add(currentTime);
                    currentTime += bestCustomer.ServiceTime;
                    
                    currentLoad += bestCustomer.Demand;
                    currentNode = bestCustomer.Id;
                }
                
                // Return to depot
                if (route.Nodes.Count > 1)
                {
                    route.Nodes.Add(_instance.DepotId);
                    
                    var returnArc = _instance.TravelTimes.FirstOrDefault(t =>
                        t.FromNode == currentNode &&
                        t.ToNode == _instance.DepotId &&
                        t.VehicleId == vehicle.Id);
                    
                    if (returnArc != null)
                    {
                        currentTime += returnArc.NominalTime;
                        route.ArrivalTimes.Add(currentTime);
                    }
                    
                    // Calculate route cost
                    route.TotalCost = CalculateRouteCost(route);
                    solution.Routes.Add(route);
                }
                
                vehicleIndex++;
            }
            
            // Calculate total cost
            solution.ObjectiveValue = solution.Routes.Sum(r => r.TotalCost);
            solution.IsFeasible = (unvisited.Count == 0 && solution.Routes.Count > 0);
            solution.SolutionTime = (DateTime.Now - startTime).TotalSeconds;
            
            Console.WriteLine($"✓ Found solution with {solution.Routes.Count} routes");
            Console.WriteLine($"  Cost: {solution.ObjectiveValue:F2}");
            Console.WriteLine($"  Unvisited: {unvisited.Count}");
            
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
    
    private double CalculateRouteCost(Route route)
    {
        double cost = 0;
        
        for (int i = 0; i < route.Nodes.Count - 1; i++)
        {
            var arc = _instance.TravelTimes.FirstOrDefault(t =>
                t.FromNode == route.Nodes[i] &&
                t.ToNode == route.Nodes[i + 1] &&
                t.VehicleId == route.VehicleId);
            
            if (arc != null)
            {
                cost += arc.Cost;
            }
        }
        
        return cost;
    }
}
