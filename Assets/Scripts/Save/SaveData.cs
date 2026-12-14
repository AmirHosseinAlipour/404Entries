using System;

[Serializable]
public class SaveData
{
    public const int CurrentVersion = 1;
    public const int TaskCount = 17;

    public int version;
    public bool[] taskCompleted;
    public int playerID = -1;
    public string checkpointId;
}
