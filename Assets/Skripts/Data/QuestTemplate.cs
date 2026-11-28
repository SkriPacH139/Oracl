using System;
using System.Collections.Generic;

[Serializable]
public class QuestTemplate
{
    public string QuestType;          // "Kill", "Fetch", "Escort", "Puzzle"
    public string Difficulty;         // "Easy", "Medium", "Hard"
    public int MinReward;
    public int MaxReward;
    public List<string> RequiredKeywords = new List<string>();
    public string LocationTheme;      // "Forest", "Cave", "Castle"
    public string StoryHook;          // Сюжетная завязка (например, "Пропал торговец")

    public QuestTemplate Clone()
    {
        return new QuestTemplate
        {
            QuestType = this.QuestType,
            Difficulty = this.Difficulty,
            MinReward = this.MinReward,
            MaxReward = this.MaxReward,
            RequiredKeywords = new List<string>(this.RequiredKeywords),
            LocationTheme = this.LocationTheme,
            StoryHook = this.StoryHook
        };
    }
}