using System;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveData
{
    public float posX, posY, posZ;
    public float rotY;
    public float health;
    public float stamina;
    public int score;
    public bool hasAmmo;
    public int ammoInMag;
    public int reserveAmmo;
}

/// <summary>
/// JSON save/load to persistentDataPath. PendingLoad survives a scene reload so the
/// GameManager can apply the save right after the scene finishes loading.
/// </summary>
public static class SaveSystem
{
    /// <summary>Set before reloading the scene; consumed by GameManager.Start.</summary>
    public static bool PendingLoad;

    static string SavePath => Path.Combine(Application.persistentDataPath, "parkour_save.json");

    public static bool HasSave() => File.Exists(SavePath);

    public static void Save(SaveData data)
    {
        try
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
        }
        catch (Exception e)
        {
            Debug.LogError($"Save failed: {e.Message}");
        }
    }

    public static SaveData Load()
    {
        try
        {
            if (!HasSave()) return null;
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
        }
        catch (Exception e)
        {
            Debug.LogError($"Load failed: {e.Message}");
            return null;
        }
    }
}
