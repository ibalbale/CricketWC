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

// A dismissal is a snapshot: later strike rotation or actor reuse cannot
// change the name, score or over shown during the wicket presentation.
public sealed class WicketFall
{
    public int Number { get; }
    public int TeamRuns { get; }
    public string Overs { get; }
    public string BatterName { get; }
    public int Runs { get; }
    public int Balls { get; }
    public int Fours { get; }
    public int Sixes { get; }
    public string Dismissal { get; }
    public float StrikeRate => Balls == 0 ? 0f : Runs * 100f / Balls;
    public string Score => Number + "-" + TeamRuns;

    public WicketFall(int number, int teamRuns, string overs, BatterCard batter)
    {
        Number = number;
        TeamRuns = teamRuns;
        Overs = overs;
        BatterName = batter.Name;
        Runs = batter.Runs;
        Balls = batter.Balls;
        Fours = batter.Fours;
        Sixes = batter.Sixes;
        Dismissal = batter.Dismissal;
    }
}

public class ScoreboardManager : MonoBehaviour
{
    public int TeamRuns { get; private set; }
    public int Wickets { get; private set; }
    public int Balls { get; private set; }
    public int Extras { get; private set; }
    public BatterCard Striker { get; private set; }
    public BatterCard NonStriker { get; private set; }
    public string Banner { get; private set; } = "";
    public WicketFall LastWicket => falls.Count == 0 ? null : falls[falls.Count - 1];
    public IReadOnlyList<WicketFall> WicketFalls => falls;
    public IReadOnlyList<string> OverBalls => history;
    public int DisplayedOver { get; private set; } = 1;
    public int MaxWickets => Mathf.Max(1, order.Count - 1);
    public bool AwaitingReplacement { get; private set; }
    public bool CanBringNext => nextBatter < order.Count;
    public BatterCard NextBatter => CanBringNext ? order[nextBatter] : null;
    public float RunRate => Balls <= 0 ? 0f : TeamRuns * 6f / Balls;
    public int PartnershipRuns { get; private set; }
    public int PartnershipBalls { get; private set; }
    public string HistoryText { get; private set; } = "";
    public string FallOfWickets { get; private set; } = "";

    readonly List<string> history = new List<string>();
    readonly List<BatterCard> order = new List<BatterCard>();
    readonly List<WicketFall> falls = new List<WicketFall>();
    int nextBatter = 2;
    bool swapAfterReplacement;
    float bannerUntil;

    public void BeginInnings(IList<BatterCard> battingOrder)
    {
        TeamRuns = Wickets = Balls = Extras = PartnershipRuns = PartnershipBalls = 0;
        history.Clear();
        falls.Clear();
        HistoryText = FallOfWickets = Banner = "";
        bannerUntil = 0f;
        DisplayedOver = 1;
        order.Clear();
        if (battingOrder != null)
            foreach (BatterCard card in battingOrder)
                if (card != null) order.Add(card);
        if (order.Count == 0) order.Add(NewCard("hk-01", "Elias Venn"));
        if (order.Count == 1) order.Add(NewCard("hk-02", "Tomas Calder"));
        foreach (BatterCard card in order)
        {
            card.Runs = card.Balls = card.Fours = card.Sixes = 0;
            card.Out = false;
            card.Dismissal = "not out";
        }
        Striker = order[0];
        NonStriker = order[1];
        nextBatter = 2;
        AwaitingReplacement = swapAfterReplacement = false;
    }

    public void RecordBall(string symbol, int runs, bool legalBall, bool wicket, string dismissal)
    {
        // Ignore duplicate score calls while the wicket is being presented.
        if (AwaitingReplacement || Wickets >= MaxWickets || Striker == null || Striker.Out) return;
        int over = Balls / 6 + 1;
        if (over != DisplayedOver)
        {
            DisplayedOver = over;
            history.Clear();
        }
        runs = Mathf.Max(0, runs);
        if (legalBall)
        {
            Balls++;
            Striker.Balls++;
            PartnershipBalls++;
            Striker.Runs += runs;
            if (runs == 4) Striker.Fours++;
            if (runs == 6) Striker.Sixes++;
        }
        else
        {
            // The prototype's only illegal delivery is a one-run no-ball
            // extra; it must not appear on the striker's batting card.
            Extras += runs;
        }
        TeamRuns += runs;
        PartnershipRuns += runs;

        history.Add(symbol);
        HistoryText = string.Join(" ", history);
        if (wicket)
        {
            Wickets++;
            Striker.Out = true;
            Striker.Dismissal = dismissal;
            var fall = new WicketFall(Wickets, TeamRuns, OversText, Striker);
            falls.Add(fall);
            FallOfWickets += (FallOfWickets.Length == 0 ? "" : "  ") + fall.Score + " (" + fall.BatterName + ")";
            AwaitingReplacement = true;
        }
        else if (legalBall && runs % 2 != 0)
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
        if (!AwaitingReplacement || !CanBringNext) return null;
        BatterCard replacement = order[nextBatter++];
        Striker = replacement;
        AwaitingReplacement = false;
        PartnershipRuns = PartnershipBalls = 0;
        if (swapAfterReplacement) SwapStrike();
        swapAfterReplacement = false;
        return replacement;
    }

    public bool HasPartner() => CanBringNext || (NonStriker != null && !NonStriker.Out);

    public void ShowBanner(string text, float seconds)
    {
        Banner = text;
        bannerUntil = Time.time + seconds;
    }

    public void ClearBanner()
    {
        Banner = "";
        bannerUntil = 0f;
    }

    public string BannerNow => Time.time <= bannerUntil ? Banner : "";
    public string OversText => (Balls / 6) + "." + (Balls % 6);

    void SwapStrike()
    {
        BatterCard swap = Striker;
        Striker = NonStriker;
        NonStriker = swap;
    }

    static BatterCard NewCard(string id, string name) => new BatterCard { Id = id, Name = name };
}
