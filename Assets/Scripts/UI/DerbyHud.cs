using UnityEngine;

namespace DerbyOfTheDamned
{
    /// <summary>
    /// Graybox HUD drawn with IMGUI (OnGUI), so the project needs no prefabs, fonts
    /// or UI packages. Designed on a 1920x1080 canvas and scaled to window height.
    /// </summary>
    public sealed class DerbyHud : MonoBehaviour
    {
        private static readonly Color PanelColor = new Color(0.045f, 0.05f, 0.07f, 0.9f);
        private static readonly Color PanelSoftColor = new Color(0.03f, 0.035f, 0.05f, 0.7f);
        private static readonly Color TextMain = new Color(0.95f, 0.96f, 0.98f, 1f);
        private static readonly Color TextDim = new Color(0.66f, 0.71f, 0.78f, 1f);
        private static readonly Color ReadyColor = new Color(1f, 0.86f, 0.36f, 1f);

        private DerbyGame _game;
        private Texture2D _white;
        private bool _stylesReady;

        private GUIStyle _small;
        private GUIStyle _label;
        private GUIStyle _center;
        private GUIStyle _teamNameLeft;
        private GUIStyle _teamNameRight;
        private GUIStyle _scoreLeft;
        private GUIStyle _scoreRight;
        private GUIStyle _timer;
        private GUIStyle _stateTag;
        private GUIStyle _lead;
        private GUIStyle _panelTitle;
        private GUIStyle _playValue;
        private GUIStyle _skaterName;
        private GUIStyle _banner;
        private GUIStyle _bannerBig;
        private GUIStyle _readyTitle;
        private GUIStyle _readyText;
        private GUIStyle _overlayTag;
        private GUIStyle _overlayTitle;
        private GUIStyle _overlayWinner;
        private GUIStyle _overlayTeam;
        private GUIStyle _overlayScore;
        private GUIStyle _overlayDash;
        private GUIStyle _overlayHint;
        private GUIStyle _controls;

        public void Initialize(DerbyGame game)
        {
            _game = game;
            _white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _white.SetPixel(0, 0, Color.white);
            _white.Apply();
            _white.hideFlags = HideFlags.HideAndDontSave;
        }

        private GUIStyle MakeStyle(int size, FontStyle fontStyle, TextAnchor anchor)
        {
            GUIStyle style = new GUIStyle();
            style.font = GUI.skin.font;
            style.fontSize = size;
            style.fontStyle = fontStyle;
            style.alignment = anchor;
            style.wordWrap = false;
            style.richText = false;
            style.clipping = TextClipping.Overflow;
            style.normal.textColor = TextMain;
            return style;
        }

        private void EnsureStyles()
        {
            if (_stylesReady) return;
            _stylesReady = true;

            _small = MakeStyle(16, FontStyle.Normal, TextAnchor.MiddleLeft);
            _label = MakeStyle(19, FontStyle.Normal, TextAnchor.MiddleLeft);
            _center = MakeStyle(19, FontStyle.Normal, TextAnchor.MiddleCenter);
            _teamNameLeft = MakeStyle(22, FontStyle.Bold, TextAnchor.MiddleLeft);
            _teamNameRight = MakeStyle(22, FontStyle.Bold, TextAnchor.MiddleRight);
            _scoreLeft = MakeStyle(58, FontStyle.Bold, TextAnchor.MiddleLeft);
            _scoreRight = MakeStyle(58, FontStyle.Bold, TextAnchor.MiddleRight);
            _timer = MakeStyle(46, FontStyle.Bold, TextAnchor.MiddleCenter);
            _stateTag = MakeStyle(15, FontStyle.Bold, TextAnchor.MiddleCenter);
            _lead = MakeStyle(21, FontStyle.Bold, TextAnchor.MiddleCenter);
            _panelTitle = MakeStyle(16, FontStyle.Bold, TextAnchor.MiddleLeft);
            _playValue = MakeStyle(25, FontStyle.Bold, TextAnchor.MiddleLeft);
            _skaterName = MakeStyle(30, FontStyle.Bold, TextAnchor.MiddleLeft);
            _banner = MakeStyle(32, FontStyle.Bold, TextAnchor.MiddleCenter);
            _bannerBig = MakeStyle(46, FontStyle.Bold, TextAnchor.MiddleCenter);
            _readyTitle = MakeStyle(78, FontStyle.Bold, TextAnchor.MiddleCenter);
            _readyText = MakeStyle(23, FontStyle.Bold, TextAnchor.MiddleCenter);
            _overlayTag = MakeStyle(16, FontStyle.Bold, TextAnchor.MiddleCenter);
            _overlayTitle = MakeStyle(58, FontStyle.Bold, TextAnchor.MiddleCenter);
            _overlayWinner = MakeStyle(30, FontStyle.Bold, TextAnchor.MiddleCenter);
            _overlayTeam = MakeStyle(24, FontStyle.Bold, TextAnchor.MiddleCenter);
            _overlayScore = MakeStyle(72, FontStyle.Bold, TextAnchor.MiddleCenter);
            _overlayDash = MakeStyle(40, FontStyle.Bold, TextAnchor.MiddleCenter);
            _overlayHint = MakeStyle(24, FontStyle.Bold, TextAnchor.MiddleCenter);
            _controls = MakeStyle(18, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _white);
            GUI.color = previous;
        }

