using UnityEngine;

// Responsive broadcast HUD. No scene canvas or external font is required;
// all values are read from the live match model, not placeholder text.
public class TimingMeterHud : MonoBehaviour
{
    public BallPrototypeDirector Director;
    public Transform Ball;
    public Transform Batter;
    public Transform Bat;
    public Transform Stumps;
    public bool ShowDiagnostics;

    static readonly Color Navy = new Color32(13, 28, 42, 242);
    static readonly Color Dark = new Color32(8, 19, 31, 235);
    static readonly Color Row = new Color32(23, 45, 59, 247);
    static readonly Color Teal = new Color32(63, 207, 183, 255);
    static readonly Color Gold = new Color32(250, 194, 89, 255);
    static readonly Color Muted = new Color32(174, 197, 209, 255);
    static readonly Color Red = new Color32(241, 88, 98, 255);
    static readonly Color Green = new Color32(74, 180, 106, 255);
    const float Margin = 14f;

    Texture2D white;
    GUIStyle label;
    GUIStyle worldStyle;

    void Awake() => white = Texture2D.whiteTexture;

    void OnGUI()
    {
        if (Director == null) return;
        EnsureStyles();
        if (Director.DeliveryLive || Director.BallInPlay)
        {
            DrawBallMarker();
            DrawWorldLabel(Ball, "Ball", new Color(1f, 0.95f, 0.2f), 0.22f);
        }

        // Work in safe-area logical pixels. Scale down only as needed on
        // narrow mobile screens; keep the panel pinned to the top-left.
        Rect safe = Screen.safeArea;
        if (safe.width <= 0f || safe.height <= 0f) safe = new Rect(0, 0, Screen.width, Screen.height);
        float scale = Mathf.Clamp(Mathf.Min(safe.width / 1150f, safe.height / 650f), 0.55f, 1.65f);
        float w = safe.width / scale;
        float h = safe.height / scale;
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x, Screen.height - safe.yMax, 0), Quaternion.identity, new Vector3(scale, scale, 1));
        try
        {
            float panelWidth = Mathf.Min(352f, w - 2f * Margin);
            DrawScoreboard(new Rect(Margin, Margin, panelWidth, 262f));

            if (Director.WicketPresentation && Director.Scoreboard != null && Director.Scoreboard.LastWicket != null)
                DrawWicket(new Rect(Margin, h - 150f - Margin, panelWidth, 150f), Director.Scoreboard.LastWicket);
            else if (Director.EnteringBatter && Director.IncomingBatter != null)
                DrawIncoming(new Rect(Margin, h - 138f - Margin, panelWidth, 138f), Director.IncomingBatter);
            else if (Director.InningsOver)
                DrawInningsEnd(w, h);
            else
                DrawPlayStatus(w, h);

            if (ShowDiagnostics)
            {
                DeviceProfilerHud profiler = GetComponent<DeviceProfilerHud>();
                if (profiler != null)
                    Text(new Rect(w - 190f, Margin, 176f, 26f), profiler.Summary, 12, Muted, false, TextAnchor.MiddleRight);
            }
        }
        finally { GUI.matrix = previous; }
    }

    void DrawScoreboard(Rect r)
    {
        ScoreboardManager board = Director.Scoreboard;
        float x = r.x, y = r.y, w = r.width;
        DrawRect(r, Navy);
        DrawRect(new Rect(x, y, 4, r.height), Teal);
        DrawRect(new Rect(x + 4, y, w - 4, 28), Dark);
        Text(new Rect(x + 13, y, w - 26, 28), "HARBOR KINGS  vs  RIDGE FALCONS", 12, Muted, true);

        int runs = board != null ? board.TeamRuns : Director.Runs;
        int wickets = board != null ? board.Wickets : Director.Wickets;
        string overs = board != null ? board.OversText : Director.BallsBowled / 6 + "." + Director.BallsBowled % 6;
        Text(new Rect(x + 12, y + 29, w * .47f, 53), runs + "/" + wickets, 37, Color.white, true);
        Text(new Rect(x + w * .48f, y + 33, w * .52f - 12, 22), "OVERS  " + overs + "/" + BallPrototypeDirector.OversLimit, 16, Color.white, true, TextAnchor.MiddleRight);
        Text(new Rect(x + w * .45f, y + 56, w * .55f - 12, 20), "CRR " + (board != null ? board.RunRate.ToString("0.00") : "0.00") +
            "   Extras " + (board != null ? board.Extras : 0), 12, Muted, false, TextAnchor.MiddleRight);

        DrawRect(new Rect(x + 12, y + 83, w - 24, 1), Row);
        float stats = x + w - 120;
        Text(new Rect(x + 14, y + 85, w - 144, 20), "BATTER", 11, Muted, true);
        StatHeaders(stats, y + 85);
        DrawBatter(new Rect(x + 9, y + 105, w - 18, 28), board != null ? board.Striker : null, true);
        DrawBatter(new Rect(x + 9, y + 135, w - 18, 28), board != null ? board.NonStriker : null, false);

        DrawRect(new Rect(x + 12, y + 169, w - 24, 1), Row);
        DrawOver(new Rect(x + 13, y + 172, w - 26, 29), board);
        Text(new Rect(x + 13, y + 203, 104, 16), "FALL OF WICKETS", 10, Muted, true);
        if (board != null)
            Text(new Rect(x + 120, y + 203, w - 133, 16),
                "Partnership " + board.PartnershipRuns + " (" + board.PartnershipBalls + "b)", 10, Muted, false, TextAnchor.MiddleRight);
        string scores = "";
        if (board != null && board.WicketFalls.Count > 0)
        {
            for (int i = 0; i < board.WicketFalls.Count; i++)
            {
                if (i > 0) scores += "  ";
                scores += board.WicketFalls[i].Score;
            }
        }
        Text(new Rect(x + 13, y + 219, w - 26, 19), scores.Length == 0 ? "None" : scores, 12, scores.Length == 0 ? Muted : Gold, false, TextAnchor.MiddleLeft, false, true);
        if (board != null && board.LastWicket != null)
        {
            WicketFall last = board.LastWicket;
            Text(new Rect(x + 13, y + 239, w - 26, 18), "Last: " + last.BatterName + " " + last.Runs + " (" + last.Balls + "b) • " + last.Dismissal, 11, Muted, false, TextAnchor.MiddleLeft, false, true);
        }
    }

    void StatHeaders(float x, float y)
    {
        Text(new Rect(x, y, 28, 20), "R", 11, Muted, true, TextAnchor.MiddleRight);
        Text(new Rect(x + 28, y, 28, 20), "B", 11, Muted, true, TextAnchor.MiddleRight);
        Text(new Rect(x + 56, y, 24, 20), "4s", 11, Muted, true, TextAnchor.MiddleRight);
        Text(new Rect(x + 80, y, 24, 20), "6s", 11, Muted, true, TextAnchor.MiddleRight);
    }

    void DrawBatter(Rect r, BatterCard card, bool striker)
    {
        DrawRect(r, Row);
        if (card == null) return;
        bool active = striker && !card.Out;
        DrawRect(new Rect(r.x, r.y, 3, r.height), card.Out ? Red : active ? Teal : Row);
        string name = (active ? "* " : "") + card.Name + (card.Out ? " (out)" : "");
        float x = r.xMax - 111;
        Text(new Rect(r.x + 8, r.y, r.width - 123, r.height), name, 15, card.Out ? Red : Color.white, active, TextAnchor.MiddleLeft, false, true);
        Text(new Rect(x, r.y, 28, r.height), card.Runs.ToString(), 17, active ? Teal : Color.white, true, TextAnchor.MiddleRight);
        Text(new Rect(x + 28, r.y, 28, r.height), card.Balls.ToString(), 14, Muted, false, TextAnchor.MiddleRight);
        Text(new Rect(x + 56, r.y, 24, r.height), card.Fours.ToString(), 13, Muted, false, TextAnchor.MiddleRight);
        Text(new Rect(x + 80, r.y, 24, r.height), card.Sixes.ToString(), 13, Muted, false, TextAnchor.MiddleRight);
    }

    void DrawOver(Rect r, ScoreboardManager board)
    {
        Text(new Rect(r.x, r.y, 79f, r.height), "OVER " + (board != null ? board.DisplayedOver : 1), 11, Muted, true);
        float chip = 23f, gap = 4f;
        int capacity = Mathf.Max(1, Mathf.FloorToInt((r.width - 83f) / (chip + gap)));
        var balls = board != null ? board.OverBalls : null;
        int count = balls != null ? balls.Count : 0;
        int start = Mathf.Max(0, count - capacity);
        float x = r.x + 83;
        if (start > 0)
        {
            Text(new Rect(x, r.y, chip, r.height), "…", 14, Muted, true, TextAnchor.MiddleCenter);
            x += chip + gap;
            start++;
        }
        if (count == 0)
        {
            for (int i = 0; i < Mathf.Min(6, capacity); i++)
            {
                DrawRect(new Rect(x, r.y + 3, chip, chip), Row);
                Text(new Rect(x, r.y + 3, chip, chip), "–", 13, Muted, false, TextAnchor.MiddleCenter);
                x += chip + gap;
            }
        }
        else
        {
            for (int i = start; i < count; i++)
            {
                string ball = balls[i];
                Color bg = ball == "W" ? Red : ball == "4" ? Teal : ball == "6" ? Gold : Row;
                Color fg = ball == "W" || ball == "4" || ball == "6" ? Dark : Color.white;
                DrawRect(new Rect(x, r.y + 3, chip, chip), bg);
                Text(new Rect(x, r.y + 3, chip, chip), ball == "0" ? "•" : ball, 13, fg, true, TextAnchor.MiddleCenter);
                x += chip + gap;
            }
        }
    }

    void DrawWicket(Rect r, WicketFall fall)
    {
        DrawRect(r, Navy);
        DrawRect(new Rect(r.x, r.y, r.width, 29), Red);
        Text(new Rect(r.x + 12, r.y, r.width - 24, 29), "WICKET  " + fall.Number + "   /   " + fall.Dismissal.ToUpperInvariant(), 14, Dark, true);
        Text(new Rect(r.x + 12, r.y + 33, r.width - 24, 28), fall.BatterName, 20, Color.white, true);
        Text(new Rect(r.x + 12, r.y + 65, r.width - 24, 29), fall.Runs + " (" + fall.Balls + " balls)", 25, Color.white, true);
        Text(new Rect(r.x + 12, r.y + 98, r.width - 24, 20), "4s  " + fall.Fours + "    6s  " + fall.Sixes + "    SR  " + fall.StrikeRate.ToString("0.0"), 13, Muted);
        Text(new Rect(r.x + 12, r.y + 123, r.width - 24, 19), "FALL OF WICKET   " + fall.Score + "  •  " + fall.Overs + " overs", 12, Gold, true);
    }

    void DrawIncoming(Rect r, BatterCard card)
    {
        DrawRect(r, Navy);
        DrawRect(new Rect(r.x, r.y, r.width, 29), Teal);
        Text(new Rect(r.x + 12, r.y, r.width - 24, 29), "INCOMING BATTER", 14, Dark, true);
        Text(new Rect(r.x + 12, r.y + 34, r.width - 24, 30), card.Name, 22, Color.white, true);
        bool takingStrike = Director.Scoreboard != null && Director.Scoreboard.Striker == card;
        Text(new Rect(r.x + 12, r.y + 67, r.width - 24, 25), card.Runs + " (" + card.Balls + " balls)", 20, Color.white, true);
        Text(new Rect(r.x + 12, r.y + 96, r.width - 24, 27), takingStrike ? "Taking strike" : "Walking to the non-striker's end", 14, Teal);
    }

    void DrawInningsEnd(float w, float h)
    {
        float width = Mathf.Min(400f, w - 2 * Margin);
        Rect r = new Rect((w - width) * .5f, h - 102f - Margin, width, 102f);
        DrawRect(r, Navy);
        DrawRect(new Rect(r.x, r.y, width, 3), Gold);
        Text(new Rect(r.x + 12, r.y + 7, width - 24, 28), "INNINGS COMPLETE", 18, Gold, true, TextAnchor.MiddleCenter);
        Text(new Rect(r.x + 12, r.y + 38, width - 24, 28), Director.ScoreText, 15, Color.white, true, TextAnchor.MiddleCenter, false, true);
        Text(new Rect(r.x + 12, r.y + 73, width - 24, 20), "Press R to start a new innings", 14, Muted, false, TextAnchor.MiddleCenter);
    }

    void DrawPlayStatus(float w, float h)
    {
        string banner = Director.Scoreboard != null ? Director.Scoreboard.BannerNow : "";
        float width = Mathf.Min(456f, w - 2 * Margin);
        float x = (w - width) * .5f;
        bool timing = Director.DeliveryLive && Director.Role == PlayRole.Batting;
        float height = timing ? 96f : 68f;
        float y = h - height - Margin;
        DrawRect(new Rect(x, y, width, height), Navy);
        if (timing)
        {
            Text(new Rect(x + 10, y + 4, width - 20, 24), "TIME YOUR SHOT  •  SPACE", 13, Color.white, true, TextAnchor.MiddleCenter);
            float bx = x + 18, bw = width - 36, by = y + 32;
            DrawRect(new Rect(bx, by, bw, 17), Dark);
            DrawRect(new Rect(bx + bw * .40f, by, bw * .20f, 17), Green);
            DrawRect(new Rect(bx + bw * .46f, by, bw * .08f, 17), Gold);
            DrawRect(new Rect(bx + Mathf.Clamp01(Director.Timing01) * bw - 2, by - 3, 4, 23), Color.white);
            bool strike = Director.Timing01 >= .42f && Director.Timing01 <= .62f;
            Text(new Rect(x + 10, y + 58, width - 20, 25), strike ? "STRIKE NOW" : Director.StatusText, 17, strike ? Gold : Muted, true, TextAnchor.MiddleCenter);
        }
        else
        {
            string status = !string.IsNullOrEmpty(banner) ? banner : Director.StatusText;
            Text(new Rect(x + 12, y + 4, width - 24, 29), status, 17, !string.IsNullOrEmpty(banner) ? Gold : Color.white, true, TextAnchor.MiddleCenter, false, true);
            string controls = Director.BallInPlay || Director.PresentationBusy ? "Play in progress" :
                Director.Role == PlayRole.Batting ? "A/D move • Arrows aim • Shift loft • Space" :
                "A/D line • W/S length • Space bowl";
            Text(new Rect(x + 10, y + 37, width - 20, 23), controls, 13, Muted, false, TextAnchor.MiddleCenter, false, true);
        }
    }

    void DrawBallMarker()
    {
        Camera camera = Camera.main;
        if (camera == null || Ball == null) return;
        Vector3 screen = camera.WorldToScreenPoint(Ball.position);
        if (screen.z < 0.2f) return;
        float size = Mathf.Clamp(220f / screen.z, 18f, 42f);
        float x = screen.x - size * 0.5f, y = Screen.height - screen.y - size * 0.5f;
        Color color = new Color(1f, 0.95f, 0.15f, 0.95f);
        DrawRect(new Rect(x, y, size, 3f), color);
        DrawRect(new Rect(x, y + size - 3f, size, 3f), color);
        DrawRect(new Rect(x, y, 3f, size), color);
        DrawRect(new Rect(x + size - 3f, y, 3f, size), color);
    }

    void DrawWorldLabel(Transform target, string text, Color color, float height)
    {
        Camera camera = Camera.main;
        if (camera == null || target == null) return;
        Vector3 screen = camera.WorldToScreenPoint(target.position + Vector3.up * height);
        if (screen.z < .2f) return;
        Color previous = GUI.color;
        GUI.color = color;
        GUI.Label(new Rect(screen.x - 40f, Screen.height - screen.y - 28f, 90f, 24f), text, worldStyle);
        GUI.color = previous;
    }

    void EnsureStyles()
    {
        if (label != null) return;
        label = new GUIStyle(GUI.skin.label) { padding = new RectOffset(0, 0, 0, 0), clipping = TextClipping.Clip };
        worldStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
    }

    void Text(Rect rect, string text, int size, Color color, bool bold = false,
        TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false, bool fit = false)
    {
        label.fontSize = size;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.normal.textColor = color;
        label.alignment = align;
        label.wordWrap = wrap;
        if (fit)
        {
            GUIContent content = new GUIContent(text);
            while (label.fontSize > 9 && label.CalcSize(content).x > rect.width) label.fontSize--;
        }
        GUI.Label(rect, text, label);
    }

    void DrawRect(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, white != null ? white : Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
