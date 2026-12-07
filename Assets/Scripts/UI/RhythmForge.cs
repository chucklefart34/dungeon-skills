using System;
using System.Collections.Generic;
using DungeonSkills.Core;
using DungeonSkills.Input;
using DungeonSkills.Items;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSkills.UI
{
    /// <summary>
    /// The forging minigame: notes fall down four lanes and you strike them as they cross the
    /// anvil line (D F J K / arrow keys / tap the lanes). Every chart is generated fresh from a
    /// random seed (tempo, rhythm and lanes), so it can't be memorised. Accuracy decides the
    /// crafted item's star rating. Pressing with no note nearby costs accuracy, so mashing
    /// doesn't work either.
    /// </summary>
    public class RhythmForge : MonoBehaviour
    {
        public const float PerfectWindow = 0.06f;
        public const float GoodWindow = 0.12f;
        const float LaneWidth = 150f, LaneGap = 14f, HitLineY = 150f, LaneHeight = 640f;
        const float CountIn = 2.4f;

        static readonly Color[] LaneColors =
        {
            new Color(1f, 0.45f, 0.38f), new Color(1f, 0.8f, 0.3f), new Color(0.45f, 0.85f, 0.5f), new Color(0.42f, 0.7f, 1f)
        };
        static readonly string[] LaneKeys = { "D", "F", "J", "K" };
        static readonly float[] LanePitch = { 1f, 1.12f, 1.26f, 1.5f };

        class Note
        {
            public float Time;
            public int Lane;
            public int State;   // 0 pending, 1 hit, 2 missed
            public RectTransform Rt;
            public Image Img;
        }

        GameObject _root;
        RectTransform _laneArea, _resultRoot;
        readonly Image[] _laneFlash = new Image[4];
        readonly RectTransform[] _receptors = new RectTransform[4];
        readonly RectTransform[] _lanes = new RectTransform[4];
        readonly float[] _flash = new float[4];
        Text _title, _accuracyText, _comboText, _judgeText, _countText, _starsPreview, _resultStars, _resultInfo, _resultLabel, _hintText;
        RectTransform _judgeRt, _progressFill;
        readonly List<Note> _notes = new List<Note>();

        Recipe _recipe;
        Action<int> _onDone;
        float _start, _travel, _end, _judgeTime, _resultTime;
        float _points, _stray;
        int _combo, _maxCombo, _perfects, _goods, _misses, _resultStarsValue;
        bool _playing, _finished;

        public bool IsOpen => _root != null && _root.activeSelf;

        public static RhythmForge Create(Transform parent)
        {
            var root = UiFactory.Stretch("RhythmForge", parent);
            var r = root.gameObject.AddComponent<RhythmForge>();
            r.Build(root);
            return r;
        }

        void Build(RectTransform root)
        {
            _root = root.gameObject;
            UiFactory.MakeImage(root, "Dim", new Color(0f, 0f, 0f, 0.72f), null, true);

            var w = UiFactory.Window(root, "ForgeGameWindow", new Vector2(1180f, 990f), "FORGING", ItemIcons.Ui(UiIcon.Craft), Theme.Forge, Abort, out _title);

            // Lane area (centered).
            float totalWidth = 4 * LaneWidth + 3 * LaneGap;
            _laneArea = UiFactory.MakeRect("Lanes", w, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-130f, 40f), new Vector2(totalWidth, LaneHeight + HitLineY));
            _laneArea.gameObject.AddComponent<RectMask2D>();
            for (int i = 0; i < 4; i++)
            {
                int lane = i;
                float x = i * (LaneWidth + LaneGap);
                var laneRt = UiFactory.MakeRect("Lane" + i, _laneArea, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(LaneWidth, 0f));
                _lanes[i] = laneRt;
                UiFactory.MakeImage(laneRt, "LaneBg", new Color(LaneColors[i].r * 0.18f, LaneColors[i].g * 0.18f, LaneColors[i].b * 0.22f, 0.95f), null, true);
                var press = laneRt.gameObject.AddComponent<PressButton>();
                press.OnPress = () => GameInput.PressLane(lane);
                var flash = UiFactory.Stretch("Flash", laneRt);
                _laneFlash[i] = UiFactory.MakeImage(flash, "LaneFlash", new Color(LaneColors[i].r, LaneColors[i].g, LaneColors[i].b, 0f));

                // Receptor (the anvil target) at the hit line.
                var rec = UiFactory.MakeRect("Receptor", laneRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, HitLineY), new Vector2(LaneWidth - 16f, 44f));
                UiFactory.MakeImage(rec, "Receptor", new Color(LaneColors[i].r, LaneColors[i].g, LaneColors[i].b, 0.35f));
                var recInner = UiFactory.Stretch("Inner", rec);
                recInner.offsetMin = new Vector2(6f, 6f);
                recInner.offsetMax = new Vector2(-6f, -6f);
                UiFactory.MakeImage(recInner, "ReceptorInner", new Color(0.05f, 0.04f, 0.07f, 0.9f));
                _receptors[i] = rec;

                var key = UiFactory.MakeRect("Key", laneRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(LaneWidth, 70f));
                UiFactory.Label(key, "KeyText", LaneKeys[i], 44, TextAnchor.MiddleCenter, new Color(LaneColors[i].r, LaneColors[i].g, LaneColors[i].b, 0.9f));
            }
            // Anvil line.
            var line = UiFactory.MakeRect("HitLine", _laneArea, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, HitLineY), new Vector2(0f, 4f));
            var lineImg = line.gameObject.AddComponent<Image>();
            lineImg.color = new Color(1f, 0.85f, 0.55f, 0.6f);
            lineImg.raycastTarget = false;

            // Side panel: accuracy, combo, star preview.
            var side = UiFactory.Card(w, "Side", new Vector2(850f, -100f), new Vector2(300f, 560f));
            UiFactory.TextAt(side, "ACCURACY", new Vector2(20f, -18f), new Vector2(260f, 30f), 22, Theme.Muted);
            _accuracyText = UiFactory.TextAt(side, "100%", new Vector2(20f, -48f), new Vector2(260f, 60f), 48, Color.white);
            UiFactory.TextAt(side, "COMBO", new Vector2(20f, -122f), new Vector2(260f, 30f), 22, Theme.Muted);
            _comboText = UiFactory.TextAt(side, "0", new Vector2(20f, -152f), new Vector2(260f, 60f), 48, Theme.Gold);
            UiFactory.TextAt(side, "QUALITY", new Vector2(20f, -226f), new Vector2(260f, 30f), 22, Theme.Muted);
            _starsPreview = UiFactory.TextAt(side, "", new Vector2(20f, -258f), new Vector2(260f, 50f), 40, Color.white);
            var prog = UiFactory.MakeRect("Progress", side, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -330f), new Vector2(260f, 16f));
            UiFactory.MakeImage(prog, "ProgressBar", new Color(0f, 0f, 0f, 0.5f));
            _progressFill = UiFactory.MakeRect("Fill", prog, Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            UiFactory.MakeImage(_progressFill, "Fill", Theme.Gold);
            _hintText = UiFactory.TextAt(side,
                "Strike notes as they hit the line.\n<color=#ffcf4a>Perfect</color> ±60ms\n<color=#9be38a>Good</color> ±120ms\nStray presses cost accuracy.\n\nKeys: D F J K or arrows.\nOr tap the lanes.",
                new Vector2(20f, -360f), new Vector2(260f, 200f), 20, Theme.Muted);

            var judge = UiFactory.MakeRect("Judge", _laneArea, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, HitLineY + 120f), new Vector2(600f, 80f));
            _judgeRt = judge;
            _judgeText = UiFactory.Label(judge, "JudgeText", "", 52, TextAnchor.MiddleCenter, Color.white);
            var count = UiFactory.MakeRect("Count", _laneArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(600f, 200f));
            _countText = UiFactory.Label(count, "CountText", "", 130, TextAnchor.MiddleCenter, Theme.Gold);

            // Results overlay.
            _resultRoot = UiFactory.Stretch("Results", w);
            _resultRoot.offsetMax = new Vector2(0f, -76f);
            UiFactory.MakeImage(_resultRoot, "ResultsDim", new Color(0.05f, 0.04f, 0.07f, 0.94f), null, true);
            _resultLabel = UiFactory.TextAt(_resultRoot, "", new Vector2(0f, -60f), new Vector2(1180f, 60f), 40, Color.white, TextAnchor.UpperCenter);
            _resultStars = UiFactory.TextAt(_resultRoot, "", new Vector2(0f, -150f), new Vector2(1180f, 150f), 120, Color.white, TextAnchor.UpperCenter);
            _resultInfo = UiFactory.TextAt(_resultRoot, "", new Vector2(140f, -330f), new Vector2(900f, 380f), 28, Color.white, TextAnchor.UpperCenter);
            UiFactory.Button(_resultRoot, "Collect", new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(380f, 90f), Theme.Good, Collect, out _, ItemIcons.Ui(UiIcon.Star), 34);
            _resultRoot.gameObject.SetActive(false);

            _root.SetActive(false);
        }

        // ------------------------------------------------------------ Chart

        /// <summary>Random chart: tempo, rhythm and lanes all from a fresh seed. Rarer items get denser, faster charts.</summary>
        void Generate(Rarity rarity)
        {
            var rng = new System.Random(Guid.NewGuid().GetHashCode() ^ Environment.TickCount);
            int r = (int)rarity;
            float bpm = rng.Next(92, 124) + r * 7;
            float beat = 60f / bpm;
            int target = 14 + r * 5;
            _travel = Mathf.Lerp(1.55f, 1.05f, r / 4f);
            float halfChance = 0.18f + r * 0.12f;
            float chordChance = r >= 3 ? 0.06f * (r - 2) : 0f;
            float restChance = 0.12f;

            foreach (var n in _notes) if (n.Rt != null) Destroy(n.Rt.gameObject);
            _notes.Clear();

            float t = CountIn + 0.6f;
            int lastLane = -1, repeat = 0;
            while (_notes.Count < target)
            {
                int lane = rng.Next(4);
                if (lane == lastLane && ++repeat >= 2) { lane = (lane + 1 + rng.Next(3)) % 4; repeat = 0; }
                else if (lane != lastLane) repeat = 0;
                lastLane = lane;
                AddNote(t, lane, rarity);
                if (rng.NextDouble() < chordChance && _notes.Count < target)
                    AddNote(t, (lane + 1 + rng.Next(3)) % 4, rarity);

                float step = rng.NextDouble() < halfChance ? beat * 0.5f : beat;
                if (rng.NextDouble() < restChance) step += beat;
                t += step;
            }
            _end = t + GoodWindow + 0.6f;
        }

        void AddNote(float time, int lane, Rarity rarity)
        {
            foreach (var n in _notes) if (n.Lane == lane && Mathf.Abs(n.Time - time) < 0.01f) return;
            var rt = UiFactory.MakeRect("Note", _lanes[lane], new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, -200f), new Vector2(LaneWidth - 24f, 36f));
            var img = UiFactory.MakeImage(rt, "NoteBar", LaneColors[lane]);
            var shine = UiFactory.MakeRect("Shine", rt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(-16f, 8f));
            UiFactory.MakeImage(shine, "NoteShine", new Color(1f, 1f, 1f, 0.45f));
            _notes.Add(new Note { Time = time, Lane = lane, Rt = rt, Img = img });
        }

        // ------------------------------------------------------------ Flow

        public void Play(Recipe recipe, Action<int> onDone)
        {
            _recipe = recipe;
            _onDone = onDone;
            var item = recipe.Result;
            _title.text = $"FORGING  <color=#{RarityInfo.Hex(item.Rarity)}>{item.DisplayName}</color>";
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            _resultRoot.gameObject.SetActive(false);
            Generate(item.Rarity);
            _points = _stray = 0f;
            _combo = _maxCombo = _perfects = _goods = _misses = 0;
            _start = Time.unscaledTime;
            _playing = true;
            _finished = false;
            _judgeText.text = "";
            for (int i = 0; i < 4; i++) _flash[i] = 0f;
        }

        float SongTime => Time.unscaledTime - _start;

        float Accuracy
        {
            get
            {
                int judged = _perfects + _goods + _misses;
                float denom = judged + _stray * 0.5f;
                return denom <= 0f ? 1f : Mathf.Clamp01(_points / denom);
            }
        }

        /// <summary>Accuracy over the whole chart (unplayed notes count as misses).</summary>
        float FinalAccuracy
        {
            get
            {
                float denom = _notes.Count + _stray * 0.5f;
                return denom <= 0f ? 0f : Mathf.Clamp01(_points / denom);
            }
        }

        void Update()
        {
            if (!IsOpen) return;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < 4; i++)
            {
                _flash[i] = Mathf.Max(0f, _flash[i] - dt * 5f);
                var c = _laneFlash[i].color;
                c.a = _flash[i] * 0.35f;
                _laneFlash[i].color = c;
                float s = 1f + _flash[i] * 0.12f;
                _receptors[i].localScale = new Vector3(s, s, 1f);
            }
            AnimateJudge(dt);

            if (_finished)
            {
                AnimateResults(dt);
                if (GameInput.EscapePressed || Input_Confirm()) Collect();
                return;
            }
            if (!_playing) return;

            float now = SongTime;
            // Count-in: 3, 2, 1.
            if (now < CountIn)
            {
                int n = Mathf.CeilToInt((CountIn - now) / (CountIn / 3f));
                string txt = n.ToString();
                if (_countText.text != txt)
                {
                    _countText.text = txt;
                    Sfx.Play(SfxId.Click, 0.9f, n == 1 ? 1.5f : 1.1f, 0f);
                }
                float k = ((CountIn - now) % (CountIn / 3f)) / (CountIn / 3f);
                _countText.transform.localScale = Vector3.one * (0.8f + k * 0.5f);
            }
            else if (_countText.text != "")
            {
                _countText.text = now < CountIn + 0.5f ? "FORGE!" : "";
                _countText.transform.localScale = Vector3.one;
            }

            // Input.
            for (int lane = 0; lane < 4; lane++)
                if (GameInput.ConsumeLane(lane)) Press(lane, now);

            // Move notes; mark late ones as missed.
            foreach (var n in _notes)
            {
                if (n.State == 1) continue;
                float y = HitLineY + (n.Time - now) / _travel * LaneHeight;
                n.Rt.anchoredPosition = new Vector2(0f, y);
                if (n.State == 0 && now - n.Time > GoodWindow)
                {
                    n.State = 2;
                    _misses++;
                    _combo = 0;
                    Judge("MISS", new Color(1f, 0.45f, 0.4f));
                    Sfx.Play(SfxId.NoteMiss, 0.5f);
                }
                if (n.State == 2) n.Img.color = new Color(0.35f, 0.3f, 0.35f, Mathf.Clamp01(1f - (now - n.Time) * 2f));
            }

            float acc = Accuracy;
            _accuracyText.text = $"{acc * 100f:0}%";
            _comboText.text = _combo > 0 ? $"{_combo}" : "0";
            _starsPreview.text = StarRating.Text(StarRating.FromAccuracy(acc));
            float prog = Mathf.Clamp01((now - CountIn) / Mathf.Max(0.1f, _end - CountIn));
            _progressFill.anchorMax = new Vector2(prog, 1f);

            if (now >= _end) Finish(false);
        }

        static bool Input_Confirm()
        {
#if ENABLE_INPUT_SYSTEM
            var k = UnityEngine.InputSystem.Keyboard.current;
            return k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.Space);
