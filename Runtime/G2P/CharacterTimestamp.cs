public class CharacterTimestamp
{
    public char Character { get; set; }
    public float StartTime { get; set; }
    public float EndTime { get; set; }
    public string Phoneme { get; set; }
    public float Duration => EndTime - StartTime;
    public CharacterTimestamp(char character, float startTime, float endTime, string phoneme = "")
    {
        Character = character;
        StartTime = startTime;
        EndTime = endTime;
        Phoneme = phoneme;
    }
}
