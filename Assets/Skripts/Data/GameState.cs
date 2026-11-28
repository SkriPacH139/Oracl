using System;

[Serializable]
public class GameState
{
    public int Reputation = 0;
    public int Gold = 50; // Стартовый капитал
    public int FailedQuests = 0;

    public int CurrentDay = 1;
    public int MaxDays = 10;
    public int Energy = 3;
    public int MaxEnergy = 3;

    // Улучшения
    public bool HasDictionary = false;
    public bool HasThermos = false;

    public bool IsGameFinished = false;
}