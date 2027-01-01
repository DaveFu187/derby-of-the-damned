using System.Collections.Generic;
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
        private float _hudScale = 1f;
        private readonly List<Rect> _hudRects = new List<Rect>();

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
        private GUIStyle _button;
        private GUIStyle _tutorialTag;
        private GUIStyle _tutorialTitle;
        private GUIStyle _tutorialBody;
        private GUIStyle _tutorialCard;
        private GUIStyle _tutorialSmall;
        private GUIStyle _keyLabel;

        private static readonly string[] TutorialTitles =
        {
            "THE OVAL",
            "WHO IS WHO",
            "SCORING",
            "LEAD JAMMER",
            "CONTROLS",
            "THE THREE PLAYS"
        };

        private static readonly string[] TutorialBodies =
        {
            "Skate around the oval counter-clockwise. The pack starts just past the white pivot line, and the pack keeps skating.\n\nYour jammer starts behind at the gold jammer line. A jam lasts 2 minutes.\n\nThe jammer must fight through the pack. Blocking is legal to the front and sides only: no blocking to the back, no tripping, and stay in bounds.\n\nThe inside line opens into the pit. You can skate in, but you are out of bounds and slower until you come back in behind where you left.",
            "JAMMER - star marker. Scores the points.\n\nPIVOT - double stripe. Leads the blockers.\n\nBLOCKERS x3 - hold the pack. They never park: they cruise in the pack and only slow or angle in to block when the enemy jammer is close.\n\nGet past: weave through a gap, push through when you are faster, dash with Shift, and take the turbo off a turn.\n\nYou control the purple Ghastly Monsters. Tab switches skater. AI plays on Easy by default.",
            "The first time your jammer passes the whole pack, it scores nothing. That earns Lead.\n\nAfter that, each opposing blocker you pass scores 1 point. The score flashes +1 and the banner shows PASSED!\n\nPass all four (pivot + 3 blockers) for 4 points per lap.",
            "The first jammer to pass the whole pack cleanly earns Lead Jammer.\n\nThe team with Lead can press Q to call off the jam early.\n\nWhen you have Lead and you are ahead, call it off before the other jammer scores.",
"W A S D / Arrows - point and skate any of 360 degrees. The skater always faces where she skates.\nTAP SPACE TO PUMP. Every tap gives a speed push right away and fills the pump bar. Full bar = sprint.\nWithout pumping the skater glides to a stop. Holding a direction only steers: it does not reach top speed.\nLeft Shift - juke dash.   The camera stays behind your skater and swings as she turns.\nMouse or right stick orbits for a moment, then eases back behind you. Home - reset.\nMOUSE: Left click block. Right click elbow. Middle click power.\nMouse 4 trip.   Mouse 5 whip.   Keys still work: Space / E / Q / X / 2.\nPAD: left stick steer, right stick camera. A block, B elbow, Y trip, LB power, RB whip.\nB - sub.   1 / 2 / 3 - Wall / Whip / Waterfall.   Tab - switch skater.   C - call off (Lead).\nEnter / R - restart after the jam.",
            "1  WALL - two blockers link side by side in front of the enemy jammer.\n\n2  WHIP - a teammate slings your jammer forward for a 1 second burst.\n\n3  WATERFALL - a blocker skates backward into the enemy jammer.\n\nPick one in the pre-jam to start it at the whistle, or call it live."
        };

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

            _button = MakeStyle(22, FontStyle.Bold, TextAnchor.MiddleCenter);
            _button.normal.background = null;
            _button.hover.background = null;
            _button.active.background = null;
            _button.focused.background = null;
            _button.hover.textColor = ReadyColor;
            _button.active.textColor = ReadyColor;
            _tutorialTag = MakeStyle(18, FontStyle.Bold, TextAnchor.MiddleLeft);
            _tutorialTitle = MakeStyle(46, FontStyle.Bold, TextAnchor.MiddleLeft);
            _tutorialBody = MakeStyle(23, FontStyle.Normal, TextAnchor.UpperLeft);
            _tutorialBody.wordWrap = true;
            _tutorialCard = MakeStyle(20, FontStyle.Bold, TextAnchor.MiddleCenter);
            _tutorialSmall = MakeStyle(17, FontStyle.Normal, TextAnchor.MiddleCenter);
            _keyLabel = MakeStyle(26, FontStyle.Bold, TextAnchor.MiddleCenter);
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
            RecordHudRect(rect);
            DrawRect(rect, color);
        }

        private void RecordHudRect(Rect virtualRect)
        {
            _hudRects.Add(new Rect(
                virtualRect.x * _hudScale,
                virtualRect.y * _hudScale,
                virtualRect.width * _hudScale,
                virtualRect.height * _hudScale));
        }

        /// <summary>Pass 7: true when the mouse pointer is over a HUD panel or button.</summary>
        public bool PointerOverHud(Vector3 mouseScreenPosition)
        {
            Vector2 point = new Vector2(mouseScreenPosition.x, Screen.height - mouseScreenPosition.y);
            return DerbyBindings.PointInAnyRect(point, _hudRects);
        }

        private void OnGUI()
        {
            if (_game == null) return;
            EnsureStyles();

            // Fit a 1920x1080 layout to the window. Never let the virtual width fall
            // below 1440, so the side panels never overlap the scoreboard on narrow views.
            float scale = Mathf.Max(0.3f, Mathf.Min(Screen.height / 1080f, Screen.width / 1440f));
            _hudScale = scale;
            _hudRects.Clear();
            float w = Screen.width / scale;
            float h = Screen.height / scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            DrawScoreboard(w);
            DrawPlayPanel(w);
            DrawRefPanel(w);
            DrawControlPanel(w);
            DrawControlsBar(w, h);

            if (_game.State == JamState.PreJam && !_game.TutorialOpen) DrawPreJam(w, h);
            if (_game.State == JamState.RoundOver && !_game.TutorialOpen) DrawRoundOver(w, h);

            DrawBanner(w);
            DrawTutorialButton(w, h);

            if (!_game.TutorialOpen && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.T)
            {
                _game.OpenTutorial();
            }

            if (_game.TutorialOpen) DrawTutorial(w, h);
        }

        // ---------- Tutorial ----------
        private bool DrawButton(Rect rect, string label, Color background)
        {
            RecordHudRect(rect);
            DrawRect(rect, background);
            bool clicked = GUI.Button(rect, label, _button);
            DrawRect(new Rect(rect.x, rect.y, rect.width, 2f), new Color(1f, 1f, 1f, 0.25f));
            return clicked;
        }

        private void DrawTutorialButton(float w, float h)
        {
            float x = w - 24f - 190f;
            float y = 24f + 330f + 10f;
            Rect rect = new Rect(x, y, 190f, 34f);
            if (DrawButton(rect, "TUTORIAL  (T)", new Color(0.08f, 0.09f, 0.13f, 0.92f)))
            {
                _game.OpenTutorial();
            }
        }

        private void DrawTutorial(float w, float h)
        {
            // Pause the game behind the overlay and dim the rink.
            DrawRect(new Rect(0f, 0f, w, h), new Color(0.01f, 0.012f, 0.02f, 0.78f));

            int step = Mathf.Clamp(_game.TutorialStep, 0, DerbyConstants.TutorialStepCount - 1);
            const float panelWidth = 1180f;
            const float panelHeight = 720f;
            float x = (w - panelWidth) * 0.5f;
            float y = (h - panelHeight) * 0.5f;
            DrawPanel(new Rect(x, y, panelWidth, panelHeight), new Color(0.05f, 0.056f, 0.078f, 0.98f));
            DrawRect(new Rect(x, y, panelWidth, 4f), ReadyColor);

            DrawLabel(
                new Rect(x + 44f, y + 22f, panelWidth - 88f, 26f),
                "TUTORIAL   " + (step + 1) + " / " + DerbyConstants.TutorialStepCount,
                _tutorialTag,
                TextDim);
            DrawLabel(new Rect(x + 44f, y + 52f, 600f, 60f), TutorialTitles[step], _tutorialTitle, TextMain);

            // Text column on the left.
            DrawLabel(new Rect(x + 44f, y + 130f, 560f, 440f), TutorialBodies[step], _tutorialBody, TextMain);

            // Diagram panel on the right.
            Rect diagram = new Rect(x + 640f, y + 128f, 496f, 440f);
            DrawRect(diagram, new Color(0.025f, 0.03f, 0.045f, 0.9f));
            DrawRect(new Rect(diagram.x, diagram.y, diagram.width, 2f), new Color(1f, 1f, 1f, 0.12f));
            DrawTutorialDiagram(diagram, step);

            // Buttons.
            float buttonY = y + panelHeight - 78f;
            if (DrawButton(new Rect(x + 44f, buttonY, 160f, 46f), "SKIP", new Color(0.12f, 0.13f, 0.18f, 1f)))
            {
                _game.CloseTutorial();
                return;
            }

            DrawLabel(
                new Rect(x + 220f, buttonY, panelWidth - 440f, 46f),
                "Click the buttons or press Right Arrow / Enter",
                _tutorialSmall,
                TextDim);

            if (step > 0)
            {
                if (DrawButton(new Rect(x + panelWidth - 364f, buttonY, 140f, 46f), "BACK", new Color(0.12f, 0.13f, 0.18f, 1f)))
                {
                    _game.PreviousTutorialStep();
                }
            }

            string nextLabel = step == DerbyConstants.TutorialStepCount - 1 ? "START THE JAM" : "NEXT";
            float nextWidth = step == DerbyConstants.TutorialStepCount - 1 ? 220f : 180f;
            if (DrawButton(new Rect(x + panelWidth - 44f - nextWidth, buttonY, nextWidth, 46f), nextLabel, new Color(0.55f, 0.4f, 0.12f, 1f)))
            {
                _game.NextTutorialStep();
                return;
            }

            if (Event.current.type == EventType.KeyDown)
            {
                if (Event.current.keyCode == KeyCode.RightArrow || Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter)
                {
                    _game.NextTutorialStep();
                }
                else if (Event.current.keyCode == KeyCode.LeftArrow)
                {
                    _game.PreviousTutorialStep();
                }
                else if (Event.current.keyCode == KeyCode.Escape)
                {
                    _game.CloseTutorial();
                }
            }
        }

        private void DrawTutorialDiagram(Rect area, int step)
        {
            float cx = area.x + area.width * 0.5f;
            float cy = area.y + area.height * 0.5f;
            Color gold = DerbyConstants.JammerMarkerColor;
            Color ghastly = DerbyConstants.GhastlyColor;
            Color cryptids = DerbyConstants.CryptidsColor;

            if (step == 0)
            {
                // Oval with counter-clockwise travel arrow.
                float rx = 190f;
                float ry = 130f;
                for (int i = 0; i < 72; i++)
                {
                    float angle = i * Mathf.PI * 2f / 72f;
                    float px = cx + Mathf.Cos(angle) * rx;
                    float py = cy - Mathf.Sin(angle) * ry;
                    DrawRect(new Rect(px - 3f, py - 3f, 6f, 6f), new Color(0.75f, 0.78f, 0.86f, 0.9f));
                }
                // Travel goes counter-clockwise on screen: arrow near the right turn.
                DrawLabel(new Rect(cx + rx + 8f, cy - 16f, 70f, 30f), "^^", _keyLabel, ReadyColor);
                DrawLabel(new Rect(cx - 170f, cy - ry - 48f, 340f, 26f), "PACK STARTS HERE (PIVOT LINE)", _tutorialSmall, TextMain);
                DrawRect(new Rect(cx - 2f, cy - ry + 4f, 4f, 26f), TextMain);
                DrawLabel(new Rect(cx - 190f, cy + ry + 14f, 380f, 26f), "JAMMER STARTS 30 FT BEHIND", _tutorialSmall, gold);
                DrawRect(new Rect(cx - 70f, cy + ry - 18f, 140f, 10f), gold);
                DrawLabel(new Rect(cx - 180f, cy - 14f, 360f, 28f), "SKATE COUNTER-CLOCKWISE", _tutorialSmall, ReadyColor);
            }
            else if (step == 1)
            {
                float rowY = area.y + 78f;
                DrawRect(new Rect(cx - 90f, rowY - 8f, 180f, 108f), new Color(0.1f, 0.11f, 0.16f, 1f));
                DrawRect(new Rect(cx - 34f, rowY + 14f, 68f, 68f), gold);
                DrawLabel(new Rect(cx - 34f, rowY + 14f, 68f, 68f), "*", _overlayDash, new Color(0.12f, 0.1f, 0.02f, 1f));
                DrawLabel(new Rect(cx - 150f, rowY + 108f, 300f, 26f), "JAMMER  -  STAR  -  SCORES", _tutorialSmall, gold);

                rowY = area.y + 214f;
                DrawRect(new Rect(cx - 90f, rowY - 8f, 180f, 108f), new Color(0.1f, 0.11f, 0.16f, 1f));
                DrawRect(new Rect(cx - 34f, rowY + 14f, 20f, 68f), TextMain);
                DrawRect(new Rect(cx + 14f, rowY + 14f, 20f, 68f), TextMain);
                DrawLabel(new Rect(cx - 150f, rowY + 108f, 300f, 26f), "PIVOT  -  DOUBLE STRIPE  -  LEADS", _tutorialSmall, TextMain);

                rowY = area.y + 350f;
                DrawRect(new Rect(cx - 130f, rowY - 8f, 260f, 80f), new Color(0.1f, 0.11f, 0.16f, 1f));
                DrawRect(new Rect(cx - 104f, rowY + 8f, 48f, 48f), ghastly);
                DrawRect(new Rect(cx - 24f, rowY + 8f, 48f, 48f), ghastly);
                DrawRect(new Rect(cx + 56f, rowY + 8f, 48f, 48f), cryptids);
                DrawLabel(new Rect(cx - 200f, rowY + 78f, 400f, 26f), "BLOCKERS x3  -  PROTECT THE JAMMER", _tutorialSmall, ghastly);
            }
            else if (step == 2)
            {
                float rowY = area.y + 110f;
                DrawLabel(new Rect(area.x + 20f, rowY - 62f, area.width - 40f, 26f), "FIRST PASS THROUGH THE PACK", _tutorialSmall, TextDim);
                DrawRect(new Rect(cx - 30f, rowY, 60f, 60f), gold);
                DrawLabel(new Rect(cx - 30f, rowY, 60f, 60f), "J", _keyLabel, new Color(0.12f, 0.1f, 0.02f, 1f));
                DrawRect(new Rect(cx + 70f, rowY, 48f, 48f), cryptids);
                DrawRect(new Rect(cx + 130f, rowY, 48f, 48f), cryptids);
                DrawRect(new Rect(cx + 190f, rowY, 48f, 48f), cryptids);
                DrawLabel(new Rect(area.x + 20f, rowY + 84f, area.width - 40f, 30f), "0 POINTS", _readyText, TextMain);

                rowY = area.y + 290f;
                DrawLabel(new Rect(area.x + 20f, rowY - 62f, area.width - 40f, 26f), "EVERY LATER PASS", _tutorialSmall, TextDim);
                DrawRect(new Rect(cx - 30f, rowY, 60f, 60f), gold);
                DrawLabel(new Rect(cx - 30f, rowY, 60f, 60f), "J", _keyLabel, new Color(0.12f, 0.1f, 0.02f, 1f));
                DrawRect(new Rect(cx + 70f, rowY, 48f, 48f), cryptids);
                DrawRect(new Rect(cx + 130f, rowY, 48f, 48f), cryptids);
                DrawRect(new Rect(cx + 190f, rowY, 48f, 48f), cryptids);
                DrawLabel(new Rect(cx + 76f, rowY - 44f, 140f, 30f), "+1  +1  +1", _readyText, ReadyColor);
                DrawLabel(new Rect(area.x + 20f, rowY + 84f, area.width - 40f, 30f), "1 POINT PER OPPONENT PASSED", _tutorialSmall, ReadyColor);
            }
            else if (step == 3)
            {
                float rowY = area.y + 104f;
                DrawRect(new Rect(cx - 150f, rowY, 60f, 60f), gold);
                DrawLabel(new Rect(cx - 150f, rowY, 60f, 60f), "J", _keyLabel, new Color(0.12f, 0.1f, 0.02f, 1f));
                DrawLabel(new Rect(cx - 80f, rowY + 4f, 300f, 52f), "FIRST CLEAN PASS\n= LEAD JAMMER", _tutorialBody, ReadyColor);

                rowY = area.y + 206f;
                DrawLabel(new Rect(area.x + 20f, rowY, area.width - 40f, 30f), "LEAD JAMMER CAN END THE JAM EARLY", _tutorialSmall, TextMain);
                DrawRect(new Rect(cx - 62f, rowY + 46f, 124f, 116f), new Color(0.1f, 0.11f, 0.16f, 1f));
                DrawRect(new Rect(cx - 58f, rowY + 50f, 116f, 108f), new Color(0.16f, 0.17f, 0.24f, 1f));
                DrawLabel(new Rect(cx - 58f, rowY + 50f, 116f, 108f), "Q", _overlayScore, gold);
                DrawLabel(new Rect(area.x + 20f, rowY + 174f, area.width - 40f, 28f), "PRESS Q TO CALL OFF THE JAM", _tutorialSmall, gold);
            }
            else if (step == 4)
            {
                // Key layout diagram.
                float key = 62f;
                float left = cx - 150f;
                float top = area.y + 54f;
                DrawKey(new Rect(left + key + 6f, top, key, key), "W", gold);
                DrawKey(new Rect(left, top + key + 6f, key, key), "A", TextMain);
                DrawKey(new Rect(left + key + 6f, top + key + 6f, key, key), "S", TextMain);
                DrawKey(new Rect(left + (key + 6f) * 2f, top + key + 6f, key, key), "D", TextMain);
                DrawLabel(new Rect(left + 220f, top, 220f, 28f), "UP = TOP OF SCREEN", _tutorialSmall, gold);
                DrawLabel(new Rect(left + 220f, top + 34f, 220f, 28f), "RIGHT = SCREEN RIGHT", _tutorialSmall, gold);
                DrawLabel(new Rect(left + 220f, top + 78f, 220f, 56f), "Movement follows\nthe camera.", _tutorialSmall, TextDim);

                float rowY = area.y + 244f;
                DrawLabel(new Rect(area.x + 16f, rowY, area.width - 32f, 26f), "SPACE  BLOCK (PACK)  /  TAP TO PUMP", _tutorialSmall, TextMain);
                DrawLabel(new Rect(area.x + 16f, rowY + 34f, area.width - 32f, 26f), "SHIFT JUKE DASH   C CALL OFF   MOUSE LOOK   HOME RESET", _tutorialSmall, TextMain);
                DrawLabel(new Rect(area.x + 16f, rowY + 74f, area.width - 32f, 26f), "1 / 2 / 3  PLAYS", _tutorialSmall, ReadyColor);
                DrawLabel(new Rect(area.x + 16f, rowY + 110f, area.width - 32f, 26f), "E/RC ELBOW  X/M4 TRIP  Q/MMB POWER  M5 WHIP", _tutorialSmall, new Color(1f, 0.55f, 0.45f, 1f));
                DrawLabel(new Rect(area.x + 16f, rowY + 146f, area.width - 32f, 26f), "ENTER / R  RESTART AFTER THE JAM", _tutorialSmall, TextDim);
            }
            else
            {
                float cardW = area.width - 56f;
                float cardH = 104f;
                float cardX = area.x + 28f;
                DrawPlayCard(new Rect(cardX, area.y + 40f, cardW, cardH), "1  WALL", "Two blockers link side by side\nin front of the enemy jammer.", ReadyColor);
                DrawPlayCard(new Rect(cardX, area.y + 164f, cardW, cardH), "2  WHIP", "A teammate slings your jammer\nforward for a fast burst.", ReadyColor);
                DrawPlayCard(new Rect(cardX, area.y + 288f, cardW, cardH), "3  WATERFALL", "A blocker skates backward\ninto the enemy jammer.", ReadyColor);
            }
        }

        private void DrawKey(Rect rect, string label, Color color)
        {
            DrawRect(rect, new Color(0.13f, 0.14f, 0.2f, 1f));
            DrawRect(new Rect(rect.x, rect.y + rect.height - 3f, rect.width, 3f), color);
            DrawLabel(rect, label, _keyLabel, color);
        }

        private void DrawPlayCard(Rect rect, string title, string description, Color accent)
        {
            DrawRect(rect, new Color(0.08f, 0.09f, 0.13f, 1f));
            DrawRect(new Rect(rect.x, rect.y, 4f, rect.height), accent);
            DrawLabel(new Rect(rect.x + 18f, rect.y + 8f, rect.width - 36f, 30f), title, _tutorialCard, accent);
            DrawLabel(new Rect(rect.x + 18f, rect.y + 40f, rect.width - 36f, 60f), description, _tutorialSmall, TextMain);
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

            // Pass 9: the score flashes gold and a +N pops up when the jammer passes a blocker.
            float ghastlyFlash = Mathf.Clamp01(_game.ScoreFlash(TeamId.Ghastly) / 0.7f);
            float cryptidsFlash = Mathf.Clamp01(_game.ScoreFlash(TeamId.Cryptids) / 0.7f);
            Color ghastlyScore = Color.Lerp(TextMain, ReadyColor, ghastlyFlash);
            Color cryptidsScore = Color.Lerp(TextMain, ReadyColor, cryptidsFlash);

            DrawLabel(new Rect(x + 24f, y + 12f, 280f, 30f), "GHASTLY MONSTERS", _teamNameLeft, ghastly);
            DrawLabel(new Rect(x + 24f, y + 38f, 200f, 72f), _game.ScoreGhastly.ToString(), _scoreLeft, ghastlyScore);
            if (ghastlyFlash > 0f)
            {
                DrawLabel(new Rect(x + 150f, y + 58f, 100f, 40f), "+" + _game.LastPassPoints(TeamId.Ghastly), _playValue, ReadyColor);
            }

            DrawLabel(new Rect(x + panelWidth - 304f, y + 12f, 280f, 30f), "THE CRYPTIDS", _teamNameRight, cryptids);
            DrawLabel(new Rect(x + panelWidth - 224f, y + 38f, 200f, 72f), _game.ScoreCryptids.ToString(), _scoreRight, cryptidsScore);
            if (cryptidsFlash > 0f)
            {
                DrawLabel(new Rect(x + panelWidth - 280f, y + 58f, 60f, 40f), "+" + _game.LastPassPoints(TeamId.Cryptids), _playValue, ReadyColor);
            }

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

            DrawLabel(new Rect(x + 16f, y + 80f, panelWidth - 32f, 22f), "CRYPTIDS PLAY  -  AI " + _game.DifficultyName, _small, TextDim);
            DrawLabel(new Rect(x + 16f, y + 102f, panelWidth - 32f, 28f), opponentText, _label, opponentColor);
        }

        private void DrawRefPanel(float w)
        {
            const float panelWidth = 310f;
            const float panelHeight = 132f;
            float x = 24f;
            float y = 24f + 142f + 12f;
            DrawPanel(new Rect(x, y, panelWidth, panelHeight), PanelColor);

            DrawLabel(new Rect(x + 16f, y + 10f, panelWidth - 32f, 20f), "REFEREE  -  30 DEG CONE", _panelTitle, TextDim);
            string watching = _game.RefWatchingSomeone ? "WATCHING: " + _game.RefWatchingName.ToUpper() : "WATCHING: NOBODY";
            Color watchColor = _game.RefWatchingSomeone ? ReadyColor : TextDim;
            DrawLabel(new Rect(x + 16f, y + 30f, panelWidth - 32f, 26f), watching, _label, watchColor);

            string fouls = "FOULS   GHASTLY " + _game.FoulsGhastly + "   CRYPTIDS " + _game.FoulsCryptids;
            DrawLabel(new Rect(x + 16f, y + 58f, panelWidth - 32f, 20f), fouls, _small, new Color(1f, 0.62f, 0.52f, 1f));

            // Penalty box timers for both teams.
            float lineY = y + 82f;
            int shown = 0;
            for (int t = 0; t < 2 && shown < 2; t++)
            {
                TeamId team = (TeamId)t;
                for (int slot = 0; slot < DerbyConstants.RinkSkaterCount && shown < 2; slot++)
                {
                    float left = _game.PenaltyLeftFor(team, slot);
                    if (left <= 0f) continue;
                    Skater skater = _game.GetSkater(team, slot);
                    string name = skater != null ? skater.DisplayName.ToUpper() : "?";
                    DrawLabel(
                        new Rect(x + 16f, lineY, panelWidth - 32f, 20f),
                        "BOX  " + name + "  " + PlaySeconds(left),
                        _small,
                        DerbyConstants.TeamColor(team));
                    lineY += 22f;
                    shown++;
                }
            }
            if (shown == 0)
            {
                DrawLabel(new Rect(x + 16f, lineY, panelWidth - 32f, 20f), "BOX  EMPTY", _small, TextDim);
            }
        }

        private void DrawControlPanel(float w)
        {
            const float panelWidth = 310f;
            const float panelHeight = 330f;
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
            else if (skater.OutOfBounds)
            {
                statusLine = "OUT OF BOUNDS - RE-ENTER BEHIND";
            }
            else if (skater.IsInjured)
            {
                statusLine = "INJURED - OUT FOR THE JAM";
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

            // Sprint stamina bar: fills with each Space tap, drains during the sprint, then cools down.
            float barY = y + 138f;
            DrawLabel(new Rect(x + 16f, barY, panelWidth - 32f, 18f), "PUMP  -  TAP SPACE TO SKATE", _panelTitle, TextDim);
            Rect bar = new Rect(x + 16f, barY + 22f, panelWidth - 32f, 14f);
            DrawRect(bar, new Color(1f, 1f, 1f, 0.09f));
            float charge = Mathf.Clamp01(_game.SprintCharge);
            Color fill = new Color(0.72f, 0.86f, 1f, 0.95f);
            if (_game.SprintActive) fill = new Color(0.55f, 0.92f, 1f, 1f);
            else if (_game.SprintGliding) fill = new Color(0.55f, 0.85f, 0.95f, 0.95f);
            else if (_game.SprintCoolingDown) fill = new Color(0.42f, 0.45f, 0.55f, 0.9f);
            else if (_game.SprintReady) fill = ReadyColor;
            if (charge > 0f) DrawRect(new Rect(bar.x, bar.y, bar.width * charge, bar.height), fill);
            if (_game.SprintActive)
            {
                DrawLabel(bar, "SPRINT!", _tutorialSmall, new Color(0.04f, 0.06f, 0.1f, 1f));
            }
            else if (_game.SprintGliding)
            {
                DrawLabel(bar, "GLIDE", _tutorialSmall, new Color(0.04f, 0.06f, 0.1f, 1f));
            }
            else if (_game.SprintCoolingDown)
            {
                DrawLabel(bar, "COOLDOWN", _tutorialSmall, new Color(0.72f, 0.75f, 0.82f, 1f));
            }
            else if (_game.SprintReady)
            {
                DrawLabel(new Rect(bar.x, bar.y - 24f, bar.width, 18f), "READY", _tutorialSmall, ReadyColor);
            }

            // Bench label: who is on the bench, and the sub changeover countdown.
            float benchY = y + 180f;
            DrawLabel(new Rect(x + 16f, benchY, panelWidth - 32f, 18f), "BENCH  -  B TO SUB", _panelTitle, TextDim);
            string benchText = _game.PlayerSubInProgress
                ? "CHANGING  " + PlaySeconds(_game.PlayerSubChangeoverLeft)
                : _game.BenchName.ToUpper();
            Color benchColor = _game.PlayerSubInProgress ? ReadyColor : TextMain;
            DrawLabel(new Rect(x + 16f, benchY + 20f, panelWidth - 32f, 26f), benchText, _label, benchColor);

            // Monster power: one small power per monster, key Q, on a cooldown bar.
            float powerY = y + 230f;
            DrawLabel(new Rect(x + 16f, powerY, panelWidth - 32f, 18f), "POWER  Q  -  " + _game.ControlledPowerName, _panelTitle, TextDim);
            Rect powerBar = new Rect(x + 16f, powerY + 22f, panelWidth - 32f, 14f);
            DrawRect(powerBar, new Color(1f, 1f, 1f, 0.09f));
            float powerFill = Mathf.Clamp01(_game.ControlledPowerFraction);
            Color powerColor = _game.ControlledPowerReady ? ReadyColor : new Color(0.72f, 0.5f, 0.9f, 0.95f);
            if (powerFill > 0f) DrawRect(new Rect(powerBar.x, powerBar.y, powerBar.width * powerFill, powerBar.height), powerColor);
            if (_game.ControlledPowerReady)
            {
                DrawLabel(powerBar, "READY", _tutorialSmall, new Color(0.04f, 0.06f, 0.1f, 1f));
            }
            else
            {
                DrawLabel(powerBar, PlaySeconds(_game.ControlledPowerCooldownLeft), _tutorialSmall, new Color(0.85f, 0.85f, 0.92f, 1f));
            }

            // Dirty move status: key, cooldown, and whether the last try hit or missed.
            float dirtyY = y + 282f;
            Color dirtyColor = new Color(1f, 0.72f, 0.6f, 1f);
            DrawLabel(new Rect(x + 16f, dirtyY, panelWidth - 32f, 20f), "E  ELBOW  -  " + _game.ElbowStatus, _small, dirtyColor);
            DrawLabel(new Rect(x + 16f, dirtyY + 22f, panelWidth - 32f, 20f), "X  TRIP   -  " + _game.TripStatus, _small, dirtyColor);
        }

        private void DrawControlsBar(float w, float h)
        {
            const float height = 102f;
            float width = Mathf.Min(1520f, w - 32f);
            float x = (w - width) * 0.5f;
            float y = h - height - 14f;
            DrawPanel(new Rect(x, y, width, height), PanelColor);

            DrawLabel(
                new Rect(x + 8f, y + 6f, width - 16f, 26f),
                "MOVE  W A S D / Arrows (any of 360 degrees)     PUMP  tap Space to skate (every tap pushes)     DASH  Left Shift     SPRINT  fill the pump bar     SWITCH  Tab     SUB  B",
                _controls,
                TextMain);
            DrawLabel(
                new Rect(x + 8f, y + 34f, width - 16f, 26f),
                "MOUSE  Left Block   Right Elbow   Middle Power   M4 Trip   M5 Whip     KEYS  Space / E / Q / X / 2   (foul only if the ref sees it)",
                _controls,
                new Color(1f, 0.68f, 0.58f, 1f));
            DrawLabel(
                new Rect(x + 8f, y + 64f, width - 16f, 26f),
                "PAD  left stick steer   right stick camera   A Block   B Elbow   Y Trip   LB Power   RB Whip     CALL OFF C     HOME camera reset     RESTART Enter/R     TUTORIAL T",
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