#else
            return false;
#endif
        }

        void Press(int lane, float now)
        {
            _flash[lane] = 1f;
            Note best = null;
            float bestDt = float.MaxValue;
            foreach (var n in _notes)
            {
                if (n.State != 0 || n.Lane != lane) continue;
                float d = Mathf.Abs(n.Time - now);
                if (d < bestDt) { bestDt = d; best = n; }
            }
            if (best == null || bestDt > GoodWindow)
            {
                // A press with nothing to hit. Ignore during the count-in.
                if (now > CountIn) _stray++;
                Sfx.Play(SfxId.NoteMiss, 0.25f, 1.4f);
                return;
            }
            best.State = 1;
            best.Rt.gameObject.SetActive(false);
            _combo++;
            _maxCombo = Mathf.Max(_maxCombo, _combo);
            if (bestDt <= PerfectWindow)
            {
                _perfects++;
                _points += 1f;
                Judge("PERFECT", Theme.Gold);
            }
            else
            {
                _goods++;
                _points += 0.6f;
                Judge("GOOD", new Color(0.6f, 0.9f, 0.55f));
            }
            Sfx.Play(SfxId.NoteHit, 0.7f, LanePitch[lane], 0.01f);
        }

        void Judge(string text, Color color)
        {
            _judgeText.text = text;
            _judgeText.color = color;
            _judgeTime = 0f;
        }

        void AnimateJudge(float dt)
        {
            if (string.IsNullOrEmpty(_judgeText.text)) return;
            _judgeTime += dt;
            float s = _judgeTime < 0.08f ? Mathf.Lerp(1.4f, 1f, _judgeTime / 0.08f) : 1f;
            _judgeRt.localScale = new Vector3(s, s, 1f);
            var c = _judgeText.color;
            c.a = _judgeTime > 0.45f ? Mathf.Clamp01(1f - (_judgeTime - 0.45f) * 4f) : 1f;
            _judgeText.color = c;
        }

        /// <summary>Closing mid-forge ruins the piece: it still comes out, but at 1 star.</summary>
        void Abort()
        {
            if (_finished) { Collect(); return; }
            if (_playing) Finish(true);
        }

        void Finish(bool aborted)
        {
            _playing = false;
            _finished = true;
            float acc = aborted ? 0f : FinalAccuracy;
            _resultStarsValue = aborted ? 1 : StarRating.FromAccuracy(acc);
            _resultTime = 0f;
            _countText.text = "";
            _resultRoot.gameObject.SetActive(true);
            var item = _recipe.Result;
            _resultLabel.text = aborted ? "<color=#ff9b8a>Forging interrupted!</color>" : $"<color=#{RarityInfo.Hex(item.Rarity)}>{item.DisplayName}</color>";
            _resultStars.text = "";
            string mult = $"x{StarRating.Multiplier(_resultStarsValue):0.00} base stats";
            _resultInfo.text = aborted
                ? $"You walked away from the anvil, so the piece came out crude.\n\n<b>{StarRating.Label(1)}</b>  ({mult})"
                : $"<b><size=36>{StarRating.Label(_resultStarsValue)}</size></b>   <color=#a8a0b8>{mult}</color>\n\n" +
                  $"Accuracy <b>{acc * 100f:0.0}%</b>\n" +
                  $"<color=#ffcf4a>Perfect {_perfects}</color>    <color=#9be38a>Good {_goods}</color>    <color=#ff8f80>Miss {_misses}</color>    <color=#a8a0b8>Stray {_stray:0}</color>\n" +
                  $"Best combo {_maxCombo} / {_notes.Count}\n\n" +
                  $"<size=22><color=#8a8698>Stars: 2★ 45%   3★ 65%   4★ 82%   5★ 95%</color></size>";
            Sfx.Play(SfxId.CraftDone, 1f, 1f, 0f);
        }

        void AnimateResults(float dt)
        {
            float before = _resultTime;
            _resultTime += dt;
            // Reveal stars one at a time.
            int shown = Mathf.Clamp(Mathf.FloorToInt((_resultTime - 0.25f) / 0.22f) + 1, 0, _resultStarsValue);
            int shownBefore = Mathf.Clamp(Mathf.FloorToInt((before - 0.25f) / 0.22f) + 1, 0, _resultStarsValue);
            if (shown != shownBefore && shown > 0) Sfx.Play(SfxId.NoteHit, 0.8f, 1f + shown * 0.15f, 0f);
            if (shown == _resultStarsValue && shownBefore != shown && _resultStarsValue >= 4) Sfx.Play(SfxId.RareDrop, 0.8f, 1f, 0f);
            _resultStars.text = $"<color=#{StarRating.Gold}>{new string('★', shown)}</color><color=#{StarRating.Empty}>{new string('★', StarRating.Max - shown)}</color>";
        }

        void Collect()
        {
            if (!_finished) return;
            _finished = false;
            foreach (var n in _notes) if (n.Rt != null) Destroy(n.Rt.gameObject);
            _notes.Clear();
            _root.SetActive(false);
            var cb = _onDone;
            _onDone = null;
            cb?.Invoke(_resultStarsValue);
        }
    }
}
