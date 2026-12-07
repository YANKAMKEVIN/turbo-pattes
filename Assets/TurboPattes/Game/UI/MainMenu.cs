using System;
using TurboPattes.Core;
using TurboPattes.Game.App;
using TurboPattes.Game.Audio;
using TurboPattes.Game.Kart;
using TurboPattes.Game.Track;
using TurboPattes.Game.UI.Theme;
using TurboPattes.Game.Visuals;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TurboPattes.Game.UI
{
    /// <summary>
    /// Menu de départ, sur fond du vrai circuit : écran titre (caméra qui survole la piste), puis choix du pilote
    /// (kart sur un plateau tournant), du circuit, du nombre de tours et de la difficulté. Changer de circuit
    /// reconstruit la piste derrière le menu (<see cref="CircuitChanged"/>). Souris, tactile, clavier et manette.
    /// </summary>
    public sealed class MainMenu : MonoBehaviour
    {
        enum Screen { Title, Pilot }
        // Lignes navigables de l'écran pilote, au clavier ou à la manette.
        enum Row { Pilot, Mode, Circuit, Laps, Difficulty, Start }

        public Action Play;
        /// <summary>Le joueur a choisi un autre circuit : l'application reconstruit la piste puis appelle <see cref="SetTrack"/>.</summary>
        public Action<int> CircuitChanged;

        readonly UiKit _ui = new();
        Screen _screen;
        Row _row = Row.Start;
        int _pilot, _laps, _circuit, _cup, _shownTrack;
        string[] _circuitNames;
        Difficulty _difficulty;
        GameMode _mode;
        /// <summary>Contre-la-montre : la ligne « Difficulté » devient le choix du fantôme.</summary>
        GhostMode _ghostMode;

        Camera _cam;
        TrackPath _path;
        SoundBank _sound;
        Transform _stage, _turntable;
        GameObject _kart;
        Vector3 _trackCenter;
        float _trackRadius, _titleAngle, _camBlend, _spin, _pilotChangedAt = -10f;
        // Arrivée du logo : remise à zéro à chaque retour sur l'écran titre.
        float _titleShownAt;
        // Grille des circuits : la piste n'est reconstruite qu'au choix validé.
        bool _gridOpen;
        int _gridIndex;
        float[][] _silX, _silZ;

        public void Setup(TrackPath path, Camera cam, SoundBank sound, int circuit)
        {
            _cam = cam;
            _sound = sound;
            _pilot = GameSession.Pilot;
            _laps = Array.IndexOf(GameSession.LapChoices, GameSession.Laps);
            if (_laps < 0) _laps = 1;
            _difficulty = GameSession.Difficulty;
            _ghostMode = GameSession.GhostMode;
            _circuit = circuit;
            _shownTrack = circuit;
            _mode = GameSession.Mode;
            _cup = GameSession.CupChoice;
            _circuitNames = Array.ConvertAll(Circuit.All(), c => c.ShortName);

            _titleShownAt = Time.time;
            BuildStage();
            SetTrack(path);
            ShowPilot(_pilot);
            if (_mode == GameMode.Cup) ShowTrack(Cups.All[_cup].Circuits[0]);
        }

        /// <summary>Recadre le survol et repose le plateau sur la (nouvelle) piste.</summary>
        public void SetTrack(TrackPath path)
        {
            _path = path;
            _trackCenter = Vector3.zero;
            _trackRadius = 0f;
            foreach (var p in path.Points) _trackCenter += p;
            _trackCenter /= path.Points.Length;
            foreach (var p in path.Points) _trackRadius = Mathf.Max(_trackRadius, Vector3.Distance(p, _trackCenter));
            // Plateau posé sur la piste, juste avant la ligne de départ.
            _path.Sample(_path.Length - 20f, out var pos, out var tangent, out _);
            _stage.position = pos;
            _stage.rotation = Quaternion.LookRotation(tangent);
        }

        void BuildStage()
        {
            _stage = new GameObject("MenuStage").transform;
            _stage.SetParent(transform, false);
            MeshKit.Prim(PrimitiveType.Cylinder, _stage, new Vector3(0f, 0.05f, 0f), new Vector3(5.2f, 0.05f, 5.2f), Mats.Lit(new Color(1f, 0.85f, 0.3f)));
            MeshKit.Prim(PrimitiveType.Cylinder, _stage, new Vector3(0f, 0.08f, 0f), new Vector3(4.6f, 0.05f, 4.6f), Mats.Lit(new Color(0.2f, 0.25f, 0.4f)));
            _turntable = new GameObject("Turntable").transform;
            _turntable.SetParent(_stage, false);
            _turntable.localPosition = new Vector3(0f, 0.13f, 0f);
        }

        void ShowPilot(int index)
        {
            _pilot = (index + DriverSpec.Roster.Length) % DriverSpec.Roster.Length;
            if (_kart != null) Destroy(_kart);
            var rig = KartFactory.Build(DriverSpec.Roster[_pilot], _turntable);
            rig.Root.localPosition = Vector3.zero;
            rig.Root.localRotation = Quaternion.identity;
            _kart = rig.Root.gameObject;
            _pilotChangedAt = Time.time;
        }

        // ------------------------------------------------------------------ disposition (partagée Update / OnGUI)

        struct Layout
        {
            public float S;
            public Rect Safe;
            public Rect PlayButton, Back, Go, Prev, Next, Settings;
            public Rect[] Cards, ModeButtons, CircuitButtons, LapButtons, DifficultyButtons, GridCells;
            public Rect GridClose;
        }

        Layout ComputeLayout()
        {
            float s = UnityEngine.Screen.height / 720f;
            float h = UnityEngine.Screen.height;
            var sa = UnityEngine.Screen.safeArea;
            var safe = new Rect(sa.xMin + 24 * s, h - sa.yMax + 16 * s, sa.width - 48 * s, sa.height - 32 * s);
            var l = new Layout { S = s, Safe = safe };
            float cx = safe.center.x;
            // Le verbe principal, en grand autocollant jaune à droite (le logo occupe la gauche).
            l.PlayButton = new Rect(safe.xMax - 430 * s, safe.y + safe.height * 0.6f, 410 * s, 112 * s);
            l.Back = new Rect(safe.x, safe.y, 150 * s, 54 * s);
            l.Settings = new Rect(safe.x, safe.yMax - 60 * s, 190 * s, 56 * s);

            // Cartes des pilotes, en bas.
            int n = DriverSpec.Roster.Length;
            float cardW = Mathf.Min(118 * s, (safe.width - 360 * s) / n - 10 * s), gap = 10 * s;
            float rowW = n * cardW + (n - 1) * gap;
            float x0 = safe.x + (safe.width - 330 * s - rowW) * 0.5f;
            l.Cards = new Rect[n];
            for (int i = 0; i < n; i++) l.Cards[i] = new Rect(x0 + i * (cardW + gap), safe.yMax - 104 * s, cardW, 104 * s);

            // Flèches de part et d'autre du kart (centre de la zone libre).
            float midX = x0 + rowW * 0.5f, midY = safe.y + safe.height * 0.45f;
            l.Prev = new Rect(midX - 290 * s, midY - 40 * s, 80 * s, 80 * s);
            l.Next = new Rect(midX + 210 * s, midY - 40 * s, 80 * s, 80 * s);

            // Panneau de réglages à droite.
            float px = safe.xMax - 310 * s, pw = 310 * s;
            // Sélecteur de circuit : flèche précédente, nom (touche = suivant), flèche suivante.
            float aw = 56 * s, bh = 52 * s;
            l.CircuitButtons = new[]
            {
                new Rect(px, safe.y + 196 * s, aw, bh),
                new Rect(px + aw + 8 * s, safe.y + 196 * s, pw - 2 * (aw + 8 * s), bh),
                new Rect(px + pw - aw, safe.y + 196 * s, aw, bh),
            };
            l.ModeButtons = new Rect[3];
            l.LapButtons = new Rect[3];
            l.DifficultyButtons = new Rect[3];
            float bw = (pw - 2 * 8 * s) / 3f;
            for (int i = 0; i < 3; i++)
            {
                l.ModeButtons[i] = new Rect(px + i * (bw + 8 * s), safe.y + 106 * s, bw, bh);
                l.LapButtons[i] = new Rect(px + i * (bw + 8 * s), safe.y + 318 * s, bw, bh);
                l.DifficultyButtons[i] = new Rect(px + i * (bw + 8 * s), safe.y + 408 * s, bw, bh);
            }
            l.Go = new Rect(px, safe.yMax - 104 * s, pw, 104 * s);

            // Grille des dix circuits (cinq colonnes), au centre.
            int count = GameSession.CircuitCount;
            float gap2 = 16 * s, cellW = Mathf.Min(220 * s, (safe.width - (CircuitGrid.Columns - 1) * gap2) / CircuitGrid.Columns), cellH = 232 * s;
            float gx = safe.center.x - (CircuitGrid.Columns * cellW + (CircuitGrid.Columns - 1) * gap2) * 0.5f, gy = safe.y + 84 * s;
            l.GridCells = new Rect[count];
            for (int i = 0; i < count; i++)
                l.GridCells[i] = new Rect(gx + i % CircuitGrid.Columns * (cellW + gap2), gy + i / CircuitGrid.Columns * (cellH + gap2), cellW, cellH);
            l.GridClose = new Rect(safe.x, safe.y, 150 * s, 54 * s);
            return l;
        }

        // ------------------------------------------------------------------ logique

        void Update()
        {
            float dt = Time.deltaTime;
            _sound.SetEngine(0f, false, false);
            HandleInput();
            UpdateCamera(dt);

            // Plateau qui tourne, petit saut quand on change de pilote.
            _spin += dt * 40f;
            _turntable.localRotation = Quaternion.Euler(0f, 200f + _spin, 0f);
            float since = Time.time - _pilotChangedAt;
            _turntable.localPosition = new Vector3(0f, 0.13f + (since < 0.35f ? Mathf.Sin(since / 0.35f * Mathf.PI) * 0.6f : 0f), 0f);
        }

        void UpdateCamera(float dt)
        {
            _camBlend = Mathf.MoveTowards(_camBlend, _screen == Screen.Pilot ? 1f : 0f, dt * 1.4f);
            float t = Mathf.SmoothStep(0f, 1f, _camBlend);

            _titleAngle += dt * 6f;
            var titleRot = Quaternion.Euler(0f, _titleAngle, 0f);
            Vector3 titlePos = _trackCenter + titleRot * new Vector3(0f, _trackRadius * 0.45f, -_trackRadius * 1.05f);
            var titleLook = Quaternion.LookRotation(_trackCenter - titlePos);

            // Vue du pilote : de trois quarts avant, kart décalé vers la gauche de l'écran (réglages à droite).
            Vector3 focus = _stage.position + Vector3.up * 1.1f;
            Vector3 pilotPos = _stage.TransformPoint(new Vector3(-2.2f, 2.4f, 7.2f));
            var pilotLook = Quaternion.LookRotation(focus + _stage.right * -1.6f - pilotPos);

            _cam.transform.SetPositionAndRotation(Vector3.Lerp(titlePos, pilotPos, t), Quaternion.Slerp(titleLook, pilotLook, t));
            _cam.fieldOfView = Mathf.Lerp(55f, 42f, t);
        }

        void HandleInput()
        {
            if (SettingsScreen.IsOpen || BrandScreen.IsOpen) return;
            var l = ComputeLayout();
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool confirm = kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                           || pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame);
            bool back = kb != null && (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame)
                        || pad != null && pad.buttonEast.wasPressedThisFrame;
            int dx = 0, dy = 0;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame) dx--;
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) dx++;
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame) dy--;
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) dy++;
            }
            if (pad != null)
            {
                if (pad.dpad.left.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame) dx--;
                if (pad.dpad.right.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame) dx++;
                if (pad.dpad.up.wasPressedThisFrame) dy--;
                if (pad.dpad.down.wasPressedThisFrame) dy++;
            }
            var tap = UiKit.Tap();

            if (_screen == Screen.Title)
            {
                // Réglages : bouton en bas à gauche, Tab ou Y à la manette.
                if (kb != null && kb.tabKey.wasPressedThisFrame || pad != null && pad.buttonNorth.wasPressedThisFrame
                    || tap.HasValue && l.Settings.Contains(tap.Value))
                {
                    Jukebox.Instance.Confirm();
                    SettingsScreen.Open();
                    return;
                }
                if (confirm || tap.HasValue && (l.PlayButton.Contains(tap.Value) || tap.Value.y > l.Safe.y + l.Safe.height * 0.2f))
                {
                    _screen = Screen.Pilot;
                    _row = Row.Start;
                    Jukebox.Instance.Confirm();
                }
                return;
            }

            if (_gridOpen)
            {
                HandleGrid(l, confirm, back, dx, dy, tap);
                return;
            }

            // Circuit (hors coupe) : Entrée sur la ligne ou toucher le nom ouvre la grille des vignettes.
            if (_mode != GameMode.Cup && (confirm && _row == Row.Circuit || tap.HasValue && l.CircuitButtons[1].Contains(tap.Value)))
            {
                OpenGrid();
                return;
            }

            if (back || tap.HasValue && l.Back.Contains(tap.Value))
            {
                _screen = Screen.Title;
                _titleShownAt = Time.time;
                Jukebox.Instance.Back();
                return;
            }
            if (confirm || tap.HasValue && l.Go.Contains(tap.Value))
            {
                // Coupe encore fermée : il faut d'abord monter sur le podium de la précédente.
                if (_mode == GameMode.Cup && !GameSession.CupUnlocked(_cup)) { Jukebox.Instance.Back(); return; }
                StartRace();
                return;
            }

            if (dy != 0)
            {
                _row = (Row)Mathf.Clamp((int)_row + dy, 0, (int)Row.Start);
                Jukebox.Instance.Move();
            }
            if (dx != 0)
            {
                switch (_row)
                {
                    case Row.Pilot: case Row.Start: ChangePilot(_pilot + dx); break;
                    case Row.Mode: ChangeMode((GameMode)Mathf.Clamp((int)_mode + dx, 0, 2)); break;
                    case Row.Circuit: if (_mode == GameMode.Cup) ChangeCup(_cup + dx); else ChangeCircuit(_circuit + dx); break;
                    case Row.Laps: _laps = Mathf.Clamp(_laps + dx, 0, 2); Jukebox.Instance.Move(); break;
                    case Row.Difficulty:
                        // En contre-la-montre, pas de difficulté : on choisit le fantôme.
                        if (_mode == GameMode.TimeTrial) _ghostMode = (GhostMode)Mathf.Clamp((int)_ghostMode + dx, 0, 2);
                        else _difficulty = (Difficulty)Mathf.Clamp((int)_difficulty + dx, 0, 2);
                        Jukebox.Instance.Move();
                        break;
                }
            }

            if (!tap.HasValue) return;
            var p = tap.Value;
            if (l.Prev.Contains(p)) ChangePilot(_pilot - 1);
            else if (l.Next.Contains(p)) ChangePilot(_pilot + 1);
            for (int i = 0; i < l.Cards.Length; i++)
                if (l.Cards[i].Contains(p)) { ChangePilot(i); _row = Row.Pilot; }
            int step = l.CircuitButtons[0].Contains(p) ? -1 : l.CircuitButtons[1].Contains(p) || l.CircuitButtons[2].Contains(p) ? 1 : 0;
            if (step != 0)
            {
                if (_mode == GameMode.Cup) ChangeCup(_cup + step);
                else ChangeCircuit(_circuit + step);
                _row = Row.Circuit;
            }
            for (int i = 0; i < 3; i++)
            {
                if (l.ModeButtons[i].Contains(p)) { ChangeMode((GameMode)i); _row = Row.Mode; }
                if (l.LapButtons[i].Contains(p)) { _laps = i; _row = Row.Laps; Jukebox.Instance.Move(); }
                if (l.DifficultyButtons[i].Contains(p))
                {
                    if (_mode == GameMode.TimeTrial) _ghostMode = (GhostMode)i;
                    else _difficulty = (Difficulty)i;
                    _row = Row.Difficulty;
                    Jukebox.Instance.Move();
                }
            }
        }

        void OpenGrid()
        {
            _gridOpen = true;
            _gridIndex = _circuit;
            _row = Row.Circuit;
            Jukebox.Instance.Confirm();
        }

        void HandleGrid(Layout l, bool confirm, bool back, int dx, int dy, Vector2? tap)
        {
            if (back || tap.HasValue && l.GridClose.Contains(tap.Value))
            {
                _gridOpen = false;
                Jukebox.Instance.Back();
                return;
            }
            if (dx != 0 || dy != 0)
            {
                int before = _gridIndex;
                _gridIndex = CircuitGrid.Move(_gridIndex, dx, dy, GameSession.CircuitCount);
                if (_gridIndex != before) Jukebox.Instance.Move();
            }
            int chosen = confirm ? _gridIndex : -1;
            if (tap.HasValue)
                for (int i = 0; i < l.GridCells.Length; i++)
                    if (l.GridCells[i].Contains(tap.Value)) chosen = i;
            if (chosen < 0) return;
            _gridOpen = false;
            Jukebox.Instance.Confirm();
            ChangeCircuit(chosen);
        }

        /// <summary>Relance l'arrivée du logo (à la fin de l'écran de marque).</summary>
        public void ReplayLogoIntro() => _titleShownAt = Time.time;

        /// <summary>Pour le mode -tp-menutest.</summary>
        public void TestGoToPilots() { _screen = Screen.Pilot; _row = Row.Start; }
        public void TestSelect(int pilot, int laps, Difficulty difficulty, int circuit)
        {
            ChangePilot(pilot);
            _laps = laps;
            _difficulty = difficulty;
            ChangeCircuit(circuit);
            _row = Row.Circuit;
        }
        public void TestStart() => StartRace();
        public void TestMode(GameMode mode) { ChangeMode(mode); _row = Row.Mode; }

        void ChangePilot(int index)
        {
            int before = _pilot;
            ShowPilot(index);
            if (_pilot != before) _sound.Pop();
        }

        void ChangeCircuit(int index)
        {
            index = (index % GameSession.CircuitCount + GameSession.CircuitCount) % GameSession.CircuitCount;
            if (index == _circuit) return;
            _circuit = index;
            Jukebox.Instance.Move();
            ShowTrack(index);
        }

        void ChangeCup(int index)
        {
            index = (index % Cups.All.Length + Cups.All.Length) % Cups.All.Length;
            if (index == _cup) return;
            _cup = index;
            Jukebox.Instance.Move();
            ShowTrack(Cups.All[index].Circuits[0]);
        }

        void ChangeMode(GameMode mode)
        {
            if (mode == _mode) return;
            _mode = mode;
            Jukebox.Instance.Move();
            // En coupe, la piste derrière le menu est la première de la coupe.
            ShowTrack(mode == GameMode.Cup ? Cups.All[_cup].Circuits[0] : _circuit);
        }

        /// <summary>Reconstruit la piste derrière le menu si elle change.</summary>
        void ShowTrack(int index)
        {
            if (index == _shownTrack) return;
            _shownTrack = index;
            CircuitChanged?.Invoke(index);
        }

        void StartRace()
        {
            GameSession.Pilot = _pilot;
            GameSession.Circuit = _circuit;
            GameSession.Laps = GameSession.LapChoices[_laps];
            GameSession.Difficulty = _difficulty;
            GameSession.GhostMode = _ghostMode;
            GameSession.Mode = _mode;
            GameSession.CupChoice = _cup;
            GameSession.Cup = _mode == GameMode.Cup ? new CupRun { CupIndex = _cup, Player = _pilot } : null;
            Jukebox.Instance.Confirm();
            Play?.Invoke();
            Destroy(gameObject);
        }

        // ------------------------------------------------------------------ dessin

        void OnGUI()
        {
            _ui.EnsureStyles();
            // Pendant l'écran de marque, l'écran titre attend : son logo glissera quand il aura disparu.
            if (SettingsScreen.IsOpen || BrandScreen.IsOpen) return;
            var l = ComputeLayout();
            if (_screen == Screen.Title && _camBlend < 0.5f) DrawTitle(l);
            else if (_screen == Screen.Pilot && _camBlend > 0.5f)
            {
                if (_gridOpen) DrawGrid(l);
                else DrawPilot(l);
            }
        }

        static readonly Color[] MedalColors = { Color.clear, new(0.85f, 0.5f, 0.25f), new(0.8f, 0.85f, 0.92f), new(1f, 0.8f, 0.2f) };

        /// <summary>Grille des circuits : silhouette du tracé, nom, médaille et meilleur tour de chacun.</summary>
        void DrawGrid(Layout l)
        {
            float s = l.S, w = UnityEngine.Screen.width, h = UnityEngine.Screen.height;
            UiKit.Box(new Rect(0, 0, w, h), UiKit.Alpha(UiKit.Carbon, 0.8f));
            _ui.Button(l.GridClose, PaddockVocabulary.Back, false, false, _ui.Small);
            _ui.Label(new Rect(0, l.Safe.y, w, 54 * s), "Choisis ton circuit", _ui.Big, UiKit.Chalk, TextAnchor.MiddleCenter);
            if (_silX == null)
            {
                // Tracés à basse résolution (8 points par segment), calculés une fois, sans construire la piste.
                var all = Circuit.All();
                _silX = new float[all.Length][];
                _silZ = new float[all.Length][];
                for (int i = 0; i < all.Length; i++)
                {
                    var pts = new TrackPath(all[i].Control, 8, all[i].HalfWidth, all[i].CurbWidth, all[i].BarrierOffset).Points;
                    _silX[i] = System.Array.ConvertAll(pts, p => p.x);
                    _silZ[i] = System.Array.ConvertAll(pts, p => p.z);
                }
            }
            for (int i = 0; i < l.GridCells.Length; i++)
            {
                var r = l.GridCells[i];
                bool current = i == _circuit, focus = i == _gridIndex;
                if (focus) UiKit.Card(new Rect(r.x - 5 * s, r.y - 5 * s, r.width + 10 * s, r.height + 10 * s), UiKit.Chalk, 25 * s);
                var cellFill = current ? UiKit.Pick : UiKit.Carbon;
                UiKit.Card(r, cellFill, 20 * s, focus ? 0f : 4f * s);
                var ink = UiKit.TextOn(cellFill);
                // Silhouette du tracé.
                float[] xs = _silX[i], zs = _silZ[i];
                var fit = MiniMap.Fit(xs, zs, r.x, r.y + 8 * s, r.width, r.height - 90 * s, 18 * s);
                foreach (int k in MiniMap.Spread(xs.Length, 70))
                {
                    fit.Project(xs[k], zs[k], out float x, out float y);
                    UiKit.Disc(new Vector2(x, y), 2.6f * s, UiKit.Alpha(ink, 0.9f));
                }
                _ui.Label(new Rect(r.x + 8 * s, r.yMax - 82 * s, r.width - 16 * s, 30 * s), $"{i + 1}. {_circuitNames[i]}", _ui.Small, ink, TextAnchor.MiddleCenter);
                float lap = GameSession.BestLap(i);
                var medal = Medals.For(i, lap);
                var mc = new Vector2(r.x + 26 * s, r.yMax - 32 * s);
                UiKit.Disc(mc, 12 * s, UiKit.Alpha(ink, medal == Medal.None ? 0.2f : 1f));
                if (medal != Medal.None) UiKit.Disc(mc, 9 * s, MedalColors[(int)medal]);
                _ui.Label(new Rect(r.x + 44 * s, r.yMax - 48 * s, r.width - 52 * s, 32 * s), lap > 0f ? $"Tour {RaceText.Time(lap)}" : "Pas de record",
                    _ui.Small, UiKit.Alpha(ink, lap > 0f ? 1f : 0.6f), TextAnchor.MiddleLeft);
            }
        }

        static readonly Color[] SponsorFills = { UiKit.Chalk, UiKit.Signal, UiKit.Telemetry, UiKit.Chalk };
        static readonly float[] SponsorTilts = { -7f, 5f, -3f, 8f };

        void DrawTitle(Layout l)
        {
            float s = l.S, w = UnityEngine.Screen.width, h = UnityEngine.Screen.height;
            float a = 1f - _camBlend * 2f;
            UiKit.Box(new Rect(0, 0, w, h), UiKit.Alpha(UiKit.Carbon, 0.3f * a));

            // Bande de damier en travers du bas de l'écran, comme la ligne d'arrivée peinte sur le paddock.
            StickerKit.Checker(new Rect(0, l.Safe.yMax - 6 * s, w, 22 * s), 11 * s, UiKit.Alpha(UiKit.Carbon, 0.85f * a), UiKit.Alpha(UiKit.Chalk, 0.85f * a));

            // Logo collé à gauche, penché ; il arrive en glissant.
            float since = Time.time - _titleShownAt;
            var pivot = new Vector2(l.Safe.x + 360 * s + LogoIntro.Offset(since) * w * 0.8f, l.Safe.y + l.Safe.height * 0.36f);
            float la = a * LogoIntro.Alpha(since);
            _ui.Logo(pivot, s, la);
            var sub = new Rect(pivot.x - 250 * s, pivot.y + 176 * s, 500 * s, 48 * s);
            UiKit.Card(sub, UiKit.Alpha(UiKit.Chalk, la), 14 * s, 4 * s);
            _ui.Label(sub, Brand.Tagline.ToUpperInvariant(), _ui.DisplaySmall, UiKit.Alpha(UiKit.Carbon, la), TextAnchor.MiddleCenter);

            // Autocollants de sponsors inventés, collés en vrac au-dessus du bouton de départ.
            var b = l.PlayButton;
            for (int i = 0; i < 4; i++)
            {
                var c = new Vector2(b.x + (i % 2 == 0 ? 90 : 300) * s, l.Safe.y + (i < 2 ? 60 : 150) * s + (i % 2) * 24 * s);
                _ui.SponsorSticker(c, PaddockVocabulary.Sponsors[i], SponsorFills[i], SponsorTilts[i], a);
            }

            // « Au départ ! » : grand autocollant jaune dont le coin se décolle puis se recolle au repos.
            _ui.Button(b, PaddockVocabulary.StartVerb, true, true, _ui.Big, a, false, 0.25f + 0.75f * StickerKit.PeelAt(Time.time));
            var hint = new Rect(b.center.x - 190 * s, b.yMax + 20 * s, 380 * s, 32 * s);
            _ui.Plate(hint, 0.85f * a);
            _ui.Label(hint, "Touche l'écran, Entrée ou A", _ui.Body, UiKit.Alpha(UiKit.Chalk, a), TextAnchor.MiddleCenter);
            _ui.Button(l.Settings, PaddockVocabulary.Settings, false, false, _ui.Small, a);
        }

        void DrawPilot(Layout l)
        {
            float s = l.S;
            var spec = DriverSpec.Roster[_pilot];

            _ui.Button(l.Back, PaddockVocabulary.Back, false, false, _ui.Small);
            var header = new Rect(l.Back.xMax + 16 * s, l.Safe.y + 4 * s, 330 * s, 46 * s);
            _ui.Plate(header);
            _ui.Caption(new Rect(header.x + 6 * s, header.y, header.width - 6 * s, header.height), PaddockVocabulary.PickDriver, UiKit.Chalk);

            // Nom du pilote au-dessus du kart, sur une plaque.
            float midX = (l.Prev.center.x + l.Next.center.x) * 0.5f;
            var nameStyle = new GUIStyle(_ui.Big) { fontSize = Mathf.RoundToInt(56 * s) };
            var namePlate = new Rect(midX - 220 * s, l.Safe.y + 64 * s, 440 * s, 104 * s);
            _ui.Plate(namePlate);
            // Plaque de numéro du pilote collée sur le bord gauche de la plaque du nom.
            var numberRect = new Rect(namePlate.x - 58 * s, namePlate.y - 6 * s, 96 * s, 84 * s);
            var mm = GUI.matrix;
            GUIUtility.RotateAroundPivot(-6f, numberRect.center);
            _ui.NumberPlate(numberRect, spec.Number.ToString(), spec.Kart);
            GUI.matrix = mm;
            _ui.Label(new Rect(namePlate.x + 30 * s, namePlate.y + 2 * s, namePlate.width - 30 * s, 70 * s), spec.Name, nameStyle, UiKit.Chalk, TextAnchor.MiddleCenter);
            _ui.Label(new Rect(namePlate.x, namePlate.y + 64 * s, namePlate.width, 34 * s), $"N° {spec.Number}  ·  {spec.Profile.LastName.ToUpperInvariant()}  ·  {spec.Profile.Trait}", _ui.Small, UiKit.Signal, TextAnchor.MiddleCenter);
            DrawStats(new Vector2(midX, l.Safe.y + 184 * s), s, Drivers.For(_pilot));

            bool pilotRow = _row == Row.Pilot;
            _ui.Button(l.Prev, "<", false, pilotRow, _ui.Big);
            _ui.Button(l.Next, ">", false, pilotRow, _ui.Big);

            for (int i = 0; i < l.Cards.Length; i++)
            {
                var r = l.Cards[i];
                var a = DriverSpec.Roster[i];
                bool sel = i == _pilot;
                if (sel && pilotRow) UiKit.Card(new Rect(r.x - 5 * s, r.y - 5 * s, r.width + 10 * s, r.height + 10 * s), UiKit.Carbon, 23 * s);
                UiKit.Card(r, sel ? UiKit.Pick : UiKit.Chalk, 18 * s, sel && pilotRow ? 0f : 4f * s);
                float rad = Mathf.Min(r.width * 0.3f, 30 * s);
                var c = new Vector2(r.center.x, r.y + 12 * s + rad);
                UiKit.Portrait(c, rad, a, 3 * s);
                _ui.Label(new Rect(r.x, r.yMax - 32 * s, r.width, 26 * s), a.Name, _ui.DisplaySmall, UiKit.Carbon, TextAnchor.MiddleCenter);
            }

            // Réglages, sur une grande fiche blanc piste.
            var panel = new Rect(l.LapButtons[0].x - 16 * s, l.Safe.y + 60 * s, l.Go.width + 32 * s, 416 * s);
            UiKit.Card(panel, UiKit.Alpha(UiKit.Chalk, 0.96f), 28 * s, 5 * s);
            Caption(l.ModeButtons[0], "Mode");
            bool cup = _mode == GameMode.Cup, chrono = _mode == GameMode.TimeTrial;
            Caption(l.CircuitButtons[0], cup ? "Coupe" : "Circuit");
            bool circuitRow = _row == Row.Circuit;
            Segment(l.CircuitButtons[0], "<", false, circuitRow);
            Segment(l.CircuitButtons[1], cup ? $"{Cups.All[_cup].Name.Replace("Coupe ", "")}  {_cup + 1}/{Cups.All.Length}"
                : $"{_circuitNames[_circuit]}  {_circuit + 1}/{_circuitNames.Length}", true, circuitRow);
            Segment(l.CircuitButtons[2], ">", false, circuitRow);
            // Sous le sélecteur : record en contre-la-montre, circuits de la coupe.
            string info = cup ? CupText() : chrono ? RecordText() : null;
            if (info != null)
                _ui.Label(new Rect(l.CircuitButtons[0].x, l.CircuitButtons[0].yMax + 2 * s, l.Go.width, 26 * s), info, _ui.Small,
                    UiKit.Carbon, TextAnchor.MiddleCenter);
            Caption(l.LapButtons[0], "Tours");
            Caption(l.DifficultyButtons[0], chrono ? "Fantôme" : "Difficulté");
            for (int i = 0; i < 3; i++)
            {
                Segment(l.ModeButtons[i], GameSession.ModeNames[i], i == (int)_mode, _row == Row.Mode && i == (int)_mode);
                Segment(l.LapButtons[i], GameSession.LapChoices[i].ToString(), i == _laps, _row == Row.Laps && i == _laps);
                if (chrono) Segment(l.DifficultyButtons[i], GhostPick.Names[i], i == (int)_ghostMode, _row == Row.Difficulty && i == (int)_ghostMode);
                else Segment(l.DifficultyButtons[i], GameSession.DifficultyNames[i], i == (int)_difficulty, _row == Row.Difficulty && i == (int)_difficulty);
            }

            float pulse = Mathf.Sin(Time.time * 4f) * 0.04f;
            var go = l.Go;
            bool locked = _mode == GameMode.Cup && !GameSession.CupUnlocked(_cup);
            _ui.Button(new Rect(go.x - go.width * pulse * 0.5f, go.y - go.height * pulse * 0.5f, go.width * (1f + pulse), go.height * (1f + pulse)),
                locked ? "Coupe fermée" : PaddockVocabulary.GoVerb, true, _row == Row.Start, _ui.Medium, 1f, locked);
        }

        void Caption(Rect under, string text, float alpha = 1f) =>
            _ui.Caption(new Rect(under.x - 4 * _ui.Scale, under.y - 38 * _ui.Scale, 300 * _ui.Scale, 34 * _ui.Scale), text, UiKit.Alpha(UiKit.Carbon, alpha));

        static readonly string[] TrophyNames = { "", "bronze", "argent", "or" };

        string CupText()
        {
            if (!GameSession.CupUnlocked(_cup)) return "Podium de la coupe d'avant requis";
            string circuits = string.Join(", ", Array.ConvertAll(Cups.All[_cup].Circuits, c => _circuitNames[c]));
            int trophy = GameSession.CupTrophy(_cup);
            return trophy > 0 ? $"Trophée {TrophyNames[trophy]} — {circuits}" : circuits;
        }

        string RecordText()
        {
            int laps = GameSession.LapChoices[_laps];
            float best = GameSession.BestTime(_circuit, laps), lap = GameSession.BestLap(_circuit);
            if (best <= 0f && lap <= 0f) return "Pas encore de record";
            string Fmt(float t) => t <= 0f ? "--" : RaceText.Time(t);
            var medal = Medals.For(_circuit, lap);
            return $"Record {Fmt(best)}   Tour {Fmt(lap)}" + (medal != Medal.None ? $"   {Medals.Name(medal)}" : "");
        }

        static readonly string[] StatNames = { "Vitesse", "Accélération", "Adhérence", "Poids" };

        /// <summary>Caractère du pilote : quatre jauges de 5 crans, côte à côte.</summary>
        void DrawStats(Vector2 top, float s, DriverStats st)
        {
            int[] values = { st.Speed, st.Accel, st.Grip, st.Weight };
            float cw = 150 * s, x0 = top.x - cw * 2f;
            _ui.Plate(new Rect(x0 - 10 * s, top.y - 4 * s, cw * 4f + 20 * s, 60 * s));
            for (int i = 0; i < 4; i++)
            {
                float x = x0 + i * cw;
                _ui.Label(new Rect(x, top.y, cw, 24 * s), StatNames[i], _ui.Small, UiKit.Chalk, TextAnchor.MiddleCenter);
                // Crans en repères obliques : jaune pleins, blancs éteints.
                for (int n = 0; n < 5; n++)
                    UiKit.Slash(new Rect(x + 20 * s + n * 24 * s, top.y + 30 * s, 17 * s, 14 * s),
                        n < values[i] ? UiKit.Signal : UiKit.Alpha(UiKit.Chalk, 0.25f));
            }
        }

        void Segment(Rect r, string text, bool selected, bool focused) => _ui.Segment(r, text, selected, focused);
    }
}
