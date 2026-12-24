using UnityEngine;

public class CricketPlayerAttributes : MonoBehaviour
{
    public string PlayerId = "hk-01";
    public string DisplayName = "Elias Venn";
    public int JerseyNumber = 1;
    public bool LeftHanded;
    public string BowlingStyle = "right-arm-medium";
    public int Batting = 70;
    public int Power = 70;
    public int Timing = 70;
    public int Bowling = 50;
    public int Fielding = 60;

    public void Apply(CatalogPlayer player, int number)
    {
        if (player == null)
        {
            return;
        }

        PlayerId = player.id;
        DisplayName = player.displayName;
        JerseyNumber = number;
        LeftHanded = player.battingHand == "left";
        BowlingStyle = player.bowlingStyle;
        if (player.ratings != null)
        {
            Batting = player.ratings.batting;
            Power = player.ratings.power;
            Timing = player.ratings.timing;
            Bowling = player.ratings.bowling;
            Fielding = player.ratings.fielding;
        }
    }
}
