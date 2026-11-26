using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FinalOhmsLaw.Electrical;
using FinalOhmsLaw.Interaction;

namespace FinalOhmsLaw.Education
{
    public enum ExperimentStage
    {
        Welcome,
        WireConnectionInstructions,
        ConnectSixWires,
        VerifyAllConnections,
        AllWiresConnectedAnnouncement,
        ResistorSelectionInstructions,
        SelectDifferentResistors,
        RecordMeasurements,
        ViewGraphAndVerifyOhmsLaw
    }

    public class VoiceGuidedExperimentController : MonoBehaviour
    {
        public static VoiceGuidedExperimentController Instance { get; private set; }

        [Header("Narration Audio")]
        [SerializeField] private AudioSource voiceAudioSource;
        [SerializeField] private float delayBetweenClips = 0.45f;
        [SerializeField] private float initialWelcomeDelay = 0.6f;

        [Header("Current Progress (Read-Only)")]
        [SerializeField] private ExperimentStage currentStage = ExperimentStage.Welcome;
        [SerializeField] private ProceduralWire activeTargetWire;

        public ExperimentStage CurrentStage => currentStage;
        public ProceduralWire ActiveTargetWire => activeTargetWire;
        public IReadOnlyCollection<string> CompletedWires => _completedWires;
        public bool AllWiresConnected => _completedWires.Count >= WireOrder.Length;
        public bool IsSpeaking => (voiceAudioSource != null && voiceAudioSource.isPlaying) || _isProcessingQueue;
        public int QueuedNarrationCount => _narrationQueue.Count;
        public IReadOnlyList<string> PlayedClipHistory => _playedClipHistory;
        public string CurrentInstructionText => _currentInstructionText;

        public event Action<ExperimentStage> OnStageChanged;
        public event Action<string> OnInstructionTextUpdated;

        private static readonly string[] WireOrder = new[]
        {
            "Wire_1_Red",
            "Wire_2_Orange",
            "Wire_4_Blue",
            "Wire_5_Black",
            "Wire_6_Purple",
            "Wire_7_Cyan"
        };

        private readonly Dictionary<string, ProceduralWire> _wiresByName = new Dictionary<string, ProceduralWire>();
        private readonly HashSet<string> _completedWires = new HashSet<string>();
        private readonly HashSet<string> _announcedStages = new HashSet<string>();
        private readonly Queue<NarrationItem> _narrationQueue = new Queue<NarrationItem>();
        private readonly List<string> _playedClipHistory = new List<string>();
        private readonly Dictionary<string, AudioClip> _clipCache = new Dictionary<string, AudioClip>();

        private struct NarrationItem
        {
            public string ClipName;
            public AudioClip Clip;
            public float PostDelay;
        }

        private Coroutine _queueRoutine;
        private bool _isProcessingQueue = false;
        private bool _isInitialized = false;
        private string _currentInstructionText = "";
        private ExperimentManager _experimentManager;
        private ElectricalCircuitEngine _circuitEngine;
        private ResistorStationController _stationController;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(this);
                return;
            }