        private void DrawLabel(Rect rect, string text, GUIStyle style, Color color)
        {
            Color previous = GUI.contentColor;
            GUI.contentColor = color;
            GUI.Label(rect, text, style);
            GUI.contentColor = previous;
        }

        private void DrawPanel(Rect rect, Color color)
        {
            DrawRect(rect, color);
        }

        private void OnGUI()
        {
            if (_game == null) return;
            EnsureStyles();

            // Fit a 1920x1080 layout to the window. Never let the virtual width fall
            // below 1440, so the side panels never overlap the scoreboard on narrow views.
            float scale = Mathf.Max(0.3f, Mathf.Min(Screen.height / 1080f, Screen.width / 1440f));
            float w = Screen.width / scale;
            float h = Screen.height / scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            DrawScoreboard(w);
            DrawPlayPanel(w);
            DrawControlPanel(w);
            DrawControlsBar(w, h);

            if (_game.State == JamState.PreJam) DrawPreJam(w, h);
            if (_game.State == JamState.RoundOver) DrawRoundOver(w, h);

            DrawBanner(w);
        }

        // ---------- Top scoreboard ----------
        private void DrawScoreboard(float w)
        {
            const float panelWidth = 720f;
            const float panelHeight = 116f;
            float x = (w - panelWidth) * 0.5f;
            float y = 20f;
            Rect panel = new Rect(x, y, panelWidth, panelHeight);
            DrawPanel(panel, PanelColor);

            Color ghastly = DerbyConstants.GhastlyColor;
            Color cryptids = DerbyConstants.CryptidsColor;

            // Team color strips on the top edge.
            DrawRect(new Rect(x, y, panelWidth * 0.5f - 2f, 5f), ghastly);
            DrawRect(new Rect(x + panelWidth * 0.5f + 2f, y, panelWidth * 0.5f - 2f, 5f), cryptids);

            DrawLabel(new Rect(x + 24f, y + 12f, 280f, 30f), "GHASTLY MONSTERS", _teamNameLeft, ghastly);
            DrawLabel(new Rect(x + 24f, y + 38f, 200f, 72f), _game.ScoreGhastly.ToString(), _scoreLeft, TextMain);

            DrawLabel(new Rect(x + panelWidth - 304f, y + 12f, 280f, 30f), "THE CRYPTIDS", _teamNameRight, cryptids);
            DrawLabel(new Rect(x + panelWidth - 224f, y + 38f, 200f, 72f), _game.ScoreCryptids.ToString(), _scoreRight, TextMain);

            // Clock in the middle.
            DrawRect(new Rect(x + panelWidth * 0.5f - 86f, y + 12f, 1f, panelHeight - 24f), new Color(1f, 1f, 1f, 0.14f));
            DrawRect(new Rect(x + panelWidth * 0.5f + 85f, y + 12f, 1f, panelHeight - 24f), new Color(1f, 1f, 1f, 0.14f));
            DrawLabel(new Rect(x + panelWidth * 0.5f - 85f, y + 8f, 170f, 20f), "JAM CLOCK", _stateTag, TextDim);
            DrawLabel(new Rect(x + panelWidth * 0.5f - 85f, y + 25f, 170f, 56f), FormatClock(_game.TimeLeft), _timer, TextMain);

            string stateText;
            Color stateColor;
            if (_game.State == JamState.PreJam)
            {
                stateText = "PRE-JAM";
                stateColor = ReadyColor;
            }
            else if (_game.State == JamState.Jam)
            {
                stateText = "JAM LIVE";
                stateColor = new Color(0.62f, 0.95f, 0.7f, 1f);
            }
            else
            {
                stateText = "FINAL";
                stateColor = TextDim;
            }
            DrawLabel(new Rect(x + panelWidth * 0.5f - 85f, y + 82f, 170f, 22f), stateText, _stateTag, stateColor);

            // Lead Jammer strip.
            const float leadWidth = 480f;
            const float leadHeight = 36f;
            Rect leadRect = new Rect((w - leadWidth) * 0.5f, y + panelHeight + 8f, leadWidth, leadHeight);
            bool hasLead = _game.LeadTeam >= 0;
            DrawRect(leadRect, new Color(0.03f, 0.035f, 0.05f, 0.82f));
            Color leadColor = hasLead ? ReadyColor : TextDim;
            DrawRect(new Rect(leadRect.x, leadRect.y, leadWidth, 2f), new Color(leadColor.r, leadColor.g, leadColor.b, 0.6f));
            string leadText = hasLead
                ? "LEAD JAMMER: " + DerbyConstants.TeamName((TeamId)_game.LeadTeam).ToUpper()
                : "LEAD JAMMER: NONE";
            DrawLabel(leadRect, leadText, _lead, leadColor);
        }

