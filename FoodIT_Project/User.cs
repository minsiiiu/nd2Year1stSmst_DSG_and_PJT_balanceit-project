namespace FoodIT_Project
{
    public class User
    {
        public string Id { get; set; }
        public string Pw { get; set; }
        public string Name { get; set; }
        public int Age { get; set; }
        public string Gender { get; set; }
        public double Height { get; set; }
        public double Weight { get; set; }
        public string Goal { get; set; }
        public string Activity { get; set; }
        public double Bmr { get; set; }
        public double DailyCal { get; set; }
    }
    public class FoodEntry
    {
        public string FoodName { get; set; }
        public int Count { get; set; }
        public double Calories { get; set; }
        public double Carbohydrates { get; set; }
        public double Protein { get; set; }
        public double Fat { get; set; }
        public string Timestamp { get; set; }
    }
}
