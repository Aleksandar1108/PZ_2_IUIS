using System;
using System.ComponentModel;

namespace NetworkService.Model
{

    public class TemperatureEntity : INotifyPropertyChanged
    {
        private double _value;


        public int Id { get; set; }


        public string Name { get; set; }


        public EntityType Type { get; set; }


        public double Value
        {
            get => _value;
            set
            {
                if (Math.Abs(_value - value) > double.Epsilon)
                {
                    _value = value;
                    OnPropertyChanged(nameof(Value));
                    OnPropertyChanged(nameof(IsValid));
                }
            }
        }


        public bool IsValid => Value >= 250 && Value <= 350;

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}