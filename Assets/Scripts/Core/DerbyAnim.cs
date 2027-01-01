using System.Collections.Generic;
using UnityEngine;

namespace DerbyOfTheDamned
{
    /// <summary>Pass 8: animation strip moves. Each move maps to a strip file anim_&lt;monster&gt;_&lt;move&gt;.png.</summary>
    public enum DerbyMove
    {
        None = 0,
        Run = 1,
        Punch = 2,
        Block = 3,
        Elbow = 4,
        Trip = 5,
        Knockdown = 6,
        WallSlam = 7,
        Waterfall = 8
    }

    /// <summary>One horizontal animation strip: frames, frame size and playback speed from its JSON.</summary>
    public sealed class DerbyClip
    {
        public string Name;
        public Sprite[] Frames;
        public int FrameWidth;
        public int FrameHeight;
        public float Fps;

        public int Count { get { return Frames != null ? Frames.Length : 0; } }
        public float Duration { get { return Count / Mathf.Max(1f, Fps); } }
    }

    /// <summary>
    /// Pass 8: loads the per-monster action strips from Resources/DerbyArt/anim.
    /// Each strip is a horizontal PNG anim_&lt;monster&gt;_&lt;move&gt;.png with a small JSON
    /// { frameWidth, frameHeight, count, fps }. A missing strip returns null so the
    /// skater falls back to the roster sheet.
    /// </summary>
    public static class DerbyAnim
    {
        public const string Folder = "DerbyArt/anim/";

        // One-shot action lengths in seconds.
        public const float BlockAnimSeconds = 0.45f;
        public const float DirtyAnimSeconds = 0.55f;
        public const float WaterfallAnimSeconds = 0.9f;
        public const float PunchAnimSeconds = 0.5f;

        /// <summary>Move names in strip order, as used in file names.</summary>
        public static readonly string[] MoveNames = { "run", "punch", "block", "elbow", "trip", "knockdown", "wallslam", "waterfall" };

        /// <summary>Sheet rows 0..9: ozzy, abbot, pickles, jersey, chupa, mummy, bones, vlad, ghoul, brute.</summary>
        private static readonly string[] MonsterKeys = { "ozzy", "abbot", "pickles", "jersey", "chupa", "mummy", "bones", "vlad", "ghoul", "brute" };

        private static readonly Dictionary<int, Dictionary<string, DerbyClip>> Cache = new Dictionary<int, Dictionary<string, DerbyClip>>();

        /// <summary>Monster file key for a roster row, or null when the row is out of range.</summary>
        public static string MonsterForRow(int row)
        {
            if (row < 0 || row >= MonsterKeys.Length) return null;
            return MonsterKeys[row];
        }

        /// <summary>Strip file key for a move, or "" for None.</summary>
        public static string MoveName(DerbyMove move)
        {
            switch (move)
            {
                case DerbyMove.Run: return "run";
                case DerbyMove.Punch: return "punch";
                case DerbyMove.Block: return "block";
                case DerbyMove.Elbow: return "elbow";
                case DerbyMove.Trip: return "trip";
                case DerbyMove.Knockdown: return "knockdown";
                case DerbyMove.WallSlam: return "wallslam";
                case DerbyMove.Waterfall: return "waterfall";
                default: return "";
            }
        }

        /// <summary>Resources path (no extension) for a strip: DerbyArt/anim/anim_&lt;monster&gt;_&lt;move&gt;.</summary>
        public static string ResourcePath(int row, string move)
        {
            string monster = MonsterForRow(row);
            if (monster == null || string.IsNullOrEmpty(move)) return null;
            return Folder + "anim_" + monster + "_" + move;
        }

        /// <summary>
        /// Frame index for elapsed seconds. Run loops; every other move plays once and
        /// holds its last frame until the skater leaves that state.
        /// </summary>
        public static int FrameAt(DerbyMove move, int count, float elapsed, float fps)
        {
            if (count <= 0) return 0;
            int frame = Mathf.FloorToInt(Mathf.Max(0f, elapsed) * Mathf.Max(1f, fps));
            if (move == DerbyMove.Run) return frame % count;
            return Mathf.Clamp(frame, 0, count - 1);
        }

