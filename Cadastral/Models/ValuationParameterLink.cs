using System;
using System.Globalization;
using Cadastral.Models.Base;

namespace Cadastral.Models
{
    public class ValuationParameterLink : ModelBase
    {

        public int ValuationId { get; set; }
        public int ParameterId { get; set; }

        public string ParameterValue { get; set; } 

        public string RealEstateObjectAddress { get; set; }
        public string ValuationParameterName { get; set; }
        public string ParameterDataType { get; set; } 

        public decimal? ValueNumericParsed
        {
            get
            {
                if (ParameterDataType?.ToLower() == "number" && decimal.TryParse(ParameterValue, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal numValue))
                {
                    return numValue;
                }
                return null;
            }
            set
            {
                if (value.HasValue)
                {
                    ParameterValue = value.Value.ToString(CultureInfo.InvariantCulture);
                }
                else
                {
                    ParameterValue = null;
                }
                OnPropertyChanged();
            }
        }

        public string ValueStringParsed
        {
            get => ParameterDataType?.ToLower() == "string" ? ParameterValue : null;
            set
            {
                ParameterValue = value;
                OnPropertyChanged();
            }
        }

        public DateTime? ValueDateParsed
        {
            get
            {
                if (ParameterDataType?.ToLower() == "date" && DateTime.TryParse(ParameterValue, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dateValue))
                {
                    return dateValue;
                }
                return null;
            }
            set
            {
                if (value.HasValue)
                {
                    ParameterValue = value.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }
                else
                {
                    ParameterValue = null;
                }
                OnPropertyChanged();
            }
        }


        public object DisplayValue
        {
            get
            {
                if (string.IsNullOrWhiteSpace(ParameterValue)) return null;

                switch (ParameterDataType?.ToLower())
                {
                    case "number":
                        if (decimal.TryParse(ParameterValue, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal numValue))
                            return numValue.ToString("N2"); 
                        break;
                    case "string":
                        return ParameterValue;
                    case "date":
                        if (DateTime.TryParse(ParameterValue, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dateValue))
                            return dateValue.ToString("dd.MM.yyyy"); 
                        break;
                }
                return ParameterValue; 
            }
        }

        public ValuationParameterLink Clone()
        {
            var clone = new ValuationParameterLink
            {
                ValuationId = this.ValuationId,
                ParameterId = this.ParameterId,
                ParameterValue = this.ParameterValue, 
                RealEstateObjectAddress = this.RealEstateObjectAddress,
                ValuationParameterName = this.ValuationParameterName,
                ParameterDataType = this.ParameterDataType,
            };

            return clone;
        }
    }
}