        // ---------- Side panels ----------
        private void DrawPlayPanel(float w)
        {
            const float panelWidth = 310f;
            const float panelHeight = 142f;
            float x = 24f;
            float y = 24f;
            DrawPanel(new Rect(x, y, panelWidth, panelHeight), PanelColor);
            TeamPlayState play = _game.PlayFor(DerbyGame.PlayerTeam);
            Color teamColor = DerbyConstants.TeamColor(DerbyGame.PlayerTeam);

            DrawLabel(new Rect(x + 16f, y + 10f, panelWidth - 32f, 20f), "YOUR PLAY", _panelTitle, TextDim);

            string statusText;
            Color statusColor;
            if (_game.State == JamState.PreJam)
            {
                if (play.Queued != PlayType.None)
                {
                    statusText = "QUEUED: " + DerbyConstants.PlayName(play.Queued);
                    statusColor = teamColor;
                }
                else
                {
                    statusText = "PICK 1, 2 OR 3";
                    statusColor = TextMain;
                }
            }
            else if (_game.State == JamState.RoundOver)
            {
                statusText = "ROUND OVER";
                statusColor = TextDim;
            }
            else if (play.Active != PlayType.None)
            {
                statusText = DerbyConstants.PlayName(play.Active) + "  " + PlaySeconds(play.ActiveTimeLeft);
                statusColor = ReadyColor;
            }
            else if (play.CooldownLeft > 0f)
            {
                statusText = "COOLDOWN  " + PlaySeconds(play.CooldownLeft);
                statusColor = TextDim;
            }
            else
            {
                statusText = "READY";
                statusColor = new Color(0.65f, 0.95f, 0.72f, 1f);
            }
            DrawLabel(new Rect(x + 16f, y + 30f, panelWidth - 32f, 38f), statusText, _playValue, statusColor);

            DrawRect(new Rect(x + 16f, y + 72f, panelWidth - 32f, 1f), new Color(1f, 1f, 1f, 0.12f));

            TeamPlayState opponent = _game.PlayFor(TeamId.Cryptids);
            string opponentText;
            Color opponentColor;
            if (_game.State == JamState.RoundOver)
            {
                opponentText = "ROUND OVER";
                opponentColor = TextDim;
            }
            else if (opponent.Active != PlayType.None)
            {
                opponentText = DerbyConstants.PlayName(opponent.Active) + "  " + PlaySeconds(opponent.ActiveTimeLeft);
                opponentColor = DerbyConstants.CryptidsColor;
            }
            else if (opponent.Queued != PlayType.None)
            {
                opponentText = "QUEUED: " + DerbyConstants.PlayName(opponent.Queued);
                opponentColor = DerbyConstants.CryptidsColor;
            }
            else if (opponent.CooldownLeft > 0f)
            {
                opponentText = "COOLDOWN  " + PlaySeconds(opponent.CooldownLeft);
                opponentColor = TextDim;
            }
            else
            {
                opponentText = "READY";
                opponentColor = TextDim;
            }

            DrawLabel(new Rect(x + 16f, y + 80f, panelWidth - 32f, 22f), "CRYPTIDS PLAY", _small, TextDim);
            DrawLabel(new Rect(x + 16f, y + 102f, panelWidth - 32f, 28f), opponentText, _label, opponentColor);
        }

