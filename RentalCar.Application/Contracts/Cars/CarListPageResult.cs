using RentalCar.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RentalCar.Application.Contracts.Cars
{
    public class CarListPageResult
    {
        public List<Car> Cars { get; set; } = new();
        public List<Car> RecommendedCars { get; set; } = new();
        public string CriteriaSummary { get; set; } = string.Empty;
        public object? ReliabilityScores { get; set; }
    }
}
