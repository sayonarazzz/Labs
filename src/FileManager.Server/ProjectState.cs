namespace FileManager.Server;

public class ProjectState
{
    public int Count { get; private set; } = 0;

    public void RecordRequest()
    {
        Count++;
    }
}