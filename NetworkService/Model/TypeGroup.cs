using System.Collections.ObjectModel;

namespace NetworkService.Model
{
    public class TypeGroup
    {
        public string Name { get; set; }
        public ObservableCollection<TemperatureEntity> Entities { get; set; }
        public bool IsExpanded { get; set; }  

        public TypeGroup(string name)
        {
            Name = name;
            Entities = new ObservableCollection<TemperatureEntity>(); 
            IsExpanded = true; 
        }
    }
}
