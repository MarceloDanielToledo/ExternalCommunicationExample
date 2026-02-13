namespace ExternalServiceCommunication.Models.Persons
{
    public class GetPersonResponse
    {
        public int Count { get; set; }
        public string Name { get; set; }
        public string Gender { get; set; }
        public double? Probability { get; set; }
    }
}