        public static DerbyClip GetClip(int row, DerbyMove move)
        {
            if (move == DerbyMove.None) return null;
            return GetClip(row, MoveName(move));
        }

        /// <summary>Returns the strip for a monster row and move name, or null when it is missing or invalid.</summary>
        public static DerbyClip GetClip(int row, string move)
        {
            string monster = MonsterForRow(row);
            if (monster == null || string.IsNullOrEmpty(move)) return null;

            Dictionary<string, DerbyClip> rowCache;
            if (!Cache.TryGetValue(row, out rowCache))
            {
                rowCache = new Dictionary<string, DerbyClip>();
                Cache[row] = rowCache;
            }

            DerbyClip cached;
            if (rowCache.TryGetValue(move, out cached)) return cached;

            DerbyClip clip = LoadClip(row, move);
            rowCache[move] = clip;
            return clip;
        }

        public static bool HasClip(int row, string move)
        {
            return GetClip(row, move) != null;
        }

        public static void ClearCache()
        {
            Cache.Clear();
        }

        private static DerbyClip LoadClip(int row, string move)
        {
            string path = ResourcePath(row, move);
            if (path == null) return null;

            Texture2D texture = Resources.Load<Texture2D>(path);
            if (texture == null) return null;

            TextAsset json = Resources.Load<TextAsset>(path + ".json");
            if (json == null) json = Resources.Load<TextAsset>(path);
            if (json == null) return null;

            string text = json.text;
            float width, height, count, fps;
            if (!TryReadNumber(text, "frameWidth", out width) ||
                !TryReadNumber(text, "frameHeight", out height) ||
                !TryReadNumber(text, "count", out count) ||
                !TryReadNumber(text, "fps", out fps)) return null;
            int frameWidth = Mathf.RoundToInt(width);
            int frameHeight = Mathf.RoundToInt(height);
            int frameCount = Mathf.RoundToInt(count);
            if (frameWidth <= 0 || frameHeight <= 0 || frameCount <= 0 || fps <= 0f) return null;
            if (texture.width < frameWidth * frameCount || texture.height < frameHeight) return null;
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            Sprite[] frames = new Sprite[frameCount];
            for (int i = 0; i < frameCount; i++)
            {
                Sprite sprite = Sprite.Create(
                    texture,
                    new Rect(i * frameWidth, texture.height - frameHeight, frameWidth, frameHeight),
                    new Vector2(0.5f, 0.5f),
                    DerbyArt.PixelsPerUnit,
                    0,
                    SpriteMeshType.FullRect);
                sprite.name = "Anim_" + MonsterForRow(row) + "_" + move + "_" + i;
                frames[i] = sprite;
            }

            DerbyClip clip = new DerbyClip();
            clip.Name = "anim_" + MonsterForRow(row) + "_" + move;
            clip.Frames = frames;
            clip.FrameWidth = frameWidth;
            clip.FrameHeight = frameHeight;
            clip.Fps = fps;
            return clip;
        }

        /// <summary>Reads one number field from the small strip JSON, for example "fps": 12.</summary>
        private static bool TryReadNumber(string json, string key, out float value)
        {
            value = 0f;
            if (string.IsNullOrEmpty(json)) return false;
            int keyIndex = json.IndexOf("\"" + key + "\"", System.StringComparison.Ordinal);
            if (keyIndex < 0) return false;
            int colon = json.IndexOf(':', keyIndex + key.Length + 2);
            if (colon < 0) return false;
            int i = colon + 1;
            while (i < json.Length && (json[i] == ' ' || json[i] == '\t' || json[i] == '\n' || json[i] == '\r')) i++;
            int start = i;
            while (i < json.Length && ((json[i] >= '0' && json[i] <= '9') || json[i] == '.' || json[i] == '-' || json[i] == '+')) i++;
            if (i <= start) return false;
            return float.TryParse(
                json.Substring(start, i - start),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out value);
        }
    }
}
