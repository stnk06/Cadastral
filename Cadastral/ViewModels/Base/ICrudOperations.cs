using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Cadastral.ViewModels.Base
{

    public interface ICrudOperations
    {
        bool IsEditing { get; }
        void SaveChanges(); 
        void CancelChanges(); 
        ObservableCollection<object> GetDisplayItems(); 
        Dictionary<string, string> GetDisplayColumnMappings(); 
        string GetDisplayName(); 
    }
}
