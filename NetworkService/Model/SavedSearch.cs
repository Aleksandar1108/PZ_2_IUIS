using System;

namespace NetworkService.Model
{

    public class SavedSearch
    {
        public string Term { get; set; }
        public bool SearchByName { get; set; }

        public string Name
        {
            get
            {
                string field = SearchByName ? "Name" : "Type";
                return $"{field}: {Term}";
            }
        }
    }
}