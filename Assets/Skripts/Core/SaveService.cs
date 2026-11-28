using UnityEngine;
using Newtonsoft.Json;
using System.IO;

public interface ISaveService
{
    void Save(GameState state);
    GameState Load();
    void DeleteSave();
}

#if UNITY_WEBGL
// Для WebGL используем PlayerPrefs (IndexedDB в браузере)
public class SaveService : ISaveService
{
    private const string SaveKey = "QuestBureau_Save";
    
    public void Save(GameState state) {
        PlayerPrefs.SetString(SaveKey, JsonConvert.SerializeObject(state));
        PlayerPrefs.Save();
    }
    public GameState Load() {
        if (!PlayerPrefs.HasKey(SaveKey)) return new GameState();
        try {
            var state = JsonConvert.DeserializeObject<GameState>(PlayerPrefs.GetString(SaveKey));
            return state ?? new GameState();
        } catch { return new GameState(); }
    }
    public void DeleteSave() { 
        PlayerPrefs.DeleteKey(SaveKey); 
        PlayerPrefs.Save(); 
    }
}
#else
// Для PC и Android используем сохранение в JSON-файл на диске
public class SaveService : ISaveService
{
    private string SavePath => Path.Combine(Application.persistentDataPath, "savegame.json");

    public void Save(GameState state)
    {
        string json = JsonConvert.SerializeObject(state, Formatting.Indented);
        File.WriteAllText(SavePath, json);
    }

    public GameState Load()
    {
        if (!File.Exists(SavePath)) return new GameState();

        try
        {
            string json = File.ReadAllText(SavePath);
            var state = JsonConvert.DeserializeObject<GameState>(json);
            return state ?? new GameState();
        }
        catch
        {
            return new GameState();
        }
    }

    public void DeleteSave()
    {
        if (File.Exists(SavePath))
        {
            File.Delete(SavePath);
        }
    }
}
#endif