        private void DrawControlPanel(float w)
        {
            const float panelWidth = 310f;
            const float panelHeight = 142f;
            float x = w - panelWidth - 24f;
            float y = 24f;
            DrawPanel(new Rect(x, y, panelWidth, panelHeight), PanelColor);

            Skater skater = _game.ControlledSkater;
            if (skater == null) return;

            Color teamColor = DerbyConstants.TeamColor(skater.Team);
            DrawLabel(new Rect(x + 16f, y + 10f, panelWidth - 32f, 20f), "CONTROLLING  (TAB)", _panelTitle, TextDim);
            DrawLabel(new Rect(x + 16f, y + 30f, panelWidth - 32f, 36f), skater.DisplayName.ToUpper(), _skaterName, TextMain);

            string roleLine = DerbyConstants.RoleName(skater.Role) + "  -  " + skater.Species;
            DrawLabel(new Rect(x + 16f, y + 68f, panelWidth - 32f, 22f), roleLine, _small, teamColor);

            string statusLine;
            if (_game.State == JamState.RoundOver)
            {
                statusLine = "Round over";
            }
            else if (skater.Role == SkaterRole.Jammer)
            {
                int trip = _game.GetTripNumber(skater.Team);
                if (trip == 0)
                {
                    statusLine = "INITIAL PASS " + _game.GetInitialPassCount(skater.Team) + "/4  -  NO POINTS YET";
                }
                else
                {
                    statusLine = "SCORING TRIP " + trip + "  -  " + _game.GetTripPassCount(skater.Team) + "/4";
                }
            }
            else
            {
                bool inPack = _game.IsInPack(skater);
                statusLine = inPack ? "IN PACK  -  CAN BLOCK" : "OUT OF PACK  -  BLOCK DISABLED";
            }
            DrawLabel(new Rect(x + 16f, y + 91f, panelWidth - 32f, 22f), statusLine, _small, TextMain);

            string dashLine = skater.DashCooldown <= 0f
                ? "JUKE DASH: READY"
                : "JUKE DASH: " + PlaySeconds(skater.DashCooldown);
            DrawLabel(new Rect(x + 16f, y + 113f, panelWidth - 32f, 20f), dashLine, _small, TextDim);
        }

        private void DrawControlsBar(float w, float h)
        {
            const float height = 74f;
            float width = Mathf.Min(1520f, w - 32f);
            float x = (w - width) * 0.5f;
            float y = h - height - 14f;
            DrawPanel(new Rect(x, y, width, height), PanelColor);

            DrawLabel(
                new Rect(x + 8f, y + 8f, width - 16f, 26f),
                "MOVE  W A S D / Arrows     BRAKE  S / Down     JUKE DASH  Left Shift     BLOCK  Space     SWITCH  Tab",
                _controls,
                TextMain);
            DrawLabel(
                new Rect(x + 8f, y + 38f, width - 16f, 26f),
                "PLAYS  1 Wall    2 Whip    3 Waterfall     CALL OFF JAM  Q (Lead only)     RESTART  Enter / R (round over)",
                _controls,
                TextDim);
        }

        private void DrawPreJam(float w, float h)
        {
            const float panelWidth = 700f;
            const float panelHeight = 160f;
            float x = (w - panelWidth) * 0.5f;
            float y = 448f;
            DrawPanel(new Rect(x, y, panelWidth, panelHeight), PanelSoftColor);
            DrawRect(new Rect(x, y, panelWidth, 3f), ReadyColor);

            float remaining = Mathf.Max(0f, _game.PreJamTimeLeft);
            DrawLabel(new Rect(x, y + 10f, panelWidth, 86f), "READY", _readyTitle, TextMain);
            DrawLabel(
                new Rect(x + 20f, y + 96f, panelWidth - 40f, 30f),
                "CALL A PLAY:  1 WALL   2 WHIP   3 WATERFALL",
                _readyText,
                ReadyColor);
            DrawLabel(
                new Rect(x + 20f, y + 124f, panelWidth - 40f, 26f),
                "Whistle in " + remaining.ToString("0.0") + " s",
                _center,
                TextDim);
        }