            Initialize();
        }

        public void Initialize()
        {
            if (_isInitialized) return;
            _isInitialized = true;

            SetupAudioSource();
            ResolveSceneObjects();
            SubscribeEvents();
            RefreshInstructionText();
        }

        private void Start()
        {
            Initialize();
            if (Application.isPlaying)
            {
                BeginGuidedExperiment();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            UnsubscribeEvents();
        }

        private void SetupAudioSource()
        {
            if (voiceAudioSource == null)
            {
                voiceAudioSource = GetComponent<AudioSource>();
                if (voiceAudioSource == null)
                {
                    voiceAudioSource = gameObject.AddComponent<AudioSource>();
                }
            }

            // 2D non-spatialized audio ensures clear narration inside the Meta Quest 3S headset regardless of head rotation
            voiceAudioSource.playOnAwake = false;
            voiceAudioSource.loop = false;
            voiceAudioSource.spatialBlend = 0.0f;
            voiceAudioSource.volume = 1.0f;
        }

        private void ResolveSceneObjects()
        {
            _experimentManager = ExperimentManager.Instance != null ? ExperimentManager.Instance : UnityEngine.Object.FindFirstObjectByType<ExperimentManager>();
            _circuitEngine = ElectricalCircuitEngine.Instance != null ? ElectricalCircuitEngine.Instance : UnityEngine.Object.FindFirstObjectByType<ElectricalCircuitEngine>();
            _stationController = ResistorStationController.Instance != null ? ResistorStationController.Instance : UnityEngine.Object.FindFirstObjectByType<ResistorStationController>();

            _wiresByName.Clear();
            var allWires = UnityEngine.Object.FindObjectsByType<ProceduralWire>(FindObjectsSortMode.None);
            foreach (var w in allWires)
            {
                if (w != null && !_wiresByName.ContainsKey(w.name))
                {
                    _wiresByName[w.name] = w;
                }
            }
        }

        private void SubscribeEvents()
        {
            foreach (var w in _wiresByName.Values)
            {
                if (w != null)
                {
                    w.OnConnectionChanged -= HandleAnyWireChanged;
                    w.OnConnectionChanged += HandleAnyWireChanged;
                    w.OnLockStateChanged -= HandleWireLockChanged;
                    w.OnLockStateChanged += HandleWireLockChanged;
                }
            }

            if (_experimentManager != null)
            {
                _experimentManager.OnMeasurementRecorded -= HandleMeasurementRecorded;
                _experimentManager.OnMeasurementRecorded += HandleMeasurementRecorded;
                _experimentManager.OnExperimentCompleted -= HandleExperimentCompleted;
                _experimentManager.OnExperimentCompleted += HandleExperimentCompleted;
            }

            if (_stationController != null)
            {
                _stationController.OnResistorPlacedInSlot -= HandleResistorPlaced;
                _stationController.OnResistorPlacedInSlot += HandleResistorPlaced;
            }
        }

        private void UnsubscribeEvents()
        {
            foreach (var w in _wiresByName.Values)
            {
                if (w != null)
                {
                    w.OnConnectionChanged -= HandleAnyWireChanged;
                    w.OnLockStateChanged -= HandleWireLockChanged;
                }
            }

            if (_experimentManager != null)
            {
                _experimentManager.OnMeasurementRecorded -= HandleMeasurementRecorded;
                _experimentManager.OnExperimentCompleted -= HandleExperimentCompleted;
            }

            if (_stationController != null)
            {
                _stationController.OnResistorPlacedInSlot -= HandleResistorPlaced;
            }
        }

        public void BeginGuidedExperiment(bool allowAudio = true)
        {
            Initialize();

            if (!_announcedStages.Contains("Welcome"))
            {
                _announcedStages.Add("Welcome");
                SetStage(ExperimentStage.Welcome);

                if (allowAudio)
                {
                    EnqueueNarration("vo_welcome", delayBetweenClips);
                }

                // Transition to first wire prompt
                AdvanceWireGuidance(allowAudio);
            }
        }

        private void HandleWireLockChanged(bool locked)
        {
            HandleAnyWireChanged();
        }

        private void HandleAnyWireChanged()
        {
            EvaluateWireProgress(Application.isPlaying || _allowAudioInTests);
        }

        private bool _allowAudioInTests = false;
        public void SetAllowAudioInTests(bool allow) => _allowAudioInTests = allow;

        public void EvaluateWireProgress(bool allowAudio = true)
        {
            if (_wiresByName.Count == 0) ResolveSceneObjects();

            string newlyCompletedWire = null;
            foreach (var wireName in WireOrder)
            {
                if (_wiresByName.TryGetValue(wireName, out var wire) && wire != null)
                {
                    if (wire.IsCorrectlyConnected() && !_completedWires.Contains(wireName))
                    {
                        _completedWires.Add(wireName);
                        newlyCompletedWire = wireName;
                    }
                }
            }

            if (newlyCompletedWire != null)
            {
                string doneClip = GetWireDoneClipName(newlyCompletedWire);
                if (allowAudio && !string.IsNullOrEmpty(doneClip) && !_announcedStages.Contains(doneClip))
                {
                    _announcedStages.Add(doneClip);
                    EnqueueNarration(doneClip, delayBetweenClips);
                }
            }

            if (AllWiresConnected)
            {
                OnAllWiresCompleted(allowAudio);
            }
            else if (newlyCompletedWire != null || activeTargetWire == null || _completedWires.Contains(activeTargetWire.name))
            {
                AdvanceWireGuidance(allowAudio);
            }
            else
            {
                RefreshHighlights();
                RefreshInstructionText();
            }
        }

        private void AdvanceWireGuidance(bool allowAudio)
        {
            if (AllWiresConnected)
            {
                OnAllWiresCompleted(allowAudio);
                return;
            }

            SetStage(ExperimentStage.WireConnectionInstructions);

            // Pick the first incomplete wire in ordered sequence
            ProceduralWire nextWire = null;
            foreach (var wireName in WireOrder)
            {
                if (!_completedWires.Contains(wireName) && _wiresByName.TryGetValue(wireName, out var w) && w != null)
                {
                    nextWire = w;
                    break;
                }
            }

            bool targetChanged = (activeTargetWire != nextWire);
            activeTargetWire = nextWire;
            SetStage(ExperimentStage.ConnectSixWires);

            if (activeTargetWire != null && targetChanged)
            {
                string promptClip = GetWirePromptClipName(activeTargetWire.name);
                if (allowAudio && !string.IsNullOrEmpty(promptClip) && !_announcedStages.Contains(promptClip))
                {
                    _announcedStages.Add(promptClip);
                    EnqueueNarration(promptClip, delayBetweenClips);
                }
            }

            RefreshHighlights();
            RefreshInstructionText();
        }

        private void OnAllWiresCompleted(bool allowAudio)
        {
            if (_announcedStages.Contains("AllWiresConnected")) return;
            _announcedStages.Add("AllWiresConnected");

            activeTargetWire = null;
            ClearAllHighlights();

            SetStage(ExperimentStage.VerifyAllConnections);
            SetStage(ExperimentStage.AllWiresConnectedAnnouncement);

            if (allowAudio)
            {
                EnqueueNarration("vo_all_wires_done", 0.6f);
                EnqueueNarration("vo_resistor_guide", delayBetweenClips);
            }

            SetStage(ExperimentStage.ResistorSelectionInstructions);
            SetStage(ExperimentStage.SelectDifferentResistors);
            RefreshInstructionText();
        }

        private void HandleResistorPlaced(InterchangeableResistor res, ResistorSlot slot)
        {
            if (!AllWiresConnected) return;
            if (slot != null && (slot == _stationController?.MainCircuitSlot || slot == _stationController?.CircuitInstallationSlot))
            {
                if (currentStage == ExperimentStage.ResistorSelectionInstructions)
                {
                    SetStage(ExperimentStage.SelectDifferentResistors);
                }
                RefreshInstructionText();
            }
        }

        private void HandleMeasurementRecorded(ExperimentMeasurement m)
        {
            if (!AllWiresConnected) return;

            int count = _experimentManager != null ? _experimentManager.MeasurementCount : 1;
            if (count >= 1 && count < 3)
            {
                SetStage(ExperimentStage.RecordMeasurements);
                if ((Application.isPlaying || _allowAudioInTests) && !_announcedStages.Contains("FirstReading"))
                {
                    _announcedStages.Add("FirstReading");
                    EnqueueNarration("vo_first_reading", delayBetweenClips);
                }
            }
            RefreshInstructionText();
        }

        private void HandleExperimentCompleted()
        {
            SetStage(ExperimentStage.ViewGraphAndVerifyOhmsLaw);
            if ((Application.isPlaying || _allowAudioInTests) && !_announcedStages.Contains("ExperimentComplete"))
            {
                _announcedStages.Add("ExperimentComplete");
                EnqueueNarration("vo_experiment_complete", delayBetweenClips);
            }
            RefreshInstructionText();
        }

        private void SetStage(ExperimentStage newStage)
        {
            if (currentStage != newStage)
            {
                currentStage = newStage;
                OnStageChanged?.Invoke(currentStage);
            }
        }

        public void RefreshHighlights()
        {
            if (AllWiresConnected || activeTargetWire == null)
            {
                ClearAllHighlights();
                return;
            }

            // Do not override highlights if user is currently grabbing any wire or plug
            foreach (var w in _wiresByName.Values)
            {
                if (w != null && (w.IsGrabbed || (w.PlugA != null && w.PlugA.IsGrabbed) || (w.PlugB != null && w.PlugB.IsGrabbed)))
                {
                    return;
                }
            }

            foreach (var w in _wiresByName.Values)
            {
                if (w != null)
                {
                    w.SetGuidanceHighlight(w == activeTargetWire);
                }
            }

            TerminalSocket.HighlightTargetsForWire(activeTargetWire, true);
        }

        private void ClearAllHighlights()
        {
            foreach (var w in _wiresByName.Values)
            {
                if (w != null) w.SetGuidanceHighlight(false);
            }
            TerminalSocket.HighlightTargetsForWire(null, false);
        }

        public void RefreshInstructionText()
        {
            if (!AllWiresConnected)
            {
                string wireDesc = activeTargetWire != null ? GetFriendlyWireInstruction(activeTargetWire.name) : "Connect all 6 colour-coded wires.";
                string checklist = BuildWireChecklist();
                _currentInstructionText = $"WIRE {_completedWires.Count + 1}/6: {wireDesc}  [{checklist}]";
            }
            else
            {
                int count = _experimentManager != null ? _experimentManager.MeasurementCount : 0;
                if (count >= 3)
                {
                    _currentInstructionText = "EXPERIMENT COMPLETE! Review the V-I graph and measurement table to verify Ohm's Law.";
                }
                else
                {
                    _currentInstructionText = $"ALL WIRES CONNECTED! (6/6 ✓) — Grip resistors to swap, close Switch, and Record Reading ({count}/3).";
                }
            }

            OnInstructionTextUpdated?.Invoke(_currentInstructionText);

            var tables = UnityEngine.Object.FindObjectsByType<MeasurementTableDisplay>(FindObjectsSortMode.None);
            foreach (var t in tables)
            {
                if (t != null) t.UpdateGuidanceText();
            }
        }

        private string BuildWireChecklist()
        {
            string R = _completedWires.Contains("Wire_1_Red") ? "R✓" : "R·";
            string O = _completedWires.Contains("Wire_2_Orange") ? "O✓" : "O·";
            string B = _completedWires.Contains("Wire_4_Blue") ? "B✓" : "B·";
            string K = _completedWires.Contains("Wire_5_Black") ? "Bk✓" : "Bk·";
            string P = _completedWires.Contains("Wire_6_Purple") ? "P✓" : "P·";
            string C = _completedWires.Contains("Wire_7_Cyan") ? "C✓" : "C·";
            return $"{R} {O} {B} {K} {P} {C}";
        }

        private static string GetFriendlyWireInstruction(string wireName)
        {
            return wireName switch
            {
                "Wire_1_Red" => "Connect Red Wire (Battery + to Switch In)",
                "Wire_2_Orange" => "Connect Orange Wire (Switch Out to Resistor A)",
                "Wire_4_Blue" => "Connect Blue Wire (Resistor B to Ammeter +)",
                "Wire_5_Black" => "Connect Black Wire (Ammeter - to Battery -)",
                "Wire_6_Purple" => "Connect Purple Wire (Voltmeter + to Resistor A2)",
                "Wire_7_Cyan" => "Connect Cyan Wire (Voltmeter - to Resistor B2)",
                _ => "Connect matching wire to its terminals"
            };
        }

        private static string GetWirePromptClipName(string wireName)
        {
            return wireName switch
            {
                "Wire_1_Red" => "vo_wire_red_prompt",
                "Wire_2_Orange" => "vo_wire_orange_prompt",
                "Wire_4_Blue" => "vo_wire_blue_prompt",
                "Wire_5_Black" => "vo_wire_black_prompt",
                "Wire_6_Purple" => "vo_wire_purple_prompt",
                "Wire_7_Cyan" => "vo_wire_cyan_prompt",
                _ => null
            };
        }

        private static string GetWireDoneClipName(string wireName)
        {
            return wireName switch
            {
                "Wire_1_Red" => "vo_wire_red_done",
                "Wire_2_Orange" => "vo_wire_orange_done",
                "Wire_4_Blue" => "vo_wire_blue_done",
                "Wire_5_Black" => "vo_wire_black_done",
                "Wire_6_Purple" => "vo_wire_purple_done",
                "Wire_7_Cyan" => "vo_wire_cyan_done",
                _ => null
            };
        }

        public void EnqueueNarration(string clipName, float postDelay = 0.45f)
        {
            if (string.IsNullOrEmpty(clipName)) return;

            AudioClip clip = LoadClip(clipName);
            _narrationQueue.Enqueue(new NarrationItem
            {
                ClipName = clipName,
                Clip = clip,
                PostDelay = postDelay
            });

            if (Application.isPlaying)
            {
                if (_queueRoutine == null)
                {
                    _queueRoutine = StartCoroutine(ProcessNarrationQueue());
                }
            }
            else
            {
                // In Edit Mode verification, record queued clip order synchronously
                while (_narrationQueue.Count > 0)
                {
                    var item = _narrationQueue.Dequeue();
                    _playedClipHistory.Add(item.ClipName);
                }
            }
        }

        private AudioClip LoadClip(string clipName)
        {
            if (_clipCache.TryGetValue(clipName, out var cached) && cached != null)
            {
                return cached;
            }
            var loaded = Resources.Load<AudioClip>($"VoiceOver/{clipName}");
            if (loaded != null)
            {
                _clipCache[clipName] = loaded;
            }
            else
            {
                Debug.LogWarning($"[VoiceGuidedExperimentController] AudioClip 'VoiceOver/{clipName}' not found in Resources.");
            }
            return loaded;
        }

        private IEnumerator ProcessNarrationQueue()
        {
            _isProcessingQueue = true;

            if (_playedClipHistory.Count == 0 && initialWelcomeDelay > 0f)
            {
                yield return new WaitForSeconds(initialWelcomeDelay);
            }

            while (_narrationQueue.Count > 0)
            {
                var item = _narrationQueue.Dequeue();
                _playedClipHistory.Add(item.ClipName);

                if (item.Clip != null && voiceAudioSource != null)
                {
                    voiceAudioSource.clip = item.Clip;
                    voiceAudioSource.Play();

                    while (voiceAudioSource != null && voiceAudioSource.isPlaying)
                    {
                        yield return null;
                    }
                }

                if (item.PostDelay > 0f)
                {
                    yield return new WaitForSeconds(item.PostDelay);
                }
            }

            _isProcessingQueue = false;
            _queueRoutine = null;
        }

        public void ResetGuideForTesting()
        {
            if (_queueRoutine != null)
            {
                StopCoroutine(_queueRoutine);
                _queueRoutine = null;
            }
            if (voiceAudioSource != null) voiceAudioSource.Stop();
            _narrationQueue.Clear();
            _playedClipHistory.Clear();
            _completedWires.Clear();
            _announcedStages.Clear();
            _isProcessingQueue = false;
            activeTargetWire = null;
            currentStage = ExperimentStage.Welcome;
            ClearAllHighlights();
            RefreshInstructionText();
        }
    }
}
