using System;
using Cadastral.Models.Base; 

namespace Cadastral.Models
{
    public class RealEstateObject : ModelBase 
    {
        public int Id { get; set; }
        public string CadastralNumber { get; set; }
        public string Address { get; set; }
        public int RegionId { get; set; } 
        public int TypeId { get; set; } 
        public decimal TotalArea { get; set; }
        public int ConstructionYear { get; set; }
        public decimal PhysicalWear { get; set; }

        public string RegionName { get; set; }
        public string RealEstateTypeName { get; set; }

        public RealEstateObject Clone()
        {
            return new RealEstateObject
            {
                Id = this.Id,
                CadastralNumber = this.CadastralNumber,
                Address = this.Address,
                RegionId = this.RegionId,
                TypeId = this.TypeId,
                TotalArea = this.TotalArea,
                ConstructionYear = this.ConstructionYear,
                PhysicalWear = this.PhysicalWear,
                RegionName = this.RegionName,
                RealEstateTypeName = this.RealEstateTypeName
            };
        }
    }
}
