using System.Collections.Generic;
using UnityEngine;

public class BatterCard
{
    public string Id;
    public string Name;
    public int Runs;
    public int Balls;
    public int Fours;
    public int Sixes;
    public bool Out;
    public string Dismissal = "not out";
    public float StrikeRate => Balls <= 0 ? 0f : Runs * 100f / Balls;
}

public class ScoreboardManager : MonoBehaviour
{
    public int TeamRuns { get; private set; }
    public int Wickets { get; private set; }
    public int Balls { get; private set; }
    public BatterCard Striker { get; private set; }
    public BatterCard NonStriker { get; private set; }
    public string HistoryText { get; private set; } = "";
    public string FallOfWickets { get; private set; } = "";
    public string Banner { get; private set; } = "";

    readonly List<string> history = new List<string>();
    readonly List<BatterCard> order = new List<BatterCard>();
    int nextBatter = 2;
    bool swapAfterReplacement;
    float bannerUntil;

    public void BeginInnings(IList<BatterCard> battingOrder)
    {
        TeamRuns = 0;
        Wickets = 0;
        Balls = 0;
        history.Clear();
        HistoryText = "";
        FallOfWickets = "";
        Banner = "";
        order.Clear();
        if (battingOrder != null)
        {
            order.AddRange(battingOrder);
        }

        Striker = order.Count > 0 ? order[0] : NewCard("hk-01", "Elias Venn");
        NonStriker = order.Count > 1 ? order[1] : NewCard("hk-02", "Tomas Calder");
        nextBatter = 2;
        swapAfterReplacement = false;
    }

    public void RecordBall(string symbol, int runs, bool legalBall, bool wicket, string dismissal)
    {
        if (legalBall)
        {
            Balls++;
            if (Striker != null)
            {
                Striker.Balls++;
            }
        }

        TeamRuns += runs;
        if (Striker != null)
        {
            Striker.Runs += runs;
            if (runs == 4)
            {
                Striker.Fours++;
            }

            if (runs == 6)
            {
                Striker.Sixes++;
            }
        }

        history.Add(symbol);
        if (history.Count > 12)
        {
            history.RemoveAt(0);
        }

        HistoryText = string.Join(" ", history);
        if (wicket && Striker != null)
        {
            Wickets++;
            Striker.Out = true;
            Striker.Dismissal = dismissal;
            FallOfWickets += (FallOfWickets.Length == 0 ? "" : "  ") + Wickets + "-" + TeamRuns + " (" + Striker.Name + ")";
        }
        else if (runs == 1 || runs == 3)
        {
            SwapStrike();
        }

        if (legalBall && Balls % 6 == 0)
        {
            if (wicket) swapAfterReplacement = true;
            else SwapStrike();
        }
    }

    public BatterCard BringNextBatter()
    {
        if (nextBatter >= order.Count)
        {
            return null;
        }

        BatterCard replacement = order[nextBatter++];
        Striker = replacement;
        if (swapAfterReplacement)
        {
            SwapStrike();
            swapAfterReplacement = false;
        }
        return replacement;
    }

    public bool HasPartner()
    {
        return nextBatter < order.Count || (NonStriker != null && !NonStriker.Out);
    }

    public void ShowBanner(string text, float seconds)
    {
        Banner = text;
        bannerUntil = Time.time + seconds;
    }

    public string BannerNow => Time.time <= bannerUntil ? Banner : "";

    public string OversText => (Balls / 6) + "." + (Balls % 6);

    void SwapStrike()
    {
        BatterCard swap = Striker;
        Striker = NonStriker;
        NonStriker = swap;
    }

    static BatterCard NewCard(string id, string name)
    {
        return new BatterCard { Id = id, Name = name };
    }
}
