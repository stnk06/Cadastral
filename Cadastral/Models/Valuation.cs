using System;
using Cadastral.Models.Base; 

namespace Cadastral.Models
{
    public class Valuation : ModelBase 
    {
        public int Id { get; set; }
        public int ObjectId { get; set; } 
        public DateTime ValuationDate { get; set; }
        public decimal CadastralValue { get; set; }
        public string ValuationMethod { get; set; }

        public string RealEstateObjectAddress { get; set; }

        public Valuation Clone()
        {
            return new Valuation
            {
                Id = this.Id,
                ObjectId = this.ObjectId,
                ValuationDate = this.ValuationDate,
                CadastralValue = this.CadastralValue,
                ValuationMethod = this.ValuationMethod,
                RealEstateObjectAddress = this.RealEstateObjectAddress
            };
        }
    }
}