        private void DrawRoundOver(float w, float h)
        {
            DrawRect(new Rect(0f, 0f, w, h), new Color(0.01f, 0.012f, 0.02f, 0.72f));

            const float panelWidth = 800f;
            const float panelHeight = 470f;
            float x = (w - panelWidth) * 0.5f;
            float y = (h - panelHeight) * 0.5f - 16f;
            DrawPanel(new Rect(x, y, panelWidth, panelHeight), new Color(0.05f, 0.056f, 0.078f, 0.97f));

            Color ghastly = DerbyConstants.GhastlyColor;
            Color cryptids = DerbyConstants.CryptidsColor;
            DrawRect(new Rect(x, y, panelWidth * 0.5f - 2f, 5f), ghastly);
            DrawRect(new Rect(x + panelWidth * 0.5f + 2f, y, panelWidth * 0.5f - 2f, 5f), cryptids);

            DrawLabel(new Rect(x, y + 20f, panelWidth, 24f), "ROUND OVER", _overlayTag, TextDim);

            string title = _game.EndReason == JamEndReason.CalledOff ? "JAM CALLED OFF" : "TIME EXPIRED";
            DrawLabel(new Rect(x, y + 46f, panelWidth, 70f), title, _overlayTitle, TextMain);

            int ghastlyScore = _game.ScoreGhastly;
            int cryptidsScore = _game.ScoreCryptids;
            string winnerText;
            Color winnerColor;
            if (ghastlyScore > cryptidsScore)
            {
                winnerText = "GHASTLY MONSTERS WIN";
                winnerColor = ghastly;
            }
            else if (cryptidsScore > ghastlyScore)
            {
                winnerText = "THE CRYPTIDS WIN";
                winnerColor = cryptids;
            }
            else
            {
                winnerText = "DRAW";
                winnerColor = ReadyColor;
            }
            DrawLabel(new Rect(x, y + 122f, panelWidth, 38f), winnerText, _overlayWinner, winnerColor);

            float half = panelWidth * 0.5f;
            DrawLabel(new Rect(x + 30f, y + 182f, half - 60f, 30f), "GHASTLY MONSTERS", _overlayTeam, ghastly);
            DrawLabel(new Rect(x + half + 30f, y + 182f, half - 60f, 30f), "THE CRYPTIDS", _overlayTeam, cryptids);
            DrawLabel(new Rect(x + 30f, y + 216f, half - 60f, 92f), ghastlyScore.ToString(), _overlayScore, TextMain);
            DrawLabel(new Rect(x + half + 30f, y + 216f, half - 60f, 92f), cryptidsScore.ToString(), _overlayScore, TextMain);
            DrawLabel(new Rect(x + half - 30f, y + 234f, 60f, 56f), "-", _overlayDash, TextDim);

            string leadLine = _game.LeadTeam >= 0
                ? "Lead Jammer: " + DerbyConstants.TeamName((TeamId)_game.LeadTeam) + "  -  " + title
                : "No Lead Jammer  -  " + title;
            DrawLabel(new Rect(x + 20f, y + 324f, panelWidth - 40f, 28f), leadLine, _center, TextDim);

            DrawRect(new Rect(x + 120f, y + 366f, panelWidth - 240f, 1f), new Color(1f, 1f, 1f, 0.16f));
            DrawLabel(new Rect(x, y + 382f, panelWidth, 40f), "PRESS ENTER OR R TO RESTART", _overlayHint, ReadyColor);
        }

        private void DrawBanner(float w)
        {
            float alpha = _game.BannerAlpha;
            string text = _game.CurrentBanner;
            if (alpha <= 0.01f || string.IsNullOrEmpty(text)) return;

            Color color = _game.CurrentBannerColor;
            color.a = alpha;

            float textWidth = text.Length * 21f;
            float boxWidth = Mathf.Clamp(textWidth + 96f, 300f, Mathf.Min(1100f, w - 40f));
            float boxHeight = 62f;
            float x = (w - boxWidth) * 0.5f;
            float y = 206f;

            DrawRect(new Rect(x, y, boxWidth, boxHeight), new Color(0.02f, 0.025f, 0.04f, 0.85f * alpha));
            DrawRect(new Rect(x, y, boxWidth, 3f), new Color(color.r, color.g, color.b, alpha));
            DrawRect(new Rect(x, y + boxHeight - 3f, boxWidth, 3f), new Color(color.r, color.g, color.b, alpha));

            DrawLabel(new Rect(x + 2f, y + 3f, boxWidth, boxHeight), text, _banner, new Color(0f, 0f, 0f, 0.8f * alpha));
            DrawLabel(new Rect(x, y + 1f, boxWidth, boxHeight), text, _banner, color);
        }

        private static string FormatClock(float seconds)
        {
            int total = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            int minutes = total / 60;
            int secs = total % 60;
            return minutes + ":" + secs.ToString("00");
        }

        private static string PlaySeconds(float seconds)
        {
            return Mathf.Max(0f, seconds).ToString("0.0") + "s";
        }
    }
}
