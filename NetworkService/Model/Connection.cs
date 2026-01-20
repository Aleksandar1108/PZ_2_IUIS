using System;

namespace NetworkService.Model
{

    public class Connection
    {
        public int Id1 { get; set; }
        public int Id2 { get; set; }

        public Connection() { }
        public Connection(int id1, int id2)
        {
            Id1 = id1;
            Id2 = id2;
        }

        public override bool Equals(object obj)
        {
            if (obj is Connection other)
            {

                return (Id1 == other.Id1 && Id2 == other.Id2) || (Id1 == other.Id2 && Id2 == other.Id1);
            }
            return false;
        }

        public override int GetHashCode()
        {

            int min = Math.Min(Id1, Id2);
            int max = Math.Max(Id1, Id2);
            unchecked
            {

                return (min * 397) ^ max;
            }
        }
    }
}