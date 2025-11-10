using Cadastral.Models.Base; 

namespace Cadastral.Models
{
    public class ValuationParameter : ModelBase 
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string DataType { get; set; } 
    }
}
