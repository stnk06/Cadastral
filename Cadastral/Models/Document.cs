using System;
using Cadastral.Models.Base; 

namespace Cadastral.Models
{
    public class Document : ModelBase 
    {
        public int Id { get; set; }
        public int ObjectId { get; set; } 
        public int TypeId { get; set; } 
        public string DocumentNumber { get; set; }
        public DateTime IssueDate { get; set; }

        public string RealEstateObjectAddress { get; set; }
        public string DocumentTypeName { get; set; }

        public Document Clone()
        {
            return new Document
            {
                Id = this.Id,
                ObjectId = this.ObjectId,
                TypeId = this.TypeId,
                DocumentNumber = this.DocumentNumber,
                IssueDate = this.IssueDate,
                RealEstateObjectAddress = this.RealEstateObjectAddress,
                DocumentTypeName = this.DocumentTypeName
            };
        }
    }
}
