using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class PlayerRatings
{
    public int batting;
    public int power;
    public int timing;
    public int bowling;
    public int accuracy;
    public int fielding;
    public int stamina;
}

[Serializable]
public class PlayerAppearance
{
    public string skinTone;
    public string hair;
    public bool helmet;
    public string kitSlot;
}

[Serializable]
public class CatalogPlayer
{
    public string id;
    public string teamId;
    public string givenName;
    public string familyName;
    public string displayName;
    public string battingHand;
    public string bowlingStyle;
    public string role;
    public PlayerRatings ratings;
    public PlayerAppearance appearance;
}

[Serializable]
public class CatalogPlayers
{
    public CatalogPlayer[] players;
}

public static class PlayerCatalog
{
    public static List<CatalogPlayer> LoadTeam(string teamId)
    {
        List<CatalogPlayer> result = new List<CatalogPlayer>();
        // Resources are included in desktop and mobile player builds.
        // The old authoring path is only a compatibility fallback.
        TextAsset roster = Resources.Load<TextAsset>("Identities/players");
        string json = roster != null ? roster.text : null;
#if UNITY_EDITOR
        if (string.IsNullOrEmpty(json))
        {
            string path = Path.Combine(Application.dataPath, "Content", "Identities", "players.json");
            if (File.Exists(path)) json = File.ReadAllText(path);
        }
#endif
        if (string.IsNullOrEmpty(json)) return result;
        CatalogPlayers data = JsonUtility.FromJson<CatalogPlayers>(json);
        if (data == null || data.players == null)
        {
            return result;
        }

        for (int i = 0; i < data.players.Length; i++)
        {
            if (data.players[i] != null && data.players[i].teamId == teamId)
            {
                result.Add(data.players[i]);
            }
        }

        return result;
    }

    public static Color SkinColor(string tone)
    {
        switch (tone)
        {
            case "tone-1":
                return new Color(0.93f, 0.78f, 0.66f);
            case "tone-2":
                return new Color(0.84f, 0.66f, 0.5f);
            case "tone-4":
                return new Color(0.55f, 0.36f, 0.24f);
            case "tone-5":
                return new Color(0.38f, 0.24f, 0.16f);
            default:
                return new Color(0.72f, 0.52f, 0.38f);
        }
    }
}
