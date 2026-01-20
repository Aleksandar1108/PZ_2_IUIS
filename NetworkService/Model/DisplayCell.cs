using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace NetworkService.Model
{

    public class DisplayCell : INotifyPropertyChanged
    {
        private TemperatureEntity _entity;


        public TemperatureEntity Entity
        {
            get => _entity;
            set
            {
                if (_entity != value)
                {

                    if (_entity != null)
                    {
                        _entity.PropertyChanged -= Entity_PropertyChanged;
                    }
                    _entity = value;

                    if (_entity != null)
                    {
                        _entity.PropertyChanged += Entity_PropertyChanged;
                    }
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasEntity));
                }
            }
        }


        public bool HasEntity => Entity != null;


        public int Index { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private void Entity_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {

            if (e.PropertyName == nameof(TemperatureEntity.IsValid) || e.PropertyName == nameof(TemperatureEntity.Value))
            {
                OnPropertyChanged(nameof(Entity));
            }
        }
    }
}