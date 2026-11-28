using System;
using System.Collections.Generic;

[Serializable]
public class GeneratedQuest
{
    public string Title;
    public string Description;
    public string QuestType;
    public string Difficulty;
    public int Reward;
    public string Location;
    public List<string> Objectives = new List<string>();
    public string TrapDescription; // Описание ловушки в квесте
